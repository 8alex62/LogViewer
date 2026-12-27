namespace LogViewer.Desktop
{
    using Avalonia;
    using LogViewer.Client.Core;
    using LogViewer.Client.UI;
    using ReactiveUI.Avalonia.Splat;

    internal static class Program
    {
        // No Avalonia or ReactiveUI code before this call: they are not initialized yet.
        [STAThread]
        public static int Main(string[] args) =>
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace()
                .UseReactiveUIWithMicrosoftDependencyResolver(services => services.AddViewModels());
    }
}
