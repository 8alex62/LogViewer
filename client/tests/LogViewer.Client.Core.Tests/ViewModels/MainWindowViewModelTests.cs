namespace LogViewer.Client.Core.Tests.ViewModels
{
    using System.Windows.Input;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Core.Tests.Services;
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Primitives;
    using ReactiveUI.Primitives.Concurrency;

    public class MainWindowViewModelTests
    {
        private readonly FakeCoreStatus core = new(CoreState.Starting);
        private readonly FakeFilePicker picker = new();
        private readonly FakeLogService logs = new(totalLines: 5);

        // No UI thread here: the view model changes at once.
        public MainWindowViewModelTests() => RxSchedulers.MainThreadScheduler = Sequencer.Immediate;

        [Fact]
        public void TitleIsTheNameOfTheApplication() =>
            this.Create().Title.ShouldBe("LogViewer");

        [Fact]
        public void TellsWhenTheCoreStops()
        {
            MainWindowViewModel viewModel = this.Create();
            viewModel.CoreMessage.ShouldBeNull();

            this.core.Signal.OnNext(CoreState.Ready);
            viewModel.CoreMessage.ShouldBeNull();

            this.core.Signal.OnNext(CoreState.Stopped);
            viewModel.CoreMessage.ShouldNotBeNull().ShouldContain("Restart LogViewer");
        }

        [Fact]
        public void OpensTheFileThatTheUserChooses()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);

            this.picker.Path = "app.log";
            viewModel.OpenFile.Execute().Subscribe();

            this.logs.OpenedPaths.ShouldBe(["app.log"]);
            viewModel.File.Lines.ShouldNotBeNull().Count.ShouldBe(5);
        }

        [Fact]
        public void KeepsTheCurrentFileWhenTheUserCancels()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.picker.Path = "app.log";
            viewModel.OpenFile.Execute().Subscribe();
            LogLineCollection lines = viewModel.File.Lines.ShouldNotBeNull();

            this.picker.Path = null;
            viewModel.OpenFile.Execute().Subscribe();

            this.logs.OpenedPaths.ShouldBe(["app.log"]);
            viewModel.File.Lines.ShouldBeSameAs(lines);
        }

        [Fact]
        public void OnlyOpensFilesWhileTheCoreRuns()
        {
            ICommand command = this.Create().OpenFile;
            command.CanExecute(null).ShouldBeFalse();

            this.core.Signal.OnNext(CoreState.Ready);
            command.CanExecute(null).ShouldBeTrue();

            this.core.Signal.OnNext(CoreState.Stopped);
            command.CanExecute(null).ShouldBeFalse();
        }

        private MainWindowViewModel Create() =>
            new(this.core, this.picker, new LogFileViewModel(this.core, this.logs, new LaunchOptions(null)));
    }
}
