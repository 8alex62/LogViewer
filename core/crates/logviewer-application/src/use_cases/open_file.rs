use crate::ports::{LineIndexer, LogParser, LogSource, SourceError};

use super::{GetLinesError, LinesPage, get_lines};

/// An open log file: where its bytes come from, where its lines are, and how
/// to parse them.
#[derive(Debug)]
pub struct OpenedFile<S, I, P> {
    source: S,
    index: I,
    parser: P,
}

/// Opens a log file: indexes `source` so that its lines can be read by range.
pub fn open_file<S, I, P>(
    source: S,
    mut index: I,
    parser: P,
) -> Result<OpenedFile<S, I, P>, SourceError>
where
    S: LogSource,
    I: LineIndexer,
    P: LogParser,
{
    index.extend(&source)?;
    Ok(OpenedFile {
        source,
        index,
        parser,
    })
}

impl<S, I, P> OpenedFile<S, I, P>
where
    S: LogSource,
    I: LineIndexer,
    P: LogParser,
{
    /// Number of lines of the file.
    pub fn line_count(&self) -> u64 {
        self.index.line_count()
    }

    /// Returns the entries of the lines `[start, start + count)`, see [`get_lines`].
    pub fn get_lines(&self, start: u64, count: u32) -> Result<LinesPage, GetLinesError> {
        get_lines(&self.source, &self.index, &self.parser, start, count)
    }
}

#[cfg(test)]
mod tests {
    use std::ops::Range;

    use logviewer_domain::LogEntry;

    use super::open_file;
    use crate::ports::{LineIndexer, LogParser, LogSource, SourceError};
    use crate::use_cases::GetLinesError;

    // ---------- test doubles ----------

    /// Two lines in memory: "ab" and "cd".
    struct FakeSource;

    impl LogSource for FakeSource {
        fn len(&self) -> u64 {
            5
        }

        fn read_at(&self, offset: u64, buf: &mut [u8]) -> Result<usize, SourceError> {
            let offset = usize::try_from(offset).unwrap_or(usize::MAX);
            let rest = b"ab\ncd".get(offset..).unwrap_or_default();
            let n = rest.len().min(buf.len());
            buf[..n].copy_from_slice(&rest[..n]);
            Ok(n)
        }
    }

    /// A source whose reads always fail.
    struct BrokenSource;

    impl LogSource for BrokenSource {
        fn len(&self) -> u64 {
            5
        }

        fn read_at(&self, _offset: u64, _buf: &mut [u8]) -> Result<usize, SourceError> {
            Err(SourceError::Io("disk unplugged".to_owned()))
        }
    }

    /// Knows no line until `extend` is called.
    #[derive(Default)]
    struct FakeIndex(Vec<Range<u64>>);

    impl LineIndexer for FakeIndex {
        fn extend(&mut self, source: &dyn LogSource) -> Result<u64, SourceError> {
            source.read_at(0, &mut [0u8; 1])?;
            self.0 = vec![0..2, 3..5];
            Ok(2)
        }

        fn line_count(&self) -> u64 {
            self.0.len() as u64
        }

        fn locate(
            &self,
            _source: &dyn LogSource,
            line: u64,
        ) -> Result<Option<Range<u64>>, SourceError> {
            Ok(usize::try_from(line)
                .ok()
                .and_then(|i| self.0.get(i).cloned()))
        }
    }

    /// Copies the text as is.
    struct EchoParser;

    impl LogParser for EchoParser {
        fn parse(&self, line_number: u64, raw: &str) -> LogEntry {
            LogEntry {
                line_number,
                raw: raw.to_owned(),
                truncated: false,
                level: None,
            }
        }
    }

    // ---------- tests ----------

    #[test]
    fn opening_indexes_the_source() -> Result<(), SourceError> {
        let file = open_file(FakeSource, FakeIndex::default(), EchoParser)?;
        assert_eq!(file.line_count(), 2);
        Ok(())
    }

    #[test]
    fn returns_the_requested_lines() -> Result<(), GetLinesError> {
        let file = open_file(FakeSource, FakeIndex::default(), EchoParser)?;
        let page = file.get_lines(1, 10)?;
        assert_eq!(page.total_lines, 2);
        assert_eq!(page.entries.len(), 1);
        assert_eq!(page.entries[0].raw, "cd");
        Ok(())
    }

    #[test]
    fn a_source_that_cannot_be_read_is_not_opened() {
        let result = open_file(BrokenSource, FakeIndex::default(), EchoParser);
        assert!(matches!(result, Err(SourceError::Io(_))));
    }
}
