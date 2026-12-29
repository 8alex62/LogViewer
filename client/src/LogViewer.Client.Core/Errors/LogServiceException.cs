namespace LogViewer.Client.Core.Errors
{
    using LogViewer.Client.Core.Services;

    /// <summary>The only exception of <see cref="ILogService"/>.</summary>
    /// <remarks>It holds no detail of the Core, which could name a file: it can be logged.</remarks>
    public sealed class LogServiceException(LogServiceError error) : Exception($"The Core could not answer: {error}")
    {
        public LogServiceError Error { get; } = error;
    }
}
