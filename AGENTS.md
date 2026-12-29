# AGENTS.md

Rules for whoever writes code here, human or AI agent. They complete [docs/architecture.md](docs/architecture.md) (layers), [CONTRIBUTING.md](CONTRIBUTING.md) (branches, commits, pull requests) and the [README](README.md#tests-and-quality-checks) (commands to run before a pull request).

## Where files go

**In C#, a file lives in the folder of its role, never loose at the root of a project.** Only the entry points stay at the root: `Program`, `App` and, in the tests, `HeadlessApp` and `StartupTests`.

| Role | Folder |
|---|---|
| State of the application (`CoreState`) | `LogViewer.Client.Core/States/` |
| Data that the services give or receive, without rules (`LogLine`) | `LogViewer.Client.Core/Models/` |
| Error that a service can raise (`LogServiceException`) | `LogViewer.Client.Core/Errors/` |
| Interface of a service (`ICoreStatus`) | `LogViewer.Client.Core/Services/` |
| Implementation of a service, and what it needs from the platform (`GrpcLogService`, `ICoreEndpoint`) | `LogViewer.Client.Infrastructure/Services/` |
| Implementation of a service that needs a window (`StorageFilePicker`) | `LogViewer.Client.UI/Services/` |
| View model | `LogViewer.Client.Core/ViewModels/` |
| Registration of services | `DependencyInjection/` of the project that owns them |
| View | `LogViewer.Client.UI/Views/` |
| Control that Avalonia does not have (`LogLinesPanel`) | `LogViewer.Client.UI/Controls/` |
| Data of the XAML previewer | `LogViewer.Client.UI/Design/` |
| Child process | `LogViewer.Desktop/Processes/` |
| Logs of the application | `LogViewer.Desktop/Logging/` |
| Mock of a service | `LogViewer.Client.Mocks/Services/` |
| Test | Same folder as the class it tests, in the test project |

- A new role gets a new folder: do not use one that is only close enough. Add it to this table.
- The namespace follows the folder; the build checks it.
- One type per file, except small private or test-only types.
- In Rust, a file already is a module: make a folder only when a module needs several files, like `grpc/`.

## Clean Architecture

- Dependencies point inward, in the Core as in the client. The interface lives in the inner layer, its implementation in the outer one: `ICoreStatus` in `LogViewer.Client.Core`, `CoreProcess` in `LogViewer.Desktop`.
- Business rules (log entries, levels, formats, filters) live in `logviewer-domain`, in Rust. The client has no domain project: a second one would split these rules between two languages. `LogViewer.Client.Core` is its inner layer and only holds the state of the application.

## C# style

The build checks what `.editorconfig` can express: block-scoped namespaces with the `using` directives inside, `this.` before fields and properties, never `var`. It cannot check these:

- Bindings are written in the code-behind, inside `WhenActivated`, never in the XAML.
- Views derive from `ReactiveWindow<T>` or `ReactiveUserControl<T>`.
- Assertions use Shouldly, never `Assert`.
- A new service that needs the outside comes with its mock, a new view with its `DesignData` and its UI test.

## Avalonia

**Read the page of the [Avalonia documentation](https://docs.avaloniaui.net) before writing or changing anything that touches the interface**: views, controls, styles, bindings, input, drag and drop, clipboard, files and windows, UI tests. Do not rely on memory or on examples for Avalonia 11: this project uses Avalonia 12, and the API changed.

- AI agents: the same pages are in Markdown in [AvaloniaUI/avalonia-docs](https://github.com/AvaloniaUI/avalonia-docs/tree/main/docs). Read the page itself, not a summary.
- Follow the documentation. When the code has to differ, tell why in a comment or in the pull request.
- The rules of this file win over its examples, which bind in the XAML, for instance.
- The platforms do not all behave the same: read the notes about Windows, Linux and macOS, and test what differs.

## Privacy

Log files never leave the machine ([ADR 0005](docs/adr/0005-privacy-logs-never-leave-the-machine.md)). A log message of the application never holds the name, the path or the content of a file the user opened, nor a filter, nor the token of the Core.
