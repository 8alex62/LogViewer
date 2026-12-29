namespace LogViewer.Client.Core.Tests.ViewModels
{
    using System.Windows.Input;
    using LogViewer.Client.Core.Errors;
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
        public void OpensTheFileGivenAtLaunchOnceTheCoreIsReady()
        {
            MainWindowViewModel viewModel = this.Create("app.log");
            LogFileViewModel file = viewModel.Files.ShouldHaveSingleItem();
            viewModel.SelectedFile.ShouldBe(file);
            this.logs.OpenedPaths.ShouldBeEmpty();

            this.core.Signal.OnNext(CoreState.Ready);

            this.logs.OpenedPaths.ShouldBe(["app.log"]);
            file.Lines.ShouldNotBeNull().Count.ShouldBe(5);
        }

        [Fact]
        public void HasNoTabWithoutAFile()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);

            viewModel.Files.ShouldBeEmpty();
            viewModel.SelectedFile.ShouldBeNull();
        }

        [Fact]
        public void OpensEachChosenFileInItsTab()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);

            this.Choose(viewModel, "a.log", "b.log");
            this.Choose(viewModel, "c.log");

            Names(viewModel).ShouldBe(["a.log", "b.log", "c.log"]);
            viewModel.Files.ShouldAllBe(file => file.Lines != null);
            viewModel.SelectedFile.ShouldBe(viewModel.Files[2]);
        }

        [Fact]
        public void OpensEachDroppedFileInItsTab()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log");

            viewModel.DropFiles.Execute(["b.log", "a.log", "c.log"]).Subscribe();

            Names(viewModel).ShouldBe(["a.log", "b.log", "c.log"]);
            viewModel.Files.ShouldAllBe(file => file.Lines != null);
            viewModel.SelectedFile.ShouldBe(viewModel.Files[2]);
        }

        [Fact]
        public void KeepsTheTabsWhenTheUserCancels()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log", "b.log");
            viewModel.SelectedFile = viewModel.Files[0];

            this.Choose(viewModel);

            Names(viewModel).ShouldBe(["a.log", "b.log"]);
            viewModel.SelectedFile.ShouldBe(viewModel.Files[0]);
        }

        [Fact]
        public void ShowsTheTabOfAFileThatIsAlreadyOpen()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log", "b.log");

            this.Choose(viewModel, "a.log");

            Names(viewModel).ShouldBe(["a.log", "b.log"]);
            viewModel.SelectedFile.ShouldBe(viewModel.Files[0]);
            this.logs.OpenedPaths.ShouldBe(["a.log", "b.log"]);
        }

        [Fact]
        public void OnlyWindowsIgnoresTheCaseOfAPath()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);

            this.Choose(viewModel, "app.log");
            this.Choose(viewModel, "APP.log");

            viewModel.Files.Count.ShouldBe(OperatingSystem.IsWindows() ? 1 : 2);
        }

        [Fact]
        public void TriesAgainAFileThatCouldNotBeRead()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.logs.Error = LogServiceError.FileNotFound;
            this.Choose(viewModel, "app.log");

            this.logs.Error = null;
            this.Choose(viewModel, "app.log");

            viewModel.Files.ShouldHaveSingleItem().Lines.ShouldNotBeNull();
        }

        [Theory]
        [InlineData("a.log", "b.log", "b.log", "c.log")] // The next one.
        [InlineData("c.log", "b.log", "a.log", "b.log")] // The previous one, as there is no next one.
        public void ClosingTheSelectedTabShowsItsNeighbor(string closed, string selected, params string[] left)
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log", "b.log", "c.log");
            viewModel.SelectedFile = File(viewModel, closed);

            File(viewModel, closed).Close.Execute().Subscribe();

            Names(viewModel).ShouldBe(left);
            viewModel.SelectedFile.ShouldBe(File(viewModel, selected));
            this.logs.ClosedIds.ShouldBe([closed]);
        }

        [Fact]
        public void ClosingAnotherTabKeepsTheSelectedOne()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log", "b.log");

            File(viewModel, "a.log").Close.Execute().Subscribe();

            viewModel.SelectedFile.ShouldBe(viewModel.Files.ShouldHaveSingleItem());
            Names(viewModel).ShouldBe(["b.log"]);
        }

        [Fact]
        public void ClosesTheLastTabOnce()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "app.log");
            LogFileViewModel file = viewModel.Files[0];

            file.Close.Execute().Subscribe();
            file.Close.Execute().Subscribe(); // The second click of a double click.

            viewModel.Files.ShouldBeEmpty();
            viewModel.SelectedFile.ShouldBeNull();
            this.logs.ClosedIds.ShouldBe(["app.log"]);
        }

        [Fact]
        public void ShowsTheNextAndThePreviousTabInALoop()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log", "b.log", "c.log");

            Shown(viewModel, viewModel.ShowNextFile, times: 4).ShouldBe(["a.log", "b.log", "c.log", "a.log"]);
            Shown(viewModel, viewModel.ShowPreviousFile, times: 4).ShouldBe(["c.log", "b.log", "a.log", "c.log"]);
        }

        [Theory]
        [InlineData(0, "a.log")]
        [InlineData(1, "b.log")]
        [InlineData(2, "b.log")] // There is no third tab.
        public void ShowsATabByItsPosition(int index, string selected)
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log", "b.log");

            viewModel.ShowFile.Execute(index).Subscribe();

            viewModel.SelectedFile.ShouldBe(File(viewModel, selected));
        }

        [Fact]
        public void ClosesTheSelectedTab()
        {
            MainWindowViewModel viewModel = this.Create();
            this.core.Signal.OnNext(CoreState.Ready);
            this.Choose(viewModel, "a.log", "b.log");

            viewModel.CloseSelectedFile.Execute().Subscribe();

            Names(viewModel).ShouldBe(["a.log"]);
            viewModel.SelectedFile.ShouldBe(viewModel.Files[0]);
            this.logs.ClosedIds.ShouldBe(["b.log"]);
        }

        [Fact]
        public void TheCommandsOfTheTabsDoNothingWithoutATab()
        {
            MainWindowViewModel viewModel = this.Create();

            viewModel.ShowNextFile.Execute().Subscribe();
            viewModel.ShowPreviousFile.Execute().Subscribe();
            viewModel.ShowFile.Execute(0).Subscribe();
            viewModel.CloseSelectedFile.Execute().Subscribe();

            viewModel.SelectedFile.ShouldBeNull();
        }

        [Fact]
        public void OnlyOpensFilesWhileTheCoreRuns()
        {
            MainWindowViewModel viewModel = this.Create();
            ICommand[] commands = [viewModel.OpenFiles, viewModel.DropFiles];
            commands.ShouldAllBe(command => !command.CanExecute(null));

            this.core.Signal.OnNext(CoreState.Ready);
            commands.ShouldAllBe(command => command.CanExecute(null));

            this.core.Signal.OnNext(CoreState.Stopped);
            commands.ShouldAllBe(command => !command.CanExecute(null));
        }

        private static IEnumerable<string> Names(MainWindowViewModel viewModel) => viewModel.Files.Select(file => file.FileName);

        private static List<string?> Shown(MainWindowViewModel viewModel, ReactiveCommand<RxVoid, RxVoid> command, int times)
        {
            List<string?> names = [];
            for (int i = 0; i < times; i++)
            {
                command.Execute().Subscribe();
                names.Add(viewModel.SelectedFile?.FileName);
            }

            return names;
        }

        private static LogFileViewModel File(MainWindowViewModel viewModel, string name) =>
            viewModel.Files.Single(file => file.FileName == name);

        private MainWindowViewModel Create(string? path = null) =>
            new(this.core, this.picker, this.logs, new LaunchOptions(path));

        private void Choose(MainWindowViewModel viewModel, params string[] paths)
        {
            this.picker.Paths = paths;
            viewModel.OpenFiles.Execute().Subscribe();
        }
    }
}
