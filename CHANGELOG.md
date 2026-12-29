# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- Repository layout from the specs: Rust workspace in `core/` with the Clean Architecture crates (`logviewer-domain`, `-application`, `-infrastructure`, `-server`, `-wasm`), first `proto/` contract, `docs/`, `samples/`.
- CI for the Core: fmt, clippy and tests on Linux and Windows, WASM build check, `buf` lint.
- Code coverage of the Core with `cargo-llvm-cov`, imported by a SonarCloud analysis run from the CI.
- Dependency checks in CI with `cargo-deny` (advisories, licenses, duplicate crates, sources) and weekly Dependabot updates for Cargo and GitHub Actions.
- README with goals, tech stack, architecture, setup, run and test commands; `CONTRIBUTING.md` with the branch model, commit conventions and PR checklist.
- Core: open a plain text file and read its lines by range (`open_file`, `get_lines`), with LF and CRLF line endings, empty files and a missing trailing newline.
- Core: a line longer than 64 KiB is cut and flagged as `truncated`, also in the gRPC contract, and a page holds 1 MiB of text at most, so that a file without line breaks cannot fill the memory.
- Core: native file reader with positional reads and typed errors (file not found, permission denied), see [ADR 0008](docs/adr/0008-positional-reads-over-mmap.md).
- Server: `logviewer-server` serves `OpenFile` and `GetLines` over gRPC, on `127.0.0.1` only, with a configurable port (`--port`, 50051 by default, 0 for a free port).
- Server: one gRPC status code per Core error, and pages of 1,000 lines at most.
- Client: Avalonia desktop application on .NET 10, split in MVVM projects (`LogViewer.Client.Core`, `.Client.Infrastructure`, `.Client.UI`, `LogViewer.Desktop`), which opens an empty main window.
- Client: `LogViewer.Client.Mocks`, the same views on mocks, for the XAML preview in VS Code and the UI tests.
- Client: the desktop application logs with NLog to the console and to one file per level, from `Info`, or everything with `--debug`.
- Server: every request needs a token, read on the standard input at startup, and the server stops when this input closes.
- Client: the desktop application starts the Core on a free port with a new token, tells when it is not running, and never leaves it behind.
- Client: the desktop application shows the lines of the file given as argument, with their numbers. Lines are read page by page while scrolling, whatever the size of the file, and a message tells when the file is missing or cannot be read.
- Client: the **Open…** button and Ctrl+O open one or several files with the file picker of the system.
- Client: files dropped on the window open, and an indicator tells it while they are over the window.
- Client: each file opens in its own tab, closed with its button or a middle click. Opening a file again shows its tab. A tab keeps its selection and its place in the lines, also horizontally, and comes back at once.
- Client: the horizontal scroll stays where it is after a far jump in the file, with the End key or the scroll bar for instance.
- Client: Ctrl+Tab and Ctrl+Shift+Tab show the next and the previous tab, Ctrl+1 to Ctrl+9 a tab by its position, and Ctrl+W closes the tab. The arrows then move in its lines, without a click.
- Server: `CloseFile` releases a file, when its tab is closed.
- `AGENTS.md`: where each file goes, the C# rules, and the Avalonia documentation to read before changing the interface, for people and AI agents.
- CI for the client: format, build and tests on Linux and Windows, weekly Dependabot updates for NuGet.
