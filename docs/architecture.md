# Architecture

> Source of truth: the LogViewer specs in Fibery (§4 Architecture, §7 Repository Structure).
> This page summarizes what the code must respect; update both together.

## Overview

Two components share one Protocol Buffers contract (`/proto`); only the transport depends on the deployment mode.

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

- **Core (Rust, `core/`)**: reads, indexes, parses, filters and searches logs.
- **Client (C# / Avalonia, `client/`)**: MVVM UI, client of the Core.

## Core: Clean Architecture

| Layer | Crate | Responsibility | May depend on |
|---|---|---|---|
| Domain | `logviewer-domain` | Entities: `LogEntry`, `LogLevel`, `LogFormat`, `Filter` | nothing |
| Application | `logviewer-application` | Use cases (`OpenFile`, `GetLines`, `Filter`, `Search`, `Tail`) and ports (`LogSource`, `LogParser`, `LineIndexer`) | domain |
| Infrastructure | `logviewer-infrastructure` | Line index, parsers, format detection; readers behind features `native` / `browser` | application, domain |
| Presentation (desktop) | `logviewer-server` (bin) | gRPC (tonic), token check, proto ↔ domain mapping, composition root | all, `native` |
| Presentation (web) | `logviewer-wasm` (cdylib) | `wasm-bindgen` entry point, envelope dispatch, proto ↔ domain mapping, composition root | all, `browser` |

```mermaid
flowchart BT
    domain[logviewer-domain]
    application[logviewer-application] --> domain
    infrastructure[logviewer-infrastructure] --> application
    infrastructure --> domain
    server[logviewer-server] --> infrastructure
    wasm[logviewer-wasm] --> infrastructure
```

### Rules

1. Dependencies only point inward (down the table). The domain has no dependency at all.
2. The application layer talks to files only through the `LogSource` port, so the same use cases run on desktop and in WASM.
3. Platform code (file access, `notify`, `web-sys`…) lives only in `logviewer-infrastructure`, behind the `native` or `browser` feature.
4. Transport code (`tonic`, `prost`, `wasm-bindgen`) lives only in the presentation crates.
5. Libraries return typed errors (`thiserror`); only binaries may use `anyhow`.

## Client: MVVM

| Project | Responsibility | May depend on |
|---|---|---|
| `LogViewer.Client.Core` | View models, states of the application, interfaces of the services and the data they exchange | nothing (ReactiveUI and the dependency injection abstractions only) |
| `LogViewer.Client.Infrastructure` | Implementations of the interfaces: the gRPC client of the Core (`GrpcLogService`), generated from the contract | `Client.Core` |
| `LogViewer.Client.UI` | Avalonia views, styles and `App`, shared by desktop and web, and the services that need a window (`StorageFilePicker`) | `Client.Core` |
| `LogViewer.Desktop` | Desktop entry point, composition root, management of the Core process (`CoreProcess`) | all but the mocks |
| `LogViewer.Client.Mocks` (`client/mocks/`) | Same views and view models, with mocks in place of the services that need the outside. For the XAML previewer and the UI tests, never shipped | `Client.UI`, `Client.Core` |

`LogViewer.Browser`, the web entry point, comes with the web version (v0.5).

### Rules

1. `LogViewer.Client.Core` never depends on Avalonia, so that view models are tested without a UI. A test checks it.
2. Views only hold display code: state and logic live in the view models.
3. Views derive from `ReactiveWindow<TViewModel>` or `ReactiveUserControl<TViewModel>`. Bindings are written in the code-behind, inside `WhenActivated`, never in the XAML: the compiler checks them, and they stop with the view.
4. NuGet versions are set in `client/Directory.Packages.props`, never in a project.
5. Services are registered with Microsoft.Extensions.DependencyInjection, plugged into Splat, the service locator of ReactiveUI. Classes receive them through their constructor; only `App` and `DesignData` ask Splat for a view model.
6. Services are mocked, view models are not. A new service that needs the outside comes with its mock in `LogViewer.Client.Mocks`; a new view comes with its view model in `DesignData`, so that it can be previewed.
7. Classes log through `ILogger<T>`, received by their constructor. Only `LogViewer.Desktop` knows NLog, configured in C# (`NLogSetup`): console and one file per level, from `Info` for our code and `Warn` for the libraries, or everything with `--debug`.
8. Each file lives in the folder of its role, listed in [AGENTS.md](../AGENTS.md).

## Core process (desktop)

The client starts `logviewer-server` as a child process, and both talk through its standard streams before any gRPC call:

1. The client starts it with `--port 0` and writes a new random token on the first line of its **standard input**. The token is not an argument, because other users of the machine can often read the arguments of a process.
2. The server listens on a free port of `127.0.0.1` and writes `logviewer-server listening on 127.0.0.1:<port>` on its **standard output**: it is ready.
3. Each request holds the header `authorization: Bearer <token>`. Without it, the server answers `UNAUTHENTICATED`.
4. The client keeps the standard input open. The server ends as soon as it closes, which the system does when the client ends, even after a crash: no Core is left behind.

If the Core cannot start or ends by itself, the main window tells the user. It is not started again, and the client sends it no more request: `ICoreEndpoint.Address` is only set while the Core runs.

## Display of the lines

The desktop application opens the file given as argument, once the Core is ready, and those that the user chooses with the file picker (`IFilePicker`) or drops on the window. `MainWindowViewModel` holds one `LogFileViewModel` per file, shown in its own tab. A file that already has a tab is not opened twice: its tab is selected, and the file is only read again if it could not be read before. The application never holds a whole file:

1. `OpenFile` indexes the file, then a first `GetLines` gives its number of lines.
2. `LogLineCollection` is a list of that length. The view only asks for the visible lines: it gets them empty at once, so it never waits, and each one is filled when its page of 100 lines arrives.
3. The last 10 pages used of each file stay in memory. An older one is asked again when it is shown again, and so is a page that could not be read.
4. The list never gets narrower than the widest line shown so far (`LogLinesPanel`), so that the horizontal scroll stays where it is while lines are empty or shorter.
5. Closing the tab calls `CloseFile`, so that the Core releases the file and its index. If the file is still opening, the call waits for its id.

`MainWindow` keeps the view of each file as long as its tab, so that the user finds the lines, their scroll and the selection as they were when coming back to it. All these views stay in the window, on top of each other, and only the one of the selected tab is visible: Avalonia would make all the visible lines again for a view that comes back to the window, which takes time. This is why the tabs are a `TabStrip` and not a `TabControl`. After a keyboard shortcut of the tabs, it also gives the focus to these lines: the lines of the previous tab had it, and went away with it.

The generated gRPC classes stay inside `LogViewer.Client.Infrastructure`: view models only know the models of `LogViewer.Client.Core`. A gRPC error becomes a `LogServiceException` without the detail given by the Core, which could name a file.

## Contract

`proto/logviewer/v1/logviewer.proto` defines `LogViewerService`; `worker.proto` defines the `Envelope` used by the web transport. Names follow the `buf` STANDARD lint rules (`*Request` / `*Response`, `*_UNSPECIFIED = 0`), so `LinesPage` and `Match` from the specs are `GetLinesResponse` and `SearchResponse`.

## Privacy

Log files never leave the user's machine. In web mode they are read in place by the browser worker; nothing is uploaded or persisted (see ADR 0003 and ADR 0005).

The logs of the application itself are files on the user's disk: a message never holds the name, the path or the content of a file the user opened, nor a filter, at any level.
