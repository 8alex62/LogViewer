namespace LogViewer.Client.UI.Views
{
    using System.Runtime.CompilerServices;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.Templates;
    using Avalonia.Input;
    using Avalonia.VisualTree;
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Avalonia;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;

    public sealed partial class MainWindow : ReactiveWindow<MainWindowViewModel>
    {
        // One view per file, as long as its tab: the user finds the lines where they were when coming back to a tab.
        private readonly ConditionalWeakTable<LogFileViewModel, LogFileView> fileViews = [];

        public MainWindow()
        {
            InitializeComponent();

            this.Files.ContentTemplate = new FuncDataTemplate<LogFileViewModel>((file, _) =>
                file is null ? null : this.fileViews.GetValue(file, file => new LogFileView { ViewModel = file }));
            this.Files.ContainerPrepared += this.OnTabPrepared;
            this.Files.PointerReleased += OnPointerReleased;

            this.WhenActivated(disposables =>
            {
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Title, view => view.Title)
                    .DisposeWith(disposables);
                this.BindCommand(this.ViewModel, viewModel => viewModel.OpenFiles, view => view.OpenFiles)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.CoreMessage, view => view.CoreMessage.Text)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.CoreMessage, view => view.CoreMessage.IsVisible, message => message is not null)
                    .DisposeWith(disposables);
                this.OneWayBind(this.ViewModel, viewModel => viewModel.Files, view => view.Files.ItemsSource)
                    .DisposeWith(disposables);
                this.Bind(this.ViewModel, viewModel => viewModel.SelectedFile, view => view.Files.SelectedItem, file => file, item => item as LogFileViewModel)
                    .DisposeWith(disposables);
            });
        }

        // The lines are not in a TabItem, so a middle click on them closes nothing.
        private static void OnPointerReleased(object? sender, PointerReleasedEventArgs args)
        {
            if (args.InitialPressMouseButton == MouseButton.Middle
                && (args.Source as Visual)?.FindAncestorOfType<TabItem>(includeSelf: true)?.DataContext is LogFileViewModel file)
            {
                file.Close.Execute().Subscribe();
            }
        }

        // On the whole tab, and not only on its text.
        private void OnTabPrepared(object? sender, ContainerPreparedEventArgs args)
        {
            if (this.Files.Items[args.Index] is LogFileViewModel file)
            {
                ToolTip.SetTip(args.Container, file.FilePath);
                AutomationProperties.SetName(args.Container, file.FileName);
            }
        }
    }
}
