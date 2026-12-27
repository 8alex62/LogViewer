[assembly: Avalonia.Headless.AvaloniaTestApplication(typeof(LogViewer.Desktop.Tests.HeadlessApp))]

namespace LogViewer.Desktop.Tests
{
    using Avalonia;
    using Avalonia.Headless;
    using Avalonia.Headless.XUnit;
    using Avalonia.Threading;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.UI.Views;
    using Splat;

    /// <summary>The real configuration of the application, without a screen.</summary>
    public static class HeadlessApp
    {
        public static AppBuilder BuildAvaloniaApp() =>
            Program.BuildAvaloniaApp().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }

    public class StartupTests
    {
        // Some versions of the UI packages build together but crash at startup: only a test that starts them can tell.
        [AvaloniaFact]
        public void MainWindowOpens()
        {
            var window = new MainWindow { ViewModel = AppLocator.GetService<MainWindowViewModel>() };

            window.Show();
            Dispatcher.UIThread.RunJobs(); // The bindings start once the window is loaded.

            window.IsVisible.ShouldBeTrue();
            window.Title.ShouldBe("LogViewer");
        }
    }
}
