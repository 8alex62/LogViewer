namespace LogViewer.Client.UI.Views
{
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Avalonia;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    /// <summary>The lines of the open file.</summary>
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

                // A new file is shown from its start: the list would stay where the previous one was scrolled.
                this.WhenAnyValue(view => view.ViewModel!.Lines)
                    .Subscribe(_ => this.Lines.Scroll?.Offset = default)
                    .DisposeWith(disposables);
            });
        }
    }
}
