namespace LogViewer.Client.Core.Services
{
    using LogViewer.Client.Core.States;

    /// <summary>Tells whether the Core can be used.</summary>
    public interface ICoreStatus
    {
        /// <summary>Gives the current state at once, then each change, from any thread.</summary>
        IObservable<CoreState> State { get; }
    }
}
