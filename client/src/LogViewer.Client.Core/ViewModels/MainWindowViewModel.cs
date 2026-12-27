namespace LogViewer.Client.Core.ViewModels
{
    using ReactiveUI;

    /// <summary>State of the main window.</summary>
    public sealed class MainWindowViewModel : ReactiveObject
    {
        /// <summary>Text of the title bar.</summary>
        public string Title { get; } = "LogViewer";
    }
}
