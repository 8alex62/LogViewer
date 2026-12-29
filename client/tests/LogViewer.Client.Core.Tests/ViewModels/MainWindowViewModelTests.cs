namespace LogViewer.Client.Core.Tests.ViewModels
{
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Core.Tests.Services;
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Primitives.Concurrency;

    public class MainWindowViewModelTests
    {
        private readonly FakeCoreStatus core = new(CoreState.Starting);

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

        private MainWindowViewModel Create() =>
            new(this.core, new LogFileViewModel(this.core, new FakeLogService(totalLines: 0), new LaunchOptions(null)));
    }
}
