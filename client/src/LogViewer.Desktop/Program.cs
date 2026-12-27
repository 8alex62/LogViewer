namespace LogViewer.Desktop
{
    using Avalonia;
    using LogViewer.Client.Core;
    using LogViewer.Client.UI;
    using NLog;
    using ReactiveUI.Avalonia.Splat;

    internal static class Program
    {
        // No Avalonia or ReactiveUI code before this call: they are not initialized yet.
        [STAThread]
        public static int Main(string[] args)
        {
            // Here and not in BuildAvaloniaApp, so that the tests and the XAML previewer write no log file.
            LogManager.ThrowConfigExceptions = true;
            LogManager.Configuration = NLogSetup.CreateConfiguration(NLogSetup.LogsDirectory, debug: args.Contains("--debug"));
            LogManager.GetCurrentClassLogger().Info("LogViewer {Version} starts", typeof(Program).Assembly.GetName().Version);

            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToNLog()
                .UseReactiveUIWithMicrosoftDependencyResolver(services => services.AddViewModels().AddNLogLoggers());
    }
}
