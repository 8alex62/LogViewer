namespace LogViewer.Desktop.Tests.Services
{
    using System.Diagnostics;
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Infrastructure.Services;
    using LogViewer.Desktop.Processes;
    using Microsoft.Extensions.Logging.Abstractions;
    using ReactiveUI.Primitives;

    /// <summary>The gRPC client with the real Core, which Cargo builds before these tests.</summary>
    public sealed class GrpcLogServiceTests : IDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("LogViewer-tests-");
        private readonly CoreProcess core = new(CoreProcess.DefaultPath, NullLogger<CoreProcess>.Instance);
        private readonly GrpcLogService logs;

        public GrpcLogServiceTests() => this.logs = new GrpcLogService(this.core, NullLogger<GrpcLogService>.Instance);

        public void Dispose()
        {
            this.logs.Dispose();
            this.core.Dispose(); // Before the directory: the Core keeps the files open.
            this.directory.Delete(recursive: true);
        }

        [Fact]
        public async Task ReadsALineAndTheNumberOfLines()
        {
            await this.StartCoreAsync();
            LogFile file = await this.logs.OpenFileAsync(this.CreateFile("first\nsecond é\nthird\n"));

            LogPage page = await this.logs.GetLinesAsync(file, start: 1, count: 1);

            page.TotalLines.ShouldBe(3);
            page.Lines.ShouldBe([new LogLine(1, "second é", IsTruncated: false)]);
        }

        [Fact]
        public async Task TellsWhenALineIsCut()
        {
            await this.StartCoreAsync();
            LogFile file = await this.logs.OpenFileAsync(this.CreateFile(new string('x', 100_000)));

            LogPage page = await this.logs.GetLinesAsync(file, start: 0, count: 1);

            page.Lines.ShouldHaveSingleItem().IsTruncated.ShouldBeTrue();
        }

        [Fact]
        public async Task CannotReadAFileOnceItIsClosed()
        {
            await this.StartCoreAsync();
            LogFile file = await this.logs.OpenFileAsync(this.CreateFile("line"));

            await this.logs.CloseFileAsync(file);

            (await Should.ThrowAsync<LogServiceException>(() => this.logs.GetLinesAsync(file, start: 0, count: 1)))
                .Error.ShouldBe(LogServiceError.Unknown);
        }

        [Fact]
        public async Task TellsWhenTheFileIsMissing()
        {
            await this.StartCoreAsync();

            (await this.OpenErrorAsync(Path.Combine(this.directory.FullName, "missing.log"))).ShouldBe(LogServiceError.FileNotFound);
        }

        [Fact]
        public async Task TellsWhenTheFileIsForbidden()
        {
            await this.StartCoreAsync();
            string path = this.directory.FullName; // Windows refuses to open a directory as a file.
            if (!OperatingSystem.IsWindows())
            {
                path = this.CreateFile("secret");
                File.SetUnixFileMode(path, UnixFileMode.None);
            }

            (await this.OpenErrorAsync(path)).ShouldBe(LogServiceError.AccessDenied);
        }

        [Fact]
        public async Task SendsNothingBeforeTheCoreIsReadyNorOnceItHasStopped()
        {
            string path = this.CreateFile("line");
            this.core.Address.ShouldBeNull();
            (await this.OpenErrorAsync(path)).ShouldBe(LogServiceError.CoreUnavailable);

            await this.StartCoreAsync();
            await this.logs.OpenFileAsync(path);
            using Process process = Process.GetProcessById(this.core.ProcessId!.Value);
            process.Kill();
            await this.WaitForAsync(CoreState.Stopped);

            this.core.Address.ShouldBeNull("Another program could now listen there.");
            (await this.OpenErrorAsync(path)).ShouldBe(LogServiceError.CoreUnavailable);
        }

        private async Task<LogServiceError> OpenErrorAsync(string path) =>
            (await Should.ThrowAsync<LogServiceException>(() => this.logs.OpenFileAsync(path))).Error;

        private string CreateFile(string content)
        {
            string path = Path.Combine(this.directory.FullName, "app.log");
            File.WriteAllText(path, content);
            return path;
        }

        private Task<CoreState> StartCoreAsync()
        {
            this.core.Start();
            return this.WaitForAsync(CoreState.Ready);
        }

        private Task<CoreState> WaitForAsync(CoreState expected) =>
            this.core.State.Where(state => state == expected).FirstAsync().WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }
}
