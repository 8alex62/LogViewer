namespace LogViewer.Client.Core.States
{
    /// <summary>State of the Core, the program that reads the files.</summary>
    public enum CoreState
    {
        /// <summary>The Core does not answer yet.</summary>
        Starting,

        /// <summary>The Core answers.</summary>
        Ready,

        /// <summary>The Core could not start, or ended while the application runs.</summary>
        Stopped,
    }
}
