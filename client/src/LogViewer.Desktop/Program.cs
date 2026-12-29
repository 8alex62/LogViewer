namespace LogViewer.Desktop
{
    using Avalonia;
    using LogViewer.Client.Core.DependencyInjection;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Infrastructure.DependencyInjection;
    using LogViewer.Client.Infrastructure.Services;
    using LogViewer.Client.UI;
    using LogViewer.Client.UI.DependencyInjection;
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

            return BuildAvaloniaApp(core, ReadOptions(args)).StartWithClassicDesktopLifetime(args);
        }

        /// <summary>The first argument that is not an option is the file to open.</summary>
        // A full path: the Core could have another current directory.
        public static LaunchOptions ReadOptions(string[] args) =>
            new(args.FirstOrDefault(arg => arg.Length > 0 && !arg.StartsWith("--", StringComparison.Ordinal)) is string file
                ? Path.GetFullPath(file)
                : null);

        public static AppBuilder BuildAvaloniaApp(CoreProcess core, LaunchOptions options) =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToNLog()
                .UseReactiveUIWithMicrosoftDependencyResolver(services => services
                    .AddViewModels()
                    .AddGrpcServices()
                    .AddWindowServices()
                    .AddSingleton<ICoreStatus>(core)
                    .AddSingleton<ICoreEndpoint>(core)
                    .AddSingleton(options)
                    .AddNLogLoggers());
    }
}
