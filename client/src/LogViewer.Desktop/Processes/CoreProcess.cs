namespace LogViewer.Desktop.Processes
{
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Security.Cryptography;
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Infrastructure.Services;
    using Microsoft.Extensions.Logging;
    using ReactiveUI.Primitives.Signals;

    /// <summary>Starts the Core as a child process, watches it and stops it.</summary>
    /// <remarks>
    /// The Core reads its token on its standard input, then stops when this input closes. The system closes it when
    /// this process ends, even after a crash: the Core never stays alone.
    /// </remarks>
    internal sealed partial class CoreProcess(string path, ILogger<CoreProcess> logger) : ICoreStatus, ICoreEndpoint, IDisposable
    {
        private const string AddressPrefix = "logviewer-server listening on ";

        private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(2);

        private readonly string path = path;
        private readonly ILogger<CoreProcess> logger = logger;
        private readonly BehaviorSignal<CoreState> state = new(CoreState.Starting);
        private Process? process;
        private Task watching = Task.CompletedTask;
        private volatile bool stopping;
        private volatile Uri? address;

        /// <summary>The Core shipped with the application.</summary>
        public static string DefaultPath { get; } = Path.Combine(
            AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "logviewer-server.exe" : "logviewer-server");

        public IObservable<CoreState> State => this.state;

        /// <inheritdoc/>
        /// <remarks>New at each launch.</remarks>
        public string Token { get; } = RandomNumberGenerator.GetHexString(64);

        /// <inheritdoc/>
        public Uri? Address => this.address;

        /// <summary>Id of the process of the Core, once it is started.</summary>
        public int? ProcessId { get; private set; }

        /// <summary>Starts the Core and returns at once: <see cref="State"/> tells the rest.</summary>
        public void Start()
        {
            // The Core chooses a free port and writes it.
            ProcessStartInfo startInfo = new(this.path, ["--port", "0"])
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            try
            {
                this.process = Process.Start(startInfo)!;
                this.ProcessId = this.process.Id;
                this.process.StandardInput.WriteLine(this.Token);
            }
            catch (Exception exception) when (exception is Win32Exception or IOException)
            {
                this.LogNotStarted(exception);
                this.state.OnNext(CoreState.Stopped);
                return;
            }

            this.watching = this.WatchAsync(this.process);
        }

        /// <summary>Stops the Core and waits for its end, but never so long that the application seems stuck.</summary>
        public void Dispose()
        {
            this.stopping = true;
            this.process?.StandardInput.Close();
            if (!this.watching.Wait(StopTimeout))
            {
                this.process?.Kill();
                this.watching.Wait(StopTimeout);
            }

            this.process?.Dispose();
            this.state.Dispose();
        }

        private async Task WatchAsync(Process core)
        {
            string line = await core.StandardOutput.ReadLineAsync().ConfigureAwait(false) ?? string.Empty;
            if (line.StartsWith(AddressPrefix, StringComparison.Ordinal))
            {
                this.address = new Uri($"http://{line[AddressPrefix.Length..]}");
                this.LogReady(core.Id);
                this.state.OnNext(CoreState.Ready);
            }
            else
            {
                core.Kill(); // Not a Core that can be used, if it still runs.
            }

            await core.WaitForExitAsync().ConfigureAwait(false);
            this.address = null; // From now on, no more request.
            if (!this.stopping)
            {
                this.LogStopped(core.ExitCode);
                this.state.OnNext(CoreState.Stopped);
            }
        }

        [LoggerMessage(LogLevel.Information, "The Core is ready, process {ProcessId}")]
        private partial void LogReady(int processId);

        [LoggerMessage(LogLevel.Error, "The Core could not start")]
        private partial void LogNotStarted(Exception exception);

        [LoggerMessage(LogLevel.Error, "The Core stopped by itself, exit code {ExitCode}")]
        private partial void LogStopped(int exitCode);
    }
}
