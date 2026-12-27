//! Starts the real server and talks to it over gRPC, like the desktop UI will.

use std::error::Error;
use std::io::{self, BufRead, BufReader};
use std::process::{Child, Command, Stdio};

use tonic::Code;
use tonic::transport::Channel;

use proto::log_viewer_service_client::LogViewerServiceClient;
use proto::{GetLinesRequest, LogFormat, OpenFileRequest};

/// Client generated from `/proto` by `build.rs`.
#[allow(unused_qualifications, clippy::pedantic)]
mod proto {
    tonic::include_proto!("logviewer.v1");
}

const SAMPLE: &str = concat!(
    env!("CARGO_MANIFEST_DIR"),
    "/../../../samples/plain/simple-lf.log"
);

/// A running server, killed when the test ends, even if it fails.
struct RunningServer(Child);

impl RunningServer {
    /// Starts the server on a free port.
    fn start() -> io::Result<Self> {
        Command::new(env!("CARGO_BIN_EXE_logviewer-server"))
            .args(["--port", "0"])
            .stdout(Stdio::piped())
            .spawn()
            .map(Self)
    }

    /// Waits until the server listens, then connects a client to it.
    async fn connect(&mut self) -> Result<LogViewerServiceClient<Channel>, Box<dyn Error>> {
        let stdout = self.0.stdout.take().ok_or("already connected")?;
        let mut line = String::new();
        BufReader::new(stdout).read_line(&mut line)?;
        let address = line
            .trim_end()
            .strip_prefix("logviewer-server listening on ")
            .ok_or_else(|| format!("unexpected output: {line:?}"))?;
        Ok(LogViewerServiceClient::connect(format!("http://{address}")).await?)
    }
}

impl Drop for RunningServer {
    fn drop(&mut self) {
        let _ = self.0.kill();
        let _ = self.0.wait();
    }
}

#[tokio::test]
async fn opens_a_file_and_reads_its_lines() -> Result<(), Box<dyn Error>> {
    let mut server = RunningServer::start()?;
    let mut client = server.connect().await?;

    let request = OpenFileRequest {
        path: SAMPLE.to_owned(),
    };
    let response = client.open_file(request).await?.into_inner();
    let file = response.file.ok_or("no file in the response")?;
    assert_eq!(file.detected_format(), LogFormat::PlainText);
    assert_eq!(file.size, 334);

    let request = GetLinesRequest {
        file_id: file.id,
        offset: 3,
        count: 10,
        filter: None,
    };
    let page = client.get_lines(request).await?.into_inner();
    let lines: Vec<_> = page
        .entries
        .iter()
        .map(|entry| (entry.line_number, entry.raw.as_str()))
        .collect();
    assert_eq!(page.total_lines, 5);
    assert_eq!(
        lines,
        [
            (
                3,
                "2026-11-15 10:00:02.500 ERROR app.db       Connection refused (attempt 1/3)"
            ),
            (4, "2026-11-15 10:00:05.500 INFO  app.db       Connected"),
        ]
    );
    Ok(())
}

#[tokio::test]
async fn long_lines_are_cut_and_fit_in_a_message() -> Result<(), Box<dyn Error>> {
    // 100 lines of 100 KiB: over the 4 MiB accepted by the client, even once cut.
    let path = concat!(env!("CARGO_TARGET_TMPDIR"), "/long-lines.log");
    std::fs::write(path, format!("{}\n", "x".repeat(100 * 1024)).repeat(100))?;

    let mut server = RunningServer::start()?;
    let mut client = server.connect().await?;

    let request = OpenFileRequest {
        path: path.to_owned(),
    };
    let response = client.open_file(request).await?.into_inner();
    let file = response.file.ok_or("no file in the response")?;

    let request = GetLinesRequest {
        file_id: file.id,
        offset: 0,
        count: 100,
        filter: None,
    };
    let page = client.get_lines(request).await?.into_inner();
    assert_eq!(page.total_lines, 100);
    assert_eq!(page.entries.len(), 16);
    assert!(
        page.entries
            .iter()
            .all(|entry| entry.truncated && entry.raw.len() == 64 * 1024)
    );
    Ok(())
}

#[tokio::test]
async fn missing_file_is_not_found() -> Result<(), Box<dyn Error>> {
    let mut server = RunningServer::start()?;
    let mut client = server.connect().await?;

    let request = OpenFileRequest {
        path: "does/not/exist.log".to_owned(),
    };
    let result = client.open_file(request).await;
    assert!(matches!(result, Err(status) if status.code() == Code::NotFound));
    Ok(())
}
