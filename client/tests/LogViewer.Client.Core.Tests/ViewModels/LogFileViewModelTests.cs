namespace LogViewer.Client.Core.Tests.ViewModels
{
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Core.Tests.Services;
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Primitives.Concurrency;

    public class LogFileViewModelTests
    {
        private readonly FakeCoreStatus core = new(CoreState.Starting);

        // No UI thread here: the view model changes at once.
        public LogFileViewModelTests() => RxSchedulers.MainThreadScheduler = Sequencer.Immediate;

        [Fact]
        public void OpensTheFileOnceTheCoreIsReady()
        {
            TaskCompletionSource answer = new();
            FakeLogService logs = new(totalLines: 5) { Delay = answer.Task };
            LogFileViewModel viewModel = this.Open(logs);
            logs.OpenedPaths.ShouldBeEmpty();
            viewModel.Message.ShouldNotBeNull().ShouldContain("Opening");

            this.core.Signal.OnNext(CoreState.Ready);
            logs.OpenedPaths.ShouldBe(["app.log"]);
            viewModel.Message.ShouldNotBeNull().ShouldContain("Opening");

            answer.SetResult();
            viewModel.Message.ShouldBeNull();
            viewModel.Lines.ShouldNotBeNull().Count.ShouldBe(5);
        }

        [Fact]
        public void ShowsNothingWithoutAFile()
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = this.Open(logs, path: null);

            this.core.Signal.OnNext(CoreState.Ready);

            logs.OpenedPaths.ShouldBeEmpty();
            viewModel.Message.ShouldBeNull();
            viewModel.Lines.ShouldBeNull();
        }

        [Fact]
        public void AnEmptyFileIsNotAnError()
        {
            LogFileViewModel viewModel = this.Open(new FakeLogService(totalLines: 0));

            this.core.Signal.OnNext(CoreState.Ready);

            viewModel.Message.ShouldBeNull();
            viewModel.Lines.ShouldNotBeNull().Count.ShouldBe(0);
        }

        [Theory]
        [InlineData(LogServiceError.FileNotFound, "This file does not exist: app.log")]
        [InlineData(LogServiceError.AccessDenied, "You are not allowed to read this file: app.log")]
        [InlineData(LogServiceError.Unknown, "LogViewer could not read this file: app.log")]
        [InlineData(LogServiceError.CoreUnavailable, null)] // The main window tells it.
        public void TellsWhyTheFileIsNotOpen(LogServiceError error, string? message)
        {
            LogFileViewModel viewModel = this.Open(new FakeLogService(totalLines: 5) { Error = error });

            this.core.Signal.OnNext(CoreState.Ready);

            viewModel.Message.ShouldBe(message);
            viewModel.Lines.ShouldBeNull();
        }

        [Fact]
        public void TellsThatAPageCannotBeReadUntilOneIs()
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = this.Open(logs);
            this.core.Signal.OnNext(CoreState.Ready);
            LogLineCollection lines = viewModel.Lines.ShouldNotBeNull();

            logs.Error = LogServiceError.Unknown;
            _ = lines[0];
            viewModel.Message.ShouldNotBeNull().ShouldContain("could not read");

            logs.Error = null;
            _ = lines[0];
            viewModel.Message.ShouldBeNull();
        }

        [Fact]
        public async Task OpensAnotherFileInPlaceOfTheCurrentOne()
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = this.Open(logs);
            this.core.Signal.OnNext(CoreState.Ready);
            LogLineCollection first = viewModel.Lines.ShouldNotBeNull();

            await viewModel.OpenAsync("other.log");

            logs.OpenedPaths.ShouldBe(["app.log", "other.log"]);
            viewModel.Lines.ShouldNotBeNull().ShouldNotBeSameAs(first);
            viewModel.Message.ShouldBeNull();
        }

        [Fact]
        public async Task AFileThatCannotBeReadReplacesTheCurrentOne()
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = this.Open(logs);
            this.core.Signal.OnNext(CoreState.Ready);

            logs.Error = LogServiceError.AccessDenied;
            await viewModel.OpenAsync("other.log");

            viewModel.Lines.ShouldBeNull();
            viewModel.Message.ShouldBe("You are not allowed to read this file: other.log");
        }

        [Theory]
        [InlineData(null)]
        [InlineData(LogServiceError.FileNotFound)]
        public async Task OnlyShowsTheLastFileOpened(LogServiceError? lateError)
        {
            TaskCompletionSource answer = new();
            FakeLogService logs = new(totalLines: 5) { Delay = answer.Task };
            LogFileViewModel viewModel = this.Open(logs, path: null);
            Task slow = viewModel.OpenAsync("slow.log");

            logs.Delay = Task.CompletedTask;
            await viewModel.OpenAsync("fast.log");
            LogLineCollection lines = viewModel.Lines.ShouldNotBeNull();

            logs.Error = lateError;
            answer.SetResult();
            await slow;

            viewModel.Lines.ShouldBeSameAs(lines);
            viewModel.Message.ShouldBeNull();
        }

        [Fact]
        public async Task ForgetsTheErrorsOfTheFileItReplaces()
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = this.Open(logs);
            this.core.Signal.OnNext(CoreState.Ready);
            LogLineCollection first = viewModel.Lines.ShouldNotBeNull();
            await viewModel.OpenAsync("other.log");

            logs.Error = LogServiceError.Unknown;
            _ = first[0];

            viewModel.Message.ShouldBeNull();
        }

        private LogFileViewModel Open(FakeLogService logs, string? path = "app.log") =>
            new(this.core, logs, new LaunchOptions(path));
    }
}
