namespace LogViewer.Desktop
{
    using Avalonia;
    using Microsoft.Extensions.DependencyInjection;
    using NLog;
    using NLog.Config;
    using NLog.Extensions.Logging;
    using NLog.Targets;
    using NLog.Targets.Wrappers;
    using Splat;
    using Splat.NLog;
    using LogLevel = NLog.LogLevel;

    /// <summary>Sends to NLog the logs of the application itself, of ReactiveUI and of Avalonia.</summary>
    internal static class NLogSetup
    {
        private const long MaxFileBytes = 5 * 1024 * 1024;

        /// <summary>Where the desktop application writes its logs, one file per level.</summary>
        public static string LogsDirectory { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LogViewer", "logs");

        /// <summary>Writes to the console and to one file per level: <c>info.log</c>, <c>warn.log</c>…</summary>
        /// <param name="directory">The directory of the files, created with the first message.</param>
        /// <param name="debug">Keeps everything. Otherwise, our code starts at Info and the libraries at Warn.</param>
        public static LoggingConfiguration CreateConfiguration(string directory, bool debug)
        {
            var console = new ConsoleTarget("console")
            {
                Layout = "${time} ${level:uppercase=true:padding=-5} ${logger:shortName=true} ${message} ${exception:format=tostring}",
            };
            var file = Path.Combine(directory, "${level:lowercase=true}.log");
            var files = new FileTarget("files")
            {
                FileName = file,
                Layout = "${longdate} ${logger} ${message} ${exception:format=tostring}",
                KeepFileOpen = false, // Two running applications share the files.
                ArchiveAboveSize = MaxFileBytes,
                ArchiveFileName = file, // A full info.log becomes info_01.log. Without it, NLog deletes the full file.
                MaxArchiveFiles = 1,
            };
            var both = new SplitGroupTarget("both", console, files);

            var configuration = new LoggingConfiguration();
            configuration.AddRule(debug ? LogLevel.Trace : LogLevel.Info, LogLevel.Fatal, both, "LogViewer.*", final: true);
            configuration.AddRule(debug ? LogLevel.Trace : LogLevel.Warn, LogLevel.Fatal, both);
            return configuration;
        }

        /// <summary>Gives NLog the messages of Avalonia.</summary>
        // Avalonia gives a text without its level: warnings and errors both arrive as warnings.
        public static AppBuilder LogToNLog(this AppBuilder builder) =>
            builder.LogToDelegate(message => LogManager.GetLogger("Avalonia").Warn(message));

        /// <summary>Gives NLog the messages of <c>ILogger&lt;T&gt;</c> and of Splat, the logger of ReactiveUI.</summary>
        public static IServiceCollection AddNLogLoggers(this IServiceCollection services)
        {
            // Not as a module of the ReactiveUI builder, which only reads it at the first startup of a process:
            // the tests start the application several times.
            AppLocator.CurrentMutable.UseNLogWithWrappingFullLogger();

            return services.AddLogging(logging => logging.AddNLog());
        }
    }
}
