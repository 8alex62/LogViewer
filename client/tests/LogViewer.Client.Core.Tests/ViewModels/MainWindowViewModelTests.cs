namespace LogViewer.Client.Core.Tests.ViewModels
{
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Core.ViewModels;
    using ReactiveUI;
    using ReactiveUI.Primitives.Concurrency;
    using ReactiveUI.Primitives.Signals;

    public class MainWindowViewModelTests
    {
        private readonly FakeCore core = new();

        // No UI thread here: the view model changes at once.
        public MainWindowViewModelTests() => RxSchedulers.MainThreadScheduler = Sequencer.Immediate;

        [Fact]
        public void TitleIsTheNameOfTheApplication() =>
            new MainWindowViewModel(this.core).Title.ShouldBe("LogViewer");

        [Fact]
        public void TellsWhenTheCoreStops()
        {
            MainWindowViewModel viewModel = new(this.core);
            viewModel.CoreMessage.ShouldBeNull();

            this.core.Signal.OnNext(CoreState.Ready);
            viewModel.CoreMessage.ShouldBeNull();

            this.core.Signal.OnNext(CoreState.Stopped);
            viewModel.CoreMessage.ShouldNotBeNull().ShouldContain("Restart LogViewer");
        }

        private sealed class FakeCore : ICoreStatus
        {
            public BehaviorSignal<CoreState> Signal { get; } = new(CoreState.Starting);

            public IObservable<CoreState> State => this.Signal;
        }
    }
}
