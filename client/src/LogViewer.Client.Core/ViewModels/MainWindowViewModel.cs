namespace LogViewer.Client.Core.ViewModels
{
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Core.States;
    using ReactiveUI;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    /// <summary>State of the main window.</summary>
    public sealed class MainWindowViewModel : ReactiveObject
    {
        private readonly ObservableAsPropertyHelper<string?> coreMessage;

        public MainWindowViewModel(ICoreStatus core, LogFileViewModel file)
        {
            this.File = file;
            this.coreMessage = core.State
                .Select(state => state == CoreState.Stopped ? "LogViewer cannot read files: its Core is not running. Restart LogViewer." : null)
                .ToProperty(this, nameof(this.CoreMessage), scheduler: RxSchedulers.MainThreadScheduler);
        }

        /// <summary>Text of the title bar.</summary>
        public string Title { get; } = "LogViewer";

        /// <summary>The file shown in the window.</summary>
        public LogFileViewModel File { get; }

        /// <summary>What to tell the user about the Core, if anything.</summary>
        public string? CoreMessage => this.coreMessage.Value;
    }
}
