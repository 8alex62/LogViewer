//! Generates the Rust code of the gRPC contract from `/proto`.
use std::error::Error;

const PROTO_DIR: &str = "../../../proto";

fn main() -> Result<(), Box<dyn Error>> {
    println!("cargo:rerun-if-changed={PROTO_DIR}");
    let contract = protox::compile(["logviewer/v1/logviewer.proto"], [PROTO_DIR])?;
    tonic_prost_build::configure()
        // Calls not written yet answer `unimplemented`.
        .generate_default_stubs(true)
        .compile_fds(contract)?;
    Ok(())
}
