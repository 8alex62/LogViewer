namespace LogViewer.Client.UI.Design
{
    using LogViewer.Client.Core.ViewModels;
    using Splat;

    /// <summary>
    /// The view model of each view in the XAML previewer, for <c>d:DataContext</c>, which the build removes from the
    /// application. Its services are those of the previewed project: preview with LogViewer.Client.Mocks.
    /// </summary>
    public static class DesignData
    {
        public static MainWindowViewModel? MainWindow => AppLocator.GetService<MainWindowViewModel>();
    }
}
