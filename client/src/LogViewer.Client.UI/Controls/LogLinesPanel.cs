namespace LogViewer.Client.UI.Controls
{
    using Avalonia;
    using Avalonia.Controls;

    /// <summary>
    /// The lines of a file, one below the other, never narrower than the widest one shown so far. The panel of Avalonia
    /// only knows the visible lines: when they are shorter, or not loaded yet, the horizontal scroll goes back to the start.
    /// </summary>
    public sealed class LogLinesPanel : VirtualizingStackPanel
    {
        private double widest;

        public LogLinesPanel()
        {
            // A line is as wide as the panel, even while it is empty: showing it only scrolls vertically.
            this.AddHandler(RequestBringIntoViewEvent, (_, args) => args.TargetRect = args.TargetRect.WithWidth(this.widest));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);
            this.widest = Math.Max(this.widest, size.Width);
            return size.WithWidth(this.widest);
        }
    }
}
