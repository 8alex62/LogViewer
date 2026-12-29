use std::collections::HashMap;
use std::sync::Arc;
use std::sync::atomic::{AtomicU64, Ordering};

use logviewer_application::ports::{LogSource, SourceError};
use logviewer_application::use_cases::{OpenedFile, open_file};
use logviewer_infrastructure::index::LineIndex;
use logviewer_infrastructure::parsers::PlainTextParser;
use logviewer_infrastructure::reader::native::FileSource;
use tokio::sync::RwLock;
use tokio::task::spawn_blocking;
use tonic::{Request, Response, Status};

use super::proto::log_viewer_service_server::LogViewerService;
use super::proto::{
    CloseFileRequest, CloseFileResponse, FileHandle, Filter, GetLinesRequest, GetLinesResponse,
    LogEntry, LogFormat, LogLevel, OpenFileRequest, OpenFileResponse,
};
use super::status;

/// Most lines returned by `GetLines`. With `MAX_PAGE_BYTES`, which limits their
/// text, it keeps a page under 4 MiB: gRPC clients refuse longer messages by
/// default.
const MAX_PAGE_LINES: u32 = 1_000;

/// A local file opened by the server.
type LocalFile = OpenedFile<FileSource, LineIndex, PlainTextParser>;

/// The gRPC service: keeps the open files by id and calls the use cases.
#[derive(Debug, Default)]
pub struct CoreService {
    files: RwLock<HashMap<String, Arc<LocalFile>>>,
    next_id: AtomicU64,
}

#[tonic::async_trait]
impl LogViewerService for CoreService {
    async fn open_file(
        &self,
        request: Request<OpenFileRequest>,
    ) -> Result<Response<OpenFileResponse>, Status> {
        let path = request.into_inner().path;

        // Indexing reads the whole file: do it away from the async threads.
        let (file, size) = spawn_blocking(move || open_local_file(&path))
            .await
            .map_err(|error| Status::internal(error.to_string()))?
            .map_err(|error| status::from_source_error(&error))?;

        let id = self.next_id.fetch_add(1, Ordering::Relaxed).to_string();
        self.files.write().await.insert(id.clone(), Arc::new(file));

        Ok(Response::new(OpenFileResponse {
            file: Some(FileHandle {
                id,
                detected_format: LogFormat::PlainText.into(),
                size,
            }),
        }))
    }

    async fn get_lines(
        &self,
        request: Request<GetLinesRequest>,
    ) -> Result<Response<GetLinesResponse>, Status> {
        let request = request.into_inner();
        if request.filter.unwrap_or_default() != Filter::default() {
            return Err(Status::unimplemented("filters are not supported yet"));
        }
        let count = page_size(request.count);

        let file = self
            .files
            .read()
            .await
            .get(&request.file_id)
            .cloned()
            .ok_or_else(status::unknown_file_id)?;

        let page = spawn_blocking(move || file.get_lines(request.offset, count))
            .await
            .map_err(|error| Status::internal(error.to_string()))?
            .map_err(|error| status::from_get_lines_error(&error))?;

        Ok(Response::new(GetLinesResponse {
            total_lines: page.total_lines,
            entries: page.entries.into_iter().map(to_proto_entry).collect(),
        }))
    }

    /// A page being read keeps the file until its end.
    async fn close_file(
        &self,
        request: Request<CloseFileRequest>,
    ) -> Result<Response<CloseFileResponse>, Status> {
        let file_id = request.into_inner().file_id;
        self.files
            .write()
            .await
            .remove(&file_id)
            .ok_or_else(status::unknown_file_id)?;

        Ok(Response::new(CloseFileResponse {}))
    }
}

/// Opens and indexes a file of the disk, and returns it with its size in bytes.
fn open_local_file(path: &str) -> Result<(LocalFile, u64), SourceError> {
    let source = FileSource::open(path)?;
    let size = source.len();
    let file = open_file(source, LineIndex::default(), PlainTextParser)?;
    Ok((file, size))
}

/// Number of lines to read when the client asks for `count` lines.
fn page_size(count: u32) -> u32 {
    count.min(MAX_PAGE_LINES)
}

fn to_proto_entry(entry: logviewer_domain::LogEntry) -> LogEntry {
    LogEntry {
        line_number: entry.line_number,
        raw: entry.raw,
        level: to_proto_level(entry.level).into(),
        truncated: entry.truncated,
        ..LogEntry::default()
    }
}

fn to_proto_level(level: Option<logviewer_domain::LogLevel>) -> LogLevel {
    use logviewer_domain::LogLevel as Level;
    match level {
        None => LogLevel::Unspecified,
        Some(Level::Trace) => LogLevel::Trace,
        Some(Level::Debug) => LogLevel::Debug,
        Some(Level::Info) => LogLevel::Info,
        Some(Level::Warn) => LogLevel::Warn,
        Some(Level::Error) => LogLevel::Error,
        Some(Level::Fatal) => LogLevel::Fatal,
    }
}

#[cfg(test)]
mod tests {
    use tonic::{Code, Request};

    use super::{CoreService, MAX_PAGE_LINES, page_size, to_proto_entry};
    use crate::grpc::proto::log_viewer_service_server::LogViewerService;
    use crate::grpc::proto::{
        CloseFileRequest, Filter, GetLinesRequest, LogLevel, OpenFileRequest,
    };

    fn entry(level: Option<logviewer_domain::LogLevel>) -> logviewer_domain::LogEntry {
        logviewer_domain::LogEntry {
            line_number: 7,
            raw: "hello".to_owned(),
            truncated: false,
            level,
        }
    }

    #[test]
    fn entry_keeps_its_line_number_and_text() {
        let entry = to_proto_entry(entry(None));
        assert_eq!(entry.line_number, 7);
        assert_eq!(entry.raw, "hello");
        assert_eq!(entry.level(), LogLevel::Unspecified);
    }

    #[test]
    fn entry_keeps_its_level() {
        let entry = to_proto_entry(entry(Some(logviewer_domain::LogLevel::Warn)));
        assert_eq!(entry.level(), LogLevel::Warn);
    }

    #[test]
    fn entry_tells_whether_it_was_cut() {
        let whole = entry(None);
        let cut = logviewer_domain::LogEntry {
            truncated: true,
            ..whole.clone()
        };
        assert!(!to_proto_entry(whole).truncated);
        assert!(to_proto_entry(cut).truncated);
    }

    #[tokio::test]
    async fn unknown_file_id_is_refused() {
        let request = Request::new(GetLinesRequest {
            file_id: "42".to_owned(),
            ..GetLinesRequest::default()
        });
        let result = CoreService::default().get_lines(request).await;
        assert!(matches!(result, Err(status) if status.code() == Code::FailedPrecondition));
    }

    #[tokio::test]
    async fn unknown_file_id_cannot_be_closed() {
        let request = Request::new(CloseFileRequest {
            file_id: "42".to_owned(),
        });
        let result = CoreService::default().close_file(request).await;
        assert!(matches!(result, Err(status) if status.code() == Code::FailedPrecondition));
    }

    #[tokio::test]
    async fn missing_file_is_not_found() {
        let request = Request::new(OpenFileRequest {
            path: "does/not/exist.log".to_owned(),
        });
        let result = CoreService::default().open_file(request).await;
        assert!(matches!(result, Err(status) if status.code() == Code::NotFound));
    }

    #[test]
    fn page_size_is_capped() {
        assert_eq!(page_size(50), 50);
        assert_eq!(page_size(MAX_PAGE_LINES), MAX_PAGE_LINES);
        assert_eq!(page_size(u32::MAX), MAX_PAGE_LINES);
    }

    /// Code answered to a `GetLines` with this filter, on a service without open file.
    async fn code_with_filter(filter: Filter) -> Option<Code> {
        let request = Request::new(GetLinesRequest {
            filter: Some(filter),
            ..GetLinesRequest::default()
        });
        let result = CoreService::default().get_lines(request).await;
        result.err().map(|status| status.code())
    }

    #[tokio::test]
    async fn filter_is_refused() {
        let filter = Filter {
            text: "timeout".to_owned(),
            ..Filter::default()
        };
        assert_eq!(code_with_filter(filter).await, Some(Code::Unimplemented));
    }

    #[tokio::test]
    async fn empty_filter_is_accepted() {
        // Past the filter check, the unknown file id is refused.
        let code = code_with_filter(Filter::default()).await;
        assert_eq!(code, Some(Code::FailedPrecondition));
    }
}
