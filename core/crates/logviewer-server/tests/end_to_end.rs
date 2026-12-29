//! Starts the real server and talks to it over gRPC, like the desktop UI will.

use std::error::Error;
use std::io::{self, BufRead, BufReader, Write};
use std::process::{Child, Command, Stdio};
use std::time::{Duration, Instant};

use tonic::service::interceptor::InterceptedService;
use tonic::transport::Channel;
use tonic::{Code, Request, Status};

use proto::log_viewer_service_client::LogViewerServiceClient;
use proto::{CloseFileRequest, GetLinesRequest, LogFormat, OpenFileRequest};

/// Client generated from `/proto` by `build.rs`.
#[allow(unused_qualifications, clippy::pedantic)]
mod proto {
    tonic::include_proto!("logviewer.v1");
}

const SAMPLE: &str = concat!(
    env!("CARGO_MANIFEST_DIR"),
    "/../../../samples/plain/simple-lf.log"
);

const TOKEN: &str = "token-of-the-tests";

/// A client that sends a token with every request.
type Client = LogViewerServiceClient<
    InterceptedService<Channel, Box<dyn FnMut(Request<()>) -> Result<Request<()>, Status> + Send>>,
>;

/// A running server, killed when the test ends, even if it fails.
struct RunningServer(Child);

impl RunningServer {
    /// Starts the server on a free port.
    fn start() -> io::Result<Self> {
        let mut server = Command::new(env!("CARGO_BIN_EXE_logviewer-server"))
            .args(["--port", "0"])
            .stdin(Stdio::piped())
            .stdout(Stdio::piped())
            .spawn()
            .map(Self)?;
        if let Some(stdin) = &mut server.0.stdin {
            writeln!(stdin, "{TOKEN}")?;
        }
        Ok(server)
    }

    /// Waits until the server listens, then connects a client to it.
    async fn connect(&mut self) -> Result<Client, Box<dyn Error>> {
        self.connect_with(Some(TOKEN)).await
    }

    /// Same as `connect`, with another token or none.
    async fn connect_with(&mut self, token: Option<&str>) -> Result<Client, Box<dyn Error>> {
        let stdout = self.0.stdout.take().ok_or("already connected")?;
        let mut line = String::new();
        BufReader::new(stdout).read_line(&mut line)?;
        let address = line
            .trim_end()
            .strip_prefix("logviewer-server listening on ")
            .ok_or_else(|| format!("unexpected output: {line:?}"))?;
        let channel = Channel::from_shared(format!("http://{address}"))?
            .connect()
            .await?;
        let authorization = token
            .map(|token| format!("Bearer {token}").parse())
            .transpose()?;
        Ok(LogViewerServiceClient::with_interceptor(
            channel,
            Box::new(move |mut request| {
                if let Some(value) = authorization.clone() {
                    request.metadata_mut().insert("authorization", value);
                }
                Ok(request)
            }),
        ))
    }

    /// Waits until the server stops by itself.
    fn wait_for_exit(&mut self) -> Result<bool, Box<dyn Error>> {
        let start = Instant::now();
        while start.elapsed() < Duration::from_secs(10) {
            if let Some(status) = self.0.try_wait()? {
                return Ok(status.success());
            }
            std::thread::sleep(Duration::from_millis(20));
        }
        Err("the server still runs".into())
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
async fn closing_a_file_keeps_the_others_open() -> Result<(), Box<dyn Error>> {
    let mut server = RunningServer::start()?;
    let mut client = server.connect().await?;

    let mut ids = Vec::new();
    for _ in 0..2 {
        let request = OpenFileRequest {
            path: SAMPLE.to_owned(),
        };
        let response = client.open_file(request).await?.into_inner();
        ids.push(response.file.ok_or("no file in the response")?.id);
    }
    let lines_of = |id: &String| GetLinesRequest {
        file_id: id.clone(),
        offset: 0,
        count: 1,
        filter: None,
    };

    let request = CloseFileRequest {
        file_id: ids[0].clone(),
    };
    client.close_file(request).await?;

    let closed = client.get_lines(lines_of(&ids[0])).await;
    assert!(matches!(closed, Err(status) if status.code() == Code::FailedPrecondition));
    let open = client.get_lines(lines_of(&ids[1])).await?.into_inner();
    assert_eq!(open.total_lines, 5);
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

#[tokio::test]
async fn requests_without_the_token_are_refused() -> Result<(), Box<dyn Error>> {
    for token in [None, Some("wrong")] {
        let mut server = RunningServer::start()?;
        let mut client = server.connect_with(token).await?;

        let request = OpenFileRequest {
            path: SAMPLE.to_owned(),
        };
        let opened = client.open_file(request).await;
        assert!(matches!(opened, Err(status) if status.code() == Code::Unauthenticated));

        let lines = client.get_lines(GetLinesRequest::default()).await;
        assert!(matches!(lines, Err(status) if status.code() == Code::Unauthenticated));
    }
    Ok(())
}

// The system closes the standard input when the UI ends, even if it crashes.
#[tokio::test]
async fn stops_when_the_standard_input_closes() -> Result<(), Box<dyn Error>> {
    let mut server = RunningServer::start()?;
    let _client = server.connect().await?;

    drop(server.0.stdin.take());

    assert!(server.wait_for_exit()?);
    Ok(())
}

#[test]
fn does_not_start_without_a_token() -> Result<(), Box<dyn Error>> {
    let output = Command::new(env!("CARGO_BIN_EXE_logviewer-server"))
        .args(["--port", "0"])
        .stdin(Stdio::null())
        .output()?;

    assert!(!output.status.success());
    assert_eq!(String::from_utf8(output.stdout)?, "");
    Ok(())
}
