namespace LogViewer.Client.Mocks.Services
{
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;

    /// <summary>A file of numbered lines made on the fly, or one that cannot be opened.</summary>
    public sealed class MockLogService(long totalLines, LogServiceError? error = null) : ILogService
    {
        public Task<LogFile> OpenFileAsync(string path) =>
            error is LogServiceError reason
                ? Task.FromException<LogFile>(new LogServiceException(reason))
                : Task.FromResult(new LogFile("0"));

        public Task<LogPage> GetLinesAsync(LogFile file, long start, int count)
        {
            IEnumerable<LogLine> lines = Enumerable.Range(0, (int)Math.Min(count, totalLines - start))
                .Select(line => new LogLine(start + line, $"2026-12-28 10:00:00 INFO Sample line {start + line + 1}", IsTruncated: false));
            return Task.FromResult(new LogPage(totalLines, [.. lines]));
        }

        public Task CloseFileAsync(LogFile file) => Task.CompletedTask;
    }
}
