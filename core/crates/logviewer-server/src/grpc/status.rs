//! gRPC status of each Core error, so that the client can tell them apart.

use logviewer_application::ports::SourceError;
use logviewer_application::use_cases::GetLinesError;
use tonic::Status;

/// Status of an error raised while opening or reading a file.
///
/// Other I/O errors are `UNKNOWN`: `INTERNAL` is kept for the bugs of the server.
pub fn from_source_error(error: &SourceError) -> Status {
    let message = error.to_string();
    match error {
        SourceError::NotFound => Status::not_found(message),
        SourceError::PermissionDenied => Status::permission_denied(message),
        SourceError::Io(_) => Status::unknown(message),
    }
}

/// Status of an error raised while reading a page of lines.
pub fn from_get_lines_error(error: &GetLinesError) -> Status {
    match error {
        GetLinesError::OutOfRange { .. } => Status::out_of_range(error.to_string()),
        GetLinesError::Source(source) => from_source_error(source),
    }
}

/// Status of a file id that is not open.
///
/// Not `NOT_FOUND`, which means that the file is missing from the disk: here the
/// client only has to call `OpenFile` again.
pub fn unknown_file_id() -> Status {
    Status::failed_precondition("unknown file id: open the file first")
}

#[cfg(test)]
mod tests {
    use logviewer_application::ports::SourceError;
    use logviewer_application::use_cases::GetLinesError;
    use tonic::Code;

    use super::{from_get_lines_error, from_source_error, unknown_file_id};

    #[test]
    fn missing_file_is_not_found() {
        let status = from_source_error(&SourceError::NotFound);
        assert_eq!(status.code(), Code::NotFound);
    }

    #[test]
    fn unreadable_file_is_permission_denied() {
        let status = from_source_error(&SourceError::PermissionDenied);
        assert_eq!(status.code(), Code::PermissionDenied);
    }

    #[test]
    fn other_io_error_is_unknown_and_keeps_its_message() {
        let status = from_source_error(&SourceError::Io("disk unplugged".to_owned()));
        assert_eq!(status.code(), Code::Unknown);
        assert_eq!(status.message(), "I/O error: disk unplugged");
    }

    #[test]
    fn start_past_the_last_line_is_out_of_range() {
        let status = from_get_lines_error(&GetLinesError::OutOfRange { start: 9, total: 3 });
        assert_eq!(status.code(), Code::OutOfRange);
        assert_eq!(
            status.message(),
            "line 9 is out of range: the file has 3 lines"
        );
    }

    #[test]
    fn source_error_of_a_page_keeps_its_code() {
        let error = GetLinesError::Source(SourceError::PermissionDenied);
        assert_eq!(from_get_lines_error(&error).code(), Code::PermissionDenied);
    }

    #[test]
    fn unknown_file_id_is_not_a_missing_file() {
        assert_eq!(unknown_file_id().code(), Code::FailedPrecondition);
    }
}
