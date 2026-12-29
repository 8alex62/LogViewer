namespace LogViewer.Client.UI.Views
{
    using Avalonia;
    using Avalonia.Controls;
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

        /// <summary>Gives the focus to the selected line or, when it is not visible, to the first one that is: the list does not scroll.</summary>
        public void FocusLines()
        {
            this.UpdateLayout(); // The lines have no view before.
            Control[] visible = [.. this.Lines.GetRealizedContainers().Where(this.IsVisibleLine).OrderBy(this.Lines.IndexFromContainer)];
            Control? line = visible.FirstOrDefault(line => this.Lines.IndexFromContainer(line) == this.Lines.SelectedIndex) ?? visible.FirstOrDefault();
            line?.Focus();
        }

        // The list also has views for lines just out of sight.
        private bool IsVisibleLine(Control line) =>
            line.TranslatePoint(default, this.Lines) is Point top && top.Y >= 0 && top.Y + line.Bounds.Height <= this.Lines.Bounds.Height;
    }
}
