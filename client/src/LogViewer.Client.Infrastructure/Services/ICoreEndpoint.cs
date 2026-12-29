namespace LogViewer.Client.Infrastructure.Services
{
    /// <summary>Where to send the requests to the Core.</summary>
    public interface ICoreEndpoint
    {
        /// <summary>
        /// Address of the Core, or nothing when it is not ready or has stopped. Read it before each request: once the
        /// Core has stopped, another program can take its port and must not receive the paths of the files.
        /// </summary>
        Uri? Address { get; }

        /// <summary>Secret to send with each request. Never log it.</summary>
        string Token { get; }
    }
}
