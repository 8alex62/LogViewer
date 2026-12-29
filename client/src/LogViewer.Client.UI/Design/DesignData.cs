namespace LogViewer.Client.UI.Design
{
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.ViewModels;
    using Splat;

    /// <summary>
    /// The view model of each view in the XAML previewer, for <c>d:DataContext</c>, which the build removes from the
    /// application. Its services are those of the previewed project: preview with LogViewer.Client.Mocks.
    /// </summary>
    public static class DesignData
    {
        public static MainWindowViewModel? MainWindow => AppLocator.GetService<MainWindowViewModel>();

        public static LogFileViewModel? LogFile => AppLocator.GetService<LogFileViewModel>();

        public static LogLineViewModel LogLine { get; } = CreateLine();

        private static LogLineViewModel CreateLine()
        {
            LogLineViewModel line = new(index: 41, numberWidth: 4);
            line.Load(new LogLine(41, "2026-12-28 10:00:00 INFO Sample line", IsTruncated: false));
            return line;
        }
    }
}
