[assembly: Avalonia.Headless.AvaloniaTestApplication(typeof(LogViewer.Client.UI.Tests.HeadlessApp))]

namespace LogViewer.Client.UI.Tests
{
    using Avalonia;
    using Avalonia.Headless;

    /// <summary>The client on its mocks, without a screen.</summary>
    public static class HeadlessApp
    {
        public static AppBuilder BuildAvaloniaApp() =>
            Mocks.Program.BuildAvaloniaApp().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}
