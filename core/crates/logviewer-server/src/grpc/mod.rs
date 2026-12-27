//! gRPC services (tonic): token check and proto ↔ domain mapping.

/// Messages and service generated from `/proto` by `build.rs`.
#[allow(unused_qualifications, clippy::pedantic)]
mod proto {
    tonic::include_proto!("logviewer.v1");
}
