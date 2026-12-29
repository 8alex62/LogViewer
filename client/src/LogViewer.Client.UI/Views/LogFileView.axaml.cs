namespace LogViewer.Client.UI.Views
{
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Avalonia;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    /// <summary>The lines of a file, below its tab.</summary>
    public sealed partial class LogFileView : ReactiveUserControl<LogFileViewModel>
    {
        public LogFileView()
        {
            InitializeComponent();

            this.WhenActivated(disposables =>
            {
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Message, view => view.Message.Text)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Message, view => view.Message.IsVisible, message => message is not null)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Lines, view => view.Lines.ItemsSource)
                    .DisposeWith(disposables);
            });
        }
    }
}
