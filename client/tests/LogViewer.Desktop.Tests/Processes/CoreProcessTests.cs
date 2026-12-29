namespace LogViewer.Desktop.Tests.Processes
{
    using System.Diagnostics;
    using System.Net;
    using System.Net.Http.Headers;
    using LogViewer.Client.Core.States;
    using LogViewer.Desktop.Processes;
    using Microsoft.Extensions.Logging.Abstractions;
    using ReactiveUI.Primitives;

    /// <summary>Life of the real Core, which Cargo builds before these tests.</summary>
    public class CoreProcessTests
    {
        private const string ProcessIdFile = "LOGVIEWER_TESTS_PROCESS_ID_FILE";

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        public CoreProcessTests() =>
            File.Exists(CoreProcess.DefaultPath).ShouldBeTrue(
                "Build the Core, then the client again. In core/: cargo build -p logviewer-server, with --release for the Release tests.");

        [Fact]
        public async Task AcceptsOnlyRequestsWithItsToken()
        {
            using CoreProcess core = StartCore();
            await WaitForAsync(core, CoreState.Ready);

            // No file is open: with the right token, the Core refuses the file id.
            (await GetLinesStatusAsync(core, core.Token)).ShouldBe("9", "FAILED_PRECONDITION");
            (await GetLinesStatusAsync(core, "wrong")).ShouldBe("16", "UNAUTHENTICATED");
        }

        [Fact]
        public async Task EachLaunchHasItsPortAndToken()
        {
            using CoreProcess first = StartCore();
            using CoreProcess second = StartCore();
            await WaitForAsync(first, CoreState.Ready);
            await WaitForAsync(second, CoreState.Ready);

            second.Address.ShouldNotBe(first.Address);
            second.Token.ShouldNotBe(first.Token);
        }

        [Fact]
        public async Task StopsTheCoreWithTheApplication()
        {
            CoreProcess core = StartCore();
            List<CoreState> states = [];
            using IDisposable subscription = core.State.Subscribe(states.Add);
            await WaitForAsync(core, CoreState.Ready);
            using Process process = Process.GetProcessById(core.ProcessId!.Value);

            core.Dispose();

            process.HasExited.ShouldBeTrue();
            states.ShouldBe([CoreState.Starting, CoreState.Ready], "A normal exit is not a problem to tell.");
        }

        [Fact]
        public async Task TellsWhenTheCoreIsKilled()
        {
            using CoreProcess core = StartCore();
            await WaitForAsync(core, CoreState.Ready);

            using Process process = Process.GetProcessById(core.ProcessId!.Value);
            process.Kill();

            await WaitForAsync(core, CoreState.Stopped);
        }

        [Fact]
        public async Task TellsWhenTheCoreIsMissing()
        {
            using CoreProcess core = StartCore(Path.Combine(AppContext.BaseDirectory, "missing-core"));

            await WaitForAsync(core, CoreState.Stopped);
        }

        [Fact]
        public async Task TellsWhenTheProgramIsNotTheCore()
        {
            using CoreProcess core = StartCore("dotnet");

            await WaitForAsync(core, CoreState.Stopped);
        }

        [Fact]
        public async Task CoreStopsWhenTheApplicationIsKilled()
        {
            string file = Path.GetTempFileName();
            try
            {
                // This program, asked to run only the test below.
                string program = Path.Combine(
                    AppContext.BaseDirectory, typeof(CoreProcessTests).Assembly.GetName().Name + (OperatingSystem.IsWindows() ? ".exe" : string.Empty));
                ProcessStartInfo startInfo = new(program, ["-explicit", "only", "-method", $"{typeof(CoreProcessTests).FullName}.{nameof(HoldsACoreUntilKilled)}"])
                {
                    RedirectStandardOutput = true,
                    CreateNoWindow = true,
                };
                startInfo.Environment[ProcessIdFile] = file;
                using Process application = Process.Start(startInfo).ShouldNotBeNull();
                try
                {
                    using Process core = Process.GetProcessById(await ReadProcessIdAsync(file));

                    application.Kill(); // Only this process, as a crash would do.

                    core.WaitForExit(Timeout).ShouldBeTrue();
                }
                finally
                {
                    application.Kill(); // Does nothing if it has ended. A test that fails must not leave it behind.
                    application.WaitForExit(Timeout);
                }
            }
            finally
            {
                File.Delete(file);
            }
        }

        // Not a test: the application that CoreStopsWhenTheApplicationIsKilled starts, then kills.
        [Fact(Explicit = true)]
        public async Task HoldsACoreUntilKilled()
        {
            string? file = Environment.GetEnvironmentVariable(ProcessIdFile);
            Assert.SkipWhen(file is null, "Started by CoreStopsWhenTheApplicationIsKilled."); // Not an assertion: Shouldly cannot skip.

            using CoreProcess core = StartCore();
            await WaitForAsync(core, CoreState.Ready);
            await File.WriteAllTextAsync(file, $"{core.ProcessId}\n", TestContext.Current.CancellationToken);
            await Task.Delay(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        }

        private static CoreProcess StartCore(string? path = null)
        {
            CoreProcess core = new(path ?? CoreProcess.DefaultPath, NullLogger<CoreProcess>.Instance);
            core.Start();
            return core;
        }

        private static async Task WaitForAsync(CoreProcess core, CoreState expected)
        {
            // Without this option, the test would go on inside the notification of the Core, which could then not end.
            TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            using IDisposable subscription = core.State.Subscribe(state =>
            {
                if (state == expected)
                {
                    reached.TrySetResult();
                }
            });
            await reached.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        }

        /// <summary>Calls GetLines with an empty message and gives the gRPC status.</summary>
        private static async Task<string> GetLinesStatusAsync(CoreProcess core, string token)
        {
            using HttpClient client = new();
            using HttpRequestMessage request = new(HttpMethod.Post, new Uri(core.Address!, "logviewer.v1.LogViewerService/GetLines"))
            {
                Version = HttpVersion.Version20,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                Content = new ByteArrayContent(new byte[5]),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
            using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

            return response.Headers.GetValues("grpc-status").ShouldHaveSingleItem();
        }

        private static async Task<int> ReadProcessIdAsync(string file)
        {
            Stopwatch elapsed = Stopwatch.StartNew();
            while (elapsed.Elapsed < Timeout)
            {
                // File.ReadAllText would fail while the application writes, and make its writing fail.
                await using FileStream stream = new(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using StreamReader reader = new(stream);
                string text = await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
                if (text.EndsWith('\n'))
                {
                    return int.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
                }

                await Task.Delay(50, TestContext.Current.CancellationToken);
            }

            throw new TimeoutException("The application did not start its Core.");
        }
    }
}
