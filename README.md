# LogViewer

[![Core CI](https://github.com/8alex62/LogViewer/actions/workflows/core.yml/badge.svg?branch=develop)](https://github.com/8alex62/LogViewer/actions/workflows/core.yml?query=branch%3Adevelop)
[![Quality gate status](https://sonarcloud.io/api/project_badges/measure?project=8alex62_LogViewer&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=8alex62_LogViewer)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)

A fast, privacy-first viewer for large log files, on desktop (Windows, Linux) and in the browser.

> **Status:** early development (Sprint 2, *Desktop walking skeleton*). The Core opens plain text files and serves their lines over gRPC; the desktop client shows the files that the user chooses, or the one given as argument, each in its tab.

## Goals

- Open multi-gigabyte log files instantly: files are indexed by line offsets and read by ranges, never loaded whole in memory.
- Filter by level, date range, keyword or regex, search, bookmark and merge several files by timestamp.
- **Privacy:** log files never leave the user's machine. In the browser they are read in place by a Web Worker; nothing is uploaded and nothing is persisted unless the user opts in ([ADR 0005](docs/adr/0005-privacy-logs-never-leave-the-machine.md)).

## Tech stack

| Area | Technology |
|---|---|
| Core | Rust 1.100 (edition 2024), Cargo workspace, `thiserror` |
| Desktop transport | gRPC with Protocol Buffers (`tonic` / `prost`), Core runs as a sidecar on `127.0.0.1` |
| Web transport | Core compiled to `wasm32-unknown-unknown` (`wasm-bindgen`) in a Web Worker, protobuf `Envelope` over `postMessage` |
| Contract | `proto/` linted with [`buf`](https://buf.build) (STANDARD rules) |
| UI | C# / [Avalonia](https://avaloniaui.net) on .NET 10 (desktop, WASM later), MVVM with [ReactiveUI](https://www.reactiveui.net) |
| CI | GitHub Actions. Core: fmt, clippy, tests on Linux + Windows, WASM build, `buf lint`. Client: format, build and tests on Linux + Windows |

The reasons behind these choices are recorded in the [ADRs](docs/adr/README.md).

## Architecture

Two components share one Protocol Buffers contract; only the transport depends on the deployment mode.

```mermaid
flowchart LR
    subgraph Desktop
        UI1[Avalonia desktop UI] -- gRPC on 127.0.0.1 + token --> S[logviewer-server]
    end
    subgraph Browser
        UI2[Avalonia WASM UI] -- postMessage Envelope --> W[logviewer-wasm in a Web Worker]
    end
    S --> CORE[(Core: domain + application + infrastructure)]
    W --> CORE
```

The Core follows Clean Architecture, one crate per layer; dependencies only point inward:

| Layer | Crate | Responsibility |
|---|---|---|
| Domain | `logviewer-domain` | Entities: `LogEntry`, `LogLevel`, `Filter` |
| Application | `logviewer-application` | Use cases and ports (`LogSource`, `LogParser`) |
| Infrastructure | `logviewer-infrastructure` | Line index, parsers, format detection; readers behind the `native` / `browser` features |
| Presentation (desktop) | `logviewer-server` (bin) | gRPC service, composition root |
| Presentation (web) | `logviewer-wasm` (cdylib) | `wasm-bindgen` entry point, composition root |

Layer rules and details: [docs/architecture.md](docs/architecture.md).

## Repository layout

| Path | Content |
|---|---|
| `core/` | Rust Core: Cargo workspace, crates under `core/crates/` |
| `client/` | C# client: Avalonia solution, projects under `client/src/`, mocks under `client/mocks/`, tests under `client/tests/` |
| `proto/` | Protocol Buffers contract (`logviewer/v1/`) shared by the Core and the client |
| `docs/` | Specs pointer, architecture summary, [ADRs](docs/adr/README.md) |
| `samples/` | Synthetic log files for tests and demos ([rules](samples/README.md)) |
| `.github/` | CI workflows, issue and PR templates |

## Getting started

### Prerequisites

- [rustup](https://rustup.rs). The toolchain (Rust 1.100 with `rustfmt`, `clippy` and the `wasm32-unknown-unknown` target) is pinned in `core/rust-toolchain.toml` and installed automatically on the first `cargo` command in `core/`.
- [Git](https://git-scm.com).
- Optional: the [`buf` CLI](https://buf.build/docs/installation) to lint the proto contract.
- For the client: the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). `client/global.json` selects it when several SDKs are installed.

### Clone and build

```bash
git clone https://github.com/8alex62/LogViewer.git
cd LogViewer/core
cargo build --workspace
cd ../client
dotnet build
```

### Run

```bash
cd core
cargo build -p logviewer-server   # desktop sidecar, started by the client
cargo build -p logviewer-wasm --target wasm32-unknown-unknown   # web Core
```

```bash
cd client
dotnet run --project src/LogViewer.Desktop -- ../samples/plain/simple-lf.log   # desktop client and its Core, on a file
dotnet run --project mocks/LogViewer.Client.Mocks                              # same views on mocks, without the Core
```

Open other files with the **Open…** button or Ctrl+O, or drop them on the window: each one has its tab, closed with its button or a middle click.

| Shortcut | Action |
|---|---|
| Ctrl+O | Open files |
| Ctrl+Tab, Ctrl+Shift+Tab | Next tab, previous tab |
| Ctrl+1 to Ctrl+9 | Tab at this position |
| Ctrl+W | Close the tab |

The desktop client starts the Core, on a free port with a new token, and stops it when it closes. The build of the client copies the Core that Cargo built (`core/target/debug`, or `release` with `-c Release`): after a change in the Core, run `cargo build` before `dotnet run`. Without it, the window tells that the Core is not running.

The desktop client writes its own logs to the console and to one file per level (`info.log`, `warn.log`, `error.log`…), in `%LOCALAPPDATA%\LogViewer\logs` on Windows and `~/.local/share/LogViewer/logs` on Linux. A file that reaches 5 MiB becomes `info_01.log`, and only one old file is kept per level. Add `--debug` to get the debug and trace logs too:

```bash
dotnet run --project src/LogViewer.Desktop -- --debug
```

To preview a view in VS Code, install the recommended Avalonia extension, open the `.axaml` file, run **Avalonia: Select Previewer Project** and choose `LogViewer.Client.Mocks`. Bindings are in the code-behind: after changing one, run **Avalonia: Rebuild Project and Restart Previewer**.

### Check the server by hand

Install [`grpcurl`](https://github.com/fullstorydev/grpcurl) (`winget install fullstorydev.grpcurl` on Windows) and run everything from `core/`. Start the server in a first terminal:

```bash
cargo run -p logviewer-server -- --port 50051   # 50051 is also the default port
```

The server first waits for its token: type `test`, then Enter. It stops when its input closes, or with Ctrl+C.

In a second one, open a sample. A relative path starts from the folder of the server:

```bash
grpcurl -plaintext -H 'authorization: Bearer test' -import-path ../proto -proto logviewer/v1/logviewer.proto -d '{"path": "../samples/plain/simple-lf.log"}' 127.0.0.1:50051 logviewer.v1.LogViewerService/OpenFile
```

Then read its last lines, with the `id` of the previous answer (`0` for the first file):

```bash
grpcurl -plaintext -H 'authorization: Bearer test' -import-path ../proto -proto logviewer/v1/logviewer.proto -d '{"file_id": "0", "offset": 3, "count": 10}' 127.0.0.1:50051 logviewer.v1.LogViewerService/GetLines
```

The answer holds `"totalLines": "5"` and the lines 3 and 4. A path that does not exist answers `NotFound`, and a request without the token `Unauthenticated`.

## Tests and quality checks

These are the same commands as the CI, so a green run locally means a green CI.

### Core

Run from `core/`:

```bash
cargo fmt --all -- --check
cargo clippy --workspace --all-targets --all-features -- -D warnings
cargo test --workspace --all-features
cargo clippy -p logviewer-wasm --target wasm32-unknown-unknown -- -D warnings
```

Coverage uses [cargo-llvm-cov](https://github.com/taiki-e/cargo-llvm-cov) (`cargo install cargo-llvm-cov`, `rustup component add llvm-tools-preview`). `cargo llvm-cov --workspace --all-features --open` opens the HTML report; the CI sends the LCOV report to SonarCloud.

Dependencies are checked with [cargo-deny](https://github.com/EmbarkStudios/cargo-deny) (`cargo install cargo-deny`, then `cargo deny check`): RustSec advisories, licenses compatible with Apache-2.0, duplicate crates and sources, as set in `core/deny.toml`. Dependabot opens weekly update PRs against `develop` for Cargo and GitHub Actions.

Test a single crate with `cargo test -p logviewer-infrastructure`. Lint the contract from the repository root with `buf lint`.

### Client

Some tests start the real Core: build it first, in `core/`, with `cargo build -p logviewer-server --release`. Then run from `client/`:

```bash
dotnet format --verify-no-changes
dotnet build -c Release -warnaserror
dotnet test -c Release --no-build
```

| Tests | What they check |
|---|---|
| `LogViewer.Client.Core.Tests` | View models, without a UI |
| `LogViewer.Client.UI.Tests` | Views, without a screen, on the mocks |
| `LogViewer.Desktop.Tests` | The real application starts (some versions of the UI packages build together but crash at startup), its logs, the life of the Core (normal exit, application or Core killed, missing Core, wrong token), and the gRPC client with the real Core |

`.editorconfig` sets the C# style, and the build refuses code that breaks it: block-scoped namespaces with the `using` directives inside, `this.` before fields and properties, and explicit types instead of `var`. Assertions are written with [Shouldly](https://docs.shouldly.org). NuGet versions are all set in `client/Directory.Packages.props`.

Avalonia sends anonymous statistics **when the client is built**, never when it runs. Set the environment variable `AVALONIA_TELEMETRY_OPTOUT=1` to turn them off on your machine; the CI does.

## Contributing

Branch model, commit conventions (gitmoji) and the PR checklist are in [CONTRIBUTING.md](CONTRIBUTING.md). Work is tracked in Fibery (user stories `US-n`, tasks `T-n`).

### AI agent tooling

Optional: install [Repowise](https://docs.repowise.dev) (`uv tool install repowise`, then `repowise init` at the repo root) to give AI coding agents a local index of the codebase; `.claude/CLAUDE.md` and `.github/copilot-instructions.md` expect it.

## License

[Apache 2.0](LICENSE)
