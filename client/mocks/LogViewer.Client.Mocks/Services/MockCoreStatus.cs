namespace LogViewer.Client.Mocks.Services
{
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Core.States;
    using ReactiveUI.Primitives.Signals;

    /// <summary>A Core that stays in the same state, without any process.</summary>
    public sealed class MockCoreStatus(CoreState state) : ICoreStatus
    {
        public IObservable<CoreState> State { get; } = new BehaviorSignal<CoreState>(state);
    }
}
