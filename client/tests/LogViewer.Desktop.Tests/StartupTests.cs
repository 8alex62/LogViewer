[assembly: Avalonia.Headless.AvaloniaTestApplication(typeof(LogViewer.Desktop.Tests.HeadlessApp))]

namespace LogViewer.Desktop.Tests
{
    using Avalonia;
    using Avalonia.Headless;
    using Avalonia.Headless.XUnit;
    using Avalonia.Threading;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.UI.Views;
    using LogViewer.Desktop.Processes;
    using Microsoft.Extensions.Logging.Abstractions;
    using Splat;

    /// <summary>The real configuration of the application, without a screen. The Core is not started.</summary>
    public static class HeadlessApp
    {
        public static AppBuilder BuildAvaloniaApp() =>
            Program.BuildAvaloniaApp(new CoreProcess(CoreProcess.DefaultPath, NullLogger<CoreProcess>.Instance), new LaunchOptions(null))
                .UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }

    public class StartupTests
    {
        // Some versions of the UI packages build together but crash at startup: only a test that starts them can tell.
        [AvaloniaFact]
        public void MainWindowOpens()
        {
            MainWindow window = new() { ViewModel = AppLocator.GetService<MainWindowViewModel>() };

            window.Show();
            Dispatcher.UIThread.RunJobs(); // The bindings start once the window is loaded.

            window.IsVisible.ShouldBeTrue();
            window.Title.ShouldBe("LogViewer");
        }

        [Theory]
        [InlineData(null)]
        [InlineData(null, "--debug")]
        [InlineData("app.log", "app.log")]
        [InlineData("app.log", "--debug", "app.log", "other.log")]
        public void OpensTheFirstFileOfTheArguments(string? file, params string[] args) =>
            Program.ReadOptions(args).FilePath.ShouldBe(file is null ? null : Path.Combine(Environment.CurrentDirectory, file));
    }
}
