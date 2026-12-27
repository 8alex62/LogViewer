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
    FileHandle, GetLinesRequest, GetLinesResponse, LogEntry, LogFormat, LogLevel, OpenFileRequest,
    OpenFileResponse,
};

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
            .map_err(|error| Status::unknown(error.to_string()))?;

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

        let file = self
            .files
            .read()
            .await
            .get(&request.file_id)
            .cloned()
            .ok_or_else(|| Status::not_found("unknown file id"))?;

        let page = spawn_blocking(move || file.get_lines(request.offset, request.count))
            .await
            .map_err(|error| Status::internal(error.to_string()))?
            .map_err(|error| Status::unknown(error.to_string()))?;

        Ok(Response::new(GetLinesResponse {
            total_lines: page.total_lines,
            entries: page.entries.into_iter().map(to_proto_entry).collect(),
        }))
    }
}

/// Opens and indexes a file of the disk, and returns it with its size in bytes.
fn open_local_file(path: &str) -> Result<(LocalFile, u64), SourceError> {
    let source = FileSource::open(path)?;
    let size = source.len();
    let file = open_file(source, LineIndex::default(), PlainTextParser)?;
    Ok((file, size))
}

fn to_proto_entry(entry: logviewer_domain::LogEntry) -> LogEntry {
    LogEntry {
        line_number: entry.line_number,
        raw: entry.raw,
        level: to_proto_level(entry.level).into(),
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

    use super::{CoreService, to_proto_entry};
    use crate::grpc::proto::log_viewer_service_server::LogViewerService;
    use crate::grpc::proto::{GetLinesRequest, LogLevel};

    fn entry(level: Option<logviewer_domain::LogLevel>) -> logviewer_domain::LogEntry {
        logviewer_domain::LogEntry {
            line_number: 7,
            raw: "hello".to_owned(),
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

    #[tokio::test]
    async fn unknown_file_id_is_refused() {
        let request = Request::new(GetLinesRequest {
            file_id: "42".to_owned(),
            ..GetLinesRequest::default()
        });
        let result = CoreService::default().get_lines(request).await;
        assert!(matches!(result, Err(status) if status.code() == Code::NotFound));
    }
}
