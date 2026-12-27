//! Desktop reader: local file read by ranges (ADR 0008).
use std::fs::File;
use std::io;
use std::path::Path;

use logviewer_application::ports::{LogSource, SourceError};

/// A local file, read on demand and never loaded whole in memory.
#[derive(Debug)]
pub struct FileSource {
    file: File,
    /// Size when the file was opened.
    len: u64,
}

impl FileSource {
    /// Opens the file at `path` for reading.
    pub fn open(path: impl AsRef<Path>) -> Result<Self, SourceError> {
        let file = File::open(path).map_err(|e| to_source_error(&e))?;
        let metadata = file.metadata().map_err(|e| to_source_error(&e))?;

        if metadata.is_dir() {
            return Err(SourceError::Io("the path is a directory".to_owned()));
        }

        Ok(Self {
            file,
            len: metadata.len(),
        })
    }
}

impl LogSource for FileSource {
    fn len(&self) -> u64 {
        self.len
    }

    fn read_at(&self, offset: u64, buf: &mut [u8]) -> Result<usize, SourceError> {
        // Past i64::MAX the OS returns an error; the port promises an end of source.
        let end = offset.saturating_add(buf.len() as u64);
        if i64::try_from(end).is_err() {
            return Ok(0);
        }
        read_at(&self.file, offset, buf).map_err(|e| to_source_error(&e))
    }
}

#[cfg(unix)]
fn read_at(file: &File, offset: u64, buf: &mut [u8]) -> io::Result<usize> {
    std::os::unix::fs::FileExt::read_at(file, buf, offset)
}

#[cfg(windows)]
fn read_at(file: &File, offset: u64, buf: &mut [u8]) -> io::Result<usize> {
    std::os::windows::fs::FileExt::seek_read(file, buf, offset)
}

fn to_source_error(error: &io::Error) -> SourceError {
    match error.kind() {
        io::ErrorKind::NotFound => SourceError::NotFound,
        io::ErrorKind::PermissionDenied => SourceError::PermissionDenied,
        _ => SourceError::Io(error.to_string()),
    }
}

#[cfg(test)]
mod tests {
    use super::{FileSource, to_source_error};
    use logviewer_application::ports::{LogSource, SourceError};
    use std::io;

    const SAMPLE: &str = concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../samples/plain/simple-lf.log"
    );

    #[test]
    fn missing_file_is_not_found() {
        assert!(matches!(
            FileSource::open("does/not/exist.log"),
            Err(SourceError::NotFound)
        ));
    }

    #[test]
    fn returns_zero_past_the_end() -> Result<(), SourceError> {
        let source = FileSource::open(SAMPLE)?;
        let mut buf = [0u8; 4];
        assert_eq!(source.read_at(source.len(), &mut buf)?, 0);
        assert_eq!(source.read_at(u64::MAX, &mut buf)?, 0);
        Ok(())
    }

    #[test]
    fn permission_denied_is_mapped() {
        let error = io::Error::from(io::ErrorKind::PermissionDenied);
        assert!(matches!(
            to_source_error(&error),
            SourceError::PermissionDenied
        ));
    }

    #[test]
    fn directory_is_refused() {
        assert!(FileSource::open(env!("CARGO_MANIFEST_DIR")).is_err());
    }

    #[test]
    fn len_is_the_file_size() -> Result<(), SourceError> {
        assert_eq!(FileSource::open(SAMPLE)?.len(), 334);
        Ok(())
    }

    #[test]
    fn reads_from_the_middle() -> Result<(), SourceError> {
        let source = FileSource::open(SAMPLE)?;
        let mut buf = [0u8; 4];
        assert_eq!(source.read_at(24, &mut buf)?, 4);
        assert_eq!(&buf, b"INFO");
        Ok(())
    }
}
