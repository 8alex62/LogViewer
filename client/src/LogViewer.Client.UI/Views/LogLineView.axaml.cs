namespace LogViewer.Client.UI.Views
{
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Avalonia;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    /// <summary>One line of the file, after its number.</summary>
    public sealed partial class LogLineView : ReactiveUserControl<LogLineViewModel>
    {
        public LogLineView()
        {
            InitializeComponent();

            this.WhenActivated(disposables =>
            {
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Number, view => view.Number.Text)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Text, view => view.Text.Text)
                    .DisposeWith(disposables);
            });
        }
    }
}
