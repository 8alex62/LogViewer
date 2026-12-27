namespace LogViewer.Desktop.Tests.Logging
{
    using Avalonia.Headless.XUnit;
    using Avalonia.Logging;
    using LogViewer.Desktop.Logging;
    using Microsoft.Extensions.Logging;
    using NLog;
    using NLog.Config;
    using NLog.Targets;
    using Splat;

    public sealed partial class NLogSetupTests : IEnableLogger, IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("LogViewer-tests-");

        public void Dispose() => this.directory.Delete(recursive: true);

        // Twice, because each test starts the application again in the same process.
        [AvaloniaTheory]
        [InlineData("first")]
        [InlineData("second")]
        public void EverySourceReachesNLog(string startup)
        {
            MemoryTarget memory = new("memory") { Layout = "${level} ${logger} ${message}" };
            LoggingConfiguration configuration = new();
            configuration.AddRuleForAllLevels(memory);
            LogManager.Configuration = configuration;

            ILogger<NLogSetupTests> logger = AppLocator.GetService<ILogger<NLogSetupTests>>().ShouldNotBeNull();
            LogTrace(logger, startup);
            this.Log().Info($"{startup} from Splat");
            Avalonia.Logging.Logger.TryGet(LogEventLevel.Error, "Test").ShouldNotBeNull().Log(this, $"{startup} from Avalonia");

            memory.Logs.Count.ShouldBe(3);
            memory.Logs[0].ShouldBe($"Trace {typeof(NLogSetupTests).FullName} {startup} from ILogger");
            memory.Logs[1].ShouldBe($"Info {typeof(NLogSetupTests).FullName} {startup} from Splat");
            memory.Logs[2].ShouldStartWith($"Warn Avalonia [Test] {startup} from Avalonia");
        }

        [Fact]
        public void EachLevelHasItsFileFromInfo()
        {
            this.LogOncePerLevel("LogViewer.Desktop.Program", debug: false);

            this.FileNames().ShouldBe(["error.log", "fatal.log", "info.log", "warn.log"]);
            this.ReadLines("info.log").ShouldHaveSingleItem().ShouldContain("LogViewer.Desktop.Program message of Info");
            this.ReadLines("error.log").ShouldHaveSingleItem().ShouldContain("message of Error");
        }

        [Theory]
        [InlineData("LogViewer.Desktop.Program")]
        [InlineData("ReactiveUI.Something")]
        public void DebugAddsTheDebugAndTraceFiles(string logger)
        {
            this.LogOncePerLevel(logger, debug: true);

            this.FileNames().ShouldBe(["debug.log", "error.log", "fatal.log", "info.log", "trace.log", "warn.log"]);
            this.ReadLines("trace.log").ShouldHaveSingleItem().ShouldContain("message of Trace");
        }

        [Fact]
        public void LibrariesLogFromWarnings()
        {
            this.LogOncePerLevel("ReactiveUI.Something", debug: false);

            this.FileNames().ShouldBe(["error.log", "fatal.log", "warn.log"]);
        }

        [Fact]
        public void AFullFileIsKeptOnce()
        {
            foreach (string content in new[] { "oldest", "previous" })
            {
                File.WriteAllText(Path.Combine(this.directory.FullName, "info.log"), content.PadRight(6 * 1024 * 1024));
                this.LogOncePerLevel("LogViewer.Desktop.Program", debug: false);
            }

            this.FileNames().ShouldBe(["error.log", "fatal.log", "info.log", "info_01.log", "warn.log"]);
            this.ReadLines("info.log").ShouldHaveSingleItem().ShouldContain("message of Info");
            this.ReadLines("info_01.log")[0].ShouldStartWith("previous");
        }

        [Fact]
        public void TwoRunningApplicationsShareTheFiles()
        {
            using LogFactory first = this.CreateFactory(debug: false);
            using LogFactory second = this.CreateFactory(debug: false);

            first.GetLogger("LogViewer.First").Info("one");
            second.GetLogger("LogViewer.Second").Info("two");
            first.GetLogger("LogViewer.First").Info("three");
            first.Shutdown();
            second.Shutdown();

            this.ReadLines("info.log").Length.ShouldBe(3);
        }

        [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Trace, Message = "{Startup} from ILogger")]
        private static partial void LogTrace(Microsoft.Extensions.Logging.ILogger logger, string startup);

        private LogFactory CreateFactory(bool debug)
        {
            LogFactory factory = new() { ThrowConfigExceptions = true };
            factory.Configuration = NLogSetup.CreateConfiguration(this.directory.FullName, debug);
            return factory;
        }

        private void LogOncePerLevel(string logger, bool debug)
        {
            using LogFactory factory = this.CreateFactory(debug);
            foreach (NLog.LogLevel level in NLog.LogLevel.AllLoggingLevels)
            {
                factory.GetLogger(logger).Log(level, $"message of {level}");
            }

            factory.Shutdown();
        }

        private string[] FileNames() =>
            [.. this.directory.GetFiles().Select(file => file.Name).Order(StringComparer.Ordinal)];

        private string[] ReadLines(string file) => File.ReadAllLines(Path.Combine(this.directory.FullName, file));
    }
}
