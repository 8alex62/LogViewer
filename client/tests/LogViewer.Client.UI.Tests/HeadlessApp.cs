[assembly: Avalonia.Headless.AvaloniaTestApplication(typeof(LogViewer.Client.UI.Tests.HeadlessApp))]

namespace LogViewer.Client.UI.Tests
{
    using Avalonia;
    using Avalonia.Headless;
    using Avalonia.Threading;
    using ReactiveUI;
    using ReactiveUI.Primitives.Concurrency;

    /// <summary>The client on its mocks, without a screen.</summary>
    public static class HeadlessApp
    {
        public static AppBuilder BuildAvaloniaApp() =>
            Mocks.Program.BuildAvaloniaApp()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                // Each test has its own UI thread, but ReactiveUI keeps the first one: view models would never change.
                .AfterSetup(_ => RxSchedulers.MainThreadScheduler = AvaloniaScheduler.For(Dispatcher.UIThread));
    }
}
