namespace LogViewer.Client.Mocks
{
    using Avalonia;
    using LogViewer.Client.Core;
    using LogViewer.Client.UI;
    using ReactiveUI.Avalonia.Splat;

    public static class Program
    {
        // Runs the client on its mocks, without the Core.
        [STAThread]
        public static int Main(string[] args) =>
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

        // Also called by the XAML previewer and the UI tests: keep its name and signature.
        // The view models are the real ones. Register here a mock for each service they receive.
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace()
                .UseReactiveUIWithMicrosoftDependencyResolver(services => services.AddViewModels());
    }
}
