namespace LogViewer.Client.UI.Views
{
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Avalonia;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    public sealed partial class MainWindow : ReactiveWindow<MainWindowViewModel>
    {
        public MainWindow()
        {
            InitializeComponent();

            this.WhenActivated(disposables =>
            {
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Title, view => view.Title)
                    .DisposeWith(disposables);
                this.BindCommand(this.ViewModel, viewModel => viewModel.OpenFile, view => view.OpenFile)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.CoreMessage, view => view.CoreMessage.Text)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.CoreMessage, view => view.CoreMessage.IsVisible, message => message is not null)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.File, view => view.File.ViewModel)
                    .DisposeWith(disposables);
            });
        }
    }
}
