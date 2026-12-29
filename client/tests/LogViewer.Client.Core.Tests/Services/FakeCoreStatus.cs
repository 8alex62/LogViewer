namespace LogViewer.Client.Core.Tests.Services
{
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Core.States;
    using ReactiveUI.Primitives.Signals;

    /// <summary>A Core whose state is set by the test.</summary>
    internal sealed class FakeCoreStatus(CoreState state) : ICoreStatus
    {
        public BehaviorSignal<CoreState> Signal { get; } = new(state);

        public IObservable<CoreState> State => this.Signal;
    }
}
