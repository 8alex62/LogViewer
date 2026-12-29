namespace LogViewer.Client.UI.Views
{
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Avalonia;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    /// <summary>What the tab of a file shows: its name and a button to close it.</summary>
    public sealed partial class LogFileTabView : ReactiveUserControl<LogFileViewModel>
    {
        public LogFileTabView()
        {
            InitializeComponent();

            this.WhenActivated(disposables =>
            {
                this.OneWayBind(this.ViewModel, viewModel => viewModel.FileName, view => view.FileName.Text)
                    .DisposeWith(disposables);
                this.BindCommand(this.ViewModel, viewModel => viewModel.Close, view => view.Close)
                    .DisposeWith(disposables);
            });
        }
    }
}
