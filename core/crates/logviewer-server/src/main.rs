//! `LogViewer` desktop sidecar.
//!
//! Spawned by the desktop UI as a child process, bound to `127.0.0.1` with a
//! shared token; exposes the Core over gRPC. This is the composition root:
//! it picks the `native` infrastructure and hands it to the use cases.
//!
//! The UI talks to the process itself through its standard streams:
//!
//! - input: the UI writes the token on the first line, then keeps the stream
//!   open. The server stops when it closes, so it never outlives the UI;
//! - output: the server writes its address once it accepts connections.

mod config;
mod grpc;

use std::error::Error;
use std::{io, process, thread};

use tokio::net::TcpListener;
use tonic::transport::Server;
use tonic::transport::server::TcpIncoming;

use crate::config::Config;
use crate::grpc::{CoreService, LogViewerServiceServer, Token};

#[tokio::main]
async fn main() -> Result<(), Box<dyn Error>> {
    let config = Config::from_args(std::env::args().skip(1))?;
    let token = Token::read_line(&mut io::stdin().lock())?;
    stop_with_the_ui();

    let listener = TcpListener::bind(config.address()).await?;
    println!("logviewer-server listening on {}", listener.local_addr()?);

    let service =
        LogViewerServiceServer::with_interceptor(CoreService::default(), move |request| {
            token.check(request)
        });
    Server::builder()
        .add_service(service)
        .serve_with_incoming(TcpIncoming::from(listener))
        .await?;
    Ok(())
}

/// Ends the process when the UI closes the standard input, or dies.
///
/// It does not wait for the requests in progress: nobody is left to read their
/// answers, and the server only reads files.
fn stop_with_the_ui() {
    thread::spawn(|| {
        let _ = io::copy(&mut io::stdin(), &mut io::sink());
        process::exit(0);
    });
}
