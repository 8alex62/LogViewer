namespace LogViewer.Client.Core.ViewModels
{
    using System.Collections.ObjectModel;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Core.States;
    using ReactiveUI;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    /// <summary>State of the main window: the open files, one per tab.</summary>
    public sealed class MainWindowViewModel : ReactiveObject
    {
        // On Windows, two paths that only differ by their case are the same file.
        private static readonly StringComparer PathComparer =
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        private readonly ILogService logs;
        private readonly ObservableCollection<LogFileViewModel> files = [];
        private readonly ObservableAsPropertyHelper<string?> coreMessage;
        private LogFileViewModel? selectedFile;

        /// <summary>Opens the file given at launch, if any, as soon as the Core is ready.</summary>
        public MainWindowViewModel(ICoreStatus core, IFilePicker picker, ILogService logs, LaunchOptions options)
        {
            this.logs = logs;
            this.Files = new ReadOnlyObservableCollection<LogFileViewModel>(this.files);
            IObservable<bool> canOpen = core.State.Select(state => state == CoreState.Ready).ObserveOn(RxSchedulers.MainThreadScheduler);
            this.OpenFiles = ReactiveCommand.CreateFromTask(picker.PickFilesAsync, canOpen);
            this.DropFiles = ReactiveCommand.Create<IReadOnlyList<string>, IReadOnlyList<string>>(paths => paths, canOpen);

            // Out of the commands, so that the user can choose other files while a long one opens.
            this.OpenFiles.Merge(this.DropFiles)
                .Subscribe(async paths => await Task.WhenAll(paths.Select(path => this.ShowTab(path).OpenAsync())));

            if (options.FilePath is string path)
            {
                LogFileViewModel file = this.ShowTab(path);
                core.State
                    .Where(state => state != CoreState.Starting) // Also when it cannot start: the answer ends the opening.
                    .Take(1)
                    .ObserveOn(RxSchedulers.MainThreadScheduler)
                    .Subscribe(async _ => await file.OpenAsync());
            }

            this.coreMessage = core.State
                .Select(state => state == CoreState.Stopped ? "LogViewer cannot read files: its Core is not running. Restart LogViewer." : null)
                .ToProperty(this, nameof(this.CoreMessage), scheduler: RxSchedulers.MainThreadScheduler);
        }

        /// <summary>Text of the title bar.</summary>
        public string Title { get; } = "LogViewer";

        /// <summary>The files, in the order of their tabs.</summary>
        public ReadOnlyObservableCollection<LogFileViewModel> Files { get; }

        /// <summary>The file whose tab is shown, or null when there is no tab.</summary>
        public LogFileViewModel? SelectedFile
        {
            get => this.selectedFile;
            set => this.RaiseAndSetIfChanged(ref this.selectedFile, value);
        }

        /// <summary>Lets the user choose the files to open. Gives their paths, or nothing if the user cancelled.</summary>
        public ReactiveCommand<RxVoid, IReadOnlyList<string>> OpenFiles { get; }

        /// <summary>Opens the files that the user drops on the window, from their full paths.</summary>
        public ReactiveCommand<IReadOnlyList<string>, IReadOnlyList<string>> DropFiles { get; }

        /// <summary>What to tell the user about the Core, if anything.</summary>
        public string? CoreMessage => this.coreMessage.Value;

        /// <summary>Selects the tab of a file, after adding it if the file has none.</summary>
        private LogFileViewModel ShowTab(string path)
        {
            LogFileViewModel? file = this.files.FirstOrDefault(file => PathComparer.Equals(file.FilePath, path));
            if (file is null)
            {
                file = new LogFileViewModel(this.logs, path);
                file.Close.Subscribe(async _ => await this.CloseAsync(file));
                this.files.Add(file);
            }

            this.SelectedFile = file;
            return file;
        }

        private async Task CloseAsync(LogFileViewModel file)
        {
            int index = this.files.IndexOf(file);
            if (index < 0)
            {
                return; // Already closed: the user clicked twice.
            }

            if (file == this.SelectedFile)
            {
                // Before the tab goes away: the view would choose another one by itself.
                this.SelectedFile = this.files.ElementAtOrDefault(index + 1) ?? this.files.ElementAtOrDefault(index - 1);
            }

            this.files.RemoveAt(index);
            await file.CloseAsync();
        }
    }
}
