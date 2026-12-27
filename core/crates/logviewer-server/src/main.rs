//! `LogViewer` desktop sidecar.
//!
//! Spawned by the desktop UI as a child process, bound to `127.0.0.1` with a
//! shared token; exposes the Core over gRPC. This is the composition root:
//! it picks the `native` infrastructure and hands it to the use cases.
//!
//! The shared token is not checked yet.

mod config;
mod grpc;

use std::error::Error;

use tokio::net::TcpListener;
use tonic::transport::Server;
use tonic::transport::server::TcpIncoming;

use crate::config::Config;
use crate::grpc::{CoreService, LogViewerServiceServer};

#[tokio::main]
async fn main() -> Result<(), Box<dyn Error>> {
    let config = Config::from_args(std::env::args().skip(1))?;
    let listener = TcpListener::bind(config.address()).await?;
    println!("logviewer-server listening on {}", listener.local_addr()?);

    Server::builder()
        .add_service(LogViewerServiceServer::new(CoreService::default()))
        .serve_with_incoming(TcpIncoming::from(listener))
        .await?;
    Ok(())
}
