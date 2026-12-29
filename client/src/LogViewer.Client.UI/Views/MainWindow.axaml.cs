namespace LogViewer.Client.UI.Views
{
    using System.Runtime.CompilerServices;
    using System.Windows.Input;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.Templates;
    using Avalonia.Input;
    using Avalonia.Platform.Storage;
    using Avalonia.Threading;
    using Avalonia.VisualTree;
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Avalonia;
    using ReactiveUI.Binding;
    using ReactiveUI.Primitives;
    using ReactiveUI.Primitives.Disposables;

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
            DragDrop.AddDragEnterHandler(this, this.OnDragEnter);
            DragDrop.AddDragOverHandler(this, this.OnDragOver);
            DragDrop.AddDragLeaveHandler(this, this.OnDragLeave);
            DragDrop.AddDropHandler(this, this.OnDrop);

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
                if (this.ViewModel is MainWindowViewModel viewModel)
                {
                    KeyBinding[] shortcuts = [.. GetTabShortcuts(viewModel)];
                    this.KeyBindings.AddRange(shortcuts);
                    Scope.Create(() => this.KeyBindings.RemoveAll(shortcuts.Contains)).DisposeWith(disposables);

                    // Once the view of the tab is loaded: it can be shown for the first time.
                    viewModel.ShowNextFile.Merge(viewModel.ShowPreviousFile).Merge(viewModel.ShowFile).Merge(viewModel.CloseSelectedFile)
                        .Subscribe(_ => Dispatcher.UIThread.Post(this.FocusLines, DispatcherPriority.Background))
                        .DisposeWith(disposables);
                }
            });
        }

        // Of the window, so that they work wherever the focus is.
        private static IEnumerable<KeyBinding> GetTabShortcuts(MainWindowViewModel viewModel)
        {
            yield return new() { Gesture = new(Key.Tab, KeyModifiers.Control), Command = viewModel.ShowNextFile };
            yield return new() { Gesture = new(Key.Tab, KeyModifiers.Control | KeyModifiers.Shift), Command = viewModel.ShowPreviousFile };
            yield return new() { Gesture = new(Key.W, KeyModifiers.Control), Command = viewModel.CloseSelectedFile };
            for (int index = 0; index < 9; index++)
            {
                yield return new() { Gesture = new(Key.D1 + index, KeyModifiers.Control), Command = viewModel.ShowFile, CommandParameter = index };
                yield return new() { Gesture = new(Key.NumPad1 + index, KeyModifiers.Control), Command = viewModel.ShowFile, CommandParameter = index };
            }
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

        // Without the folders: the Core only opens files.
        private static string[] GetPaths(DragEventArgs args) =>
            [.. (args.DataTransfer.TryGetFiles() ?? []).OfType<IStorageFile>().Select(file => file.TryGetLocalPath()).OfType<string>()];

        // The focus goes away with the lines of the previous tab: without it, the arrows would do nothing until a click.
        private void FocusLines()
        {
            if (this.ViewModel?.SelectedFile is LogFileViewModel file && this.fileViews.TryGetValue(file, out LogFileView? view))
            {
                view.FocusLines();
            }
        }

        // Also called when the drag goes from a control of the window to another.
        private void OnDragEnter(object? sender, DragEventArgs args)
        {
            string[] paths = GetPaths(args);
            this.DropIndicator.IsVisible = paths.Length > 0 && this.ViewModel?.DropFiles is ICommand command && command.CanExecute(paths);
            this.OnDragOver(sender, args);
        }

        // Always a copy, whatever the other application offers: after a move, it would delete the files.
        private void OnDragOver(object? sender, DragEventArgs args) =>
            args.DragEffects = this.DropIndicator.IsVisible ? DragDropEffects.Copy : DragDropEffects.None;

        private void OnDragLeave(object? sender, DragEventArgs args) => this.DropIndicator.IsVisible = false;

        private void OnDrop(object? sender, DragEventArgs args)
        {
            this.OnDragOver(sender, args);
            this.DropIndicator.IsVisible = false;
            string[] paths = GetPaths(args);
            if (this.ViewModel?.DropFiles is ICommand command && command.CanExecute(paths))
            {
                command.Execute(paths);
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
