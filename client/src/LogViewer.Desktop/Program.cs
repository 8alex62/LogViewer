namespace LogViewer.Desktop
{
    using Avalonia;
    using LogViewer.Client.Core.DependencyInjection;
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.UI;
    using LogViewer.Desktop.Logging;
    using LogViewer.Desktop.Processes;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using NLog;
    using NLog.Extensions.Logging;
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

            using NLogLoggerFactory loggers = new();
            using CoreProcess core = new(CoreProcess.DefaultPath, loggers.CreateLogger<CoreProcess>());
            core.Start();

            return BuildAvaloniaApp(core).StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp(ICoreStatus core) =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToNLog()
                .UseReactiveUIWithMicrosoftDependencyResolver(services => services
                    .AddViewModels()
                    .AddSingleton(core)
                    .AddNLogLoggers());
    }
}
