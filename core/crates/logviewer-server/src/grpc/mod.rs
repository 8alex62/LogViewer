//! gRPC services (tonic): token check and proto ↔ domain mapping.

mod service;
mod status;
mod token;

pub use proto::log_viewer_service_server::LogViewerServiceServer;
pub use service::CoreService;
pub use token::Token;

/// Messages and service generated from `/proto` by `build.rs`.
#[allow(unused_qualifications, clippy::pedantic)]
mod proto {
    tonic::include_proto!("logviewer.v1");
}
