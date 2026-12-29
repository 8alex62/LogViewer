namespace LogViewer.Client.Core.Tests.ViewModels
{
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Tests.Services;
    using LogViewer.Client.Core.ViewModels;

    public class LogFileViewModelTests
    {
        [Fact]
        public async Task ShowsTheLinesOnceTheFileIsOpen()
        {
            TaskCompletionSource answer = new();
            FakeLogService logs = new(totalLines: 5) { Delay = answer.Task };
            LogFileViewModel viewModel = new(logs, "app.log");
            viewModel.Message.ShouldNotBeNull().ShouldContain("Opening");

            Task opening = viewModel.OpenAsync();
            viewModel.Message.ShouldNotBeNull().ShouldContain("Opening");
            viewModel.Lines.ShouldBeNull();

            answer.SetResult();
            await opening;
            viewModel.Message.ShouldBeNull();
            viewModel.Lines.ShouldNotBeNull().Count.ShouldBe(5);
        }

        [Fact]
        public void HasTheNameAndThePathOfTheFile()
        {
            string path = Path.Combine("logs", "app.log");
            LogFileViewModel viewModel = new(new FakeLogService(totalLines: 5), path);

            viewModel.FileName.ShouldBe("app.log");
            viewModel.FilePath.ShouldBe(path);
        }

        [Fact]
        public async Task AnEmptyFileIsNotAnError()
        {
            LogFileViewModel viewModel = new(new FakeLogService(totalLines: 0), "app.log");

            await viewModel.OpenAsync();

            viewModel.Message.ShouldBeNull();
            viewModel.Lines.ShouldNotBeNull().Count.ShouldBe(0);
        }

        [Theory]
        [InlineData(LogServiceError.FileNotFound, "This file does not exist: app.log")]
        [InlineData(LogServiceError.AccessDenied, "You are not allowed to read this file: app.log")]
        [InlineData(LogServiceError.Unknown, "LogViewer could not read this file: app.log")]
        [InlineData(LogServiceError.CoreUnavailable, null)] // The main window tells it.
        public async Task TellsWhyTheFileIsNotOpen(LogServiceError error, string? message)
        {
            LogFileViewModel viewModel = new(new FakeLogService(totalLines: 5) { Error = error }, "app.log");

            await viewModel.OpenAsync();

            viewModel.Message.ShouldBe(message);
            viewModel.Lines.ShouldBeNull();
        }

        [Fact]
        public async Task OnlyOpensAgainAfterAnError()
        {
            FakeLogService logs = new(totalLines: 5) { Error = LogServiceError.FileNotFound };
            LogFileViewModel viewModel = new(logs, "app.log");
            await viewModel.OpenAsync();

            logs.Error = null;
            await viewModel.OpenAsync();
            LogLineCollection lines = viewModel.Lines.ShouldNotBeNull();
            viewModel.Message.ShouldBeNull();

            await viewModel.OpenAsync();
            viewModel.Lines.ShouldBeSameAs(lines);
            logs.OpenedPaths.ShouldBe(["app.log", "app.log"]);
        }

        [Fact]
        public async Task TellsThatAPageCannotBeReadUntilOneIs()
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = new(logs, "app.log");
            await viewModel.OpenAsync();
            LogLineCollection lines = viewModel.Lines.ShouldNotBeNull();

            logs.Error = LogServiceError.Unknown;
            _ = lines[0];
            viewModel.Message.ShouldNotBeNull().ShouldContain("could not read");

            logs.Error = null;
            _ = lines[0];
            viewModel.Message.ShouldBeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData(LogServiceError.CoreUnavailable)] // The Core has stopped: it holds no file anymore.
        public async Task ClosesTheFileOnce(LogServiceError? error)
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = new(logs, "app.log");
            await viewModel.OpenAsync();

            logs.Error = error;
            await viewModel.CloseAsync();
            await viewModel.CloseAsync();

            logs.ClosedIds.ShouldBe(["app.log"]);
        }

        [Fact]
        public async Task ClosesAFileThatWasStillOpening()
        {
            TaskCompletionSource answer = new();
            FakeLogService logs = new(totalLines: 5) { Delay = answer.Task };
            LogFileViewModel viewModel = new(logs, "app.log");
            Task opening = viewModel.OpenAsync();

            await viewModel.CloseAsync();
            logs.ClosedIds.ShouldBeEmpty("The Core has not given its id yet.");

            answer.SetResult();
            await opening;
            logs.ClosedIds.ShouldBe(["app.log"]);
            logs.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task DoesNotOpenOnceClosed()
        {
            FakeLogService logs = new(totalLines: 5);
            LogFileViewModel viewModel = new(logs, "app.log");

            await viewModel.CloseAsync();
            await viewModel.OpenAsync();

            logs.OpenedPaths.ShouldBeEmpty();
        }
    }
}
