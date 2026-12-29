namespace LogViewer.Client.Core.Tests.Services
{
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;

    /// <summary>Files of numbered lines, which keep the requests they receive. The id of a file is its path.</summary>
    internal sealed class FakeLogService(int totalLines) : ILogService
    {
        public List<string> OpenedPaths { get; } = [];

        public List<string> ClosedIds { get; } = [];

        public List<(long Start, int Count)> Requests { get; } = [];

        /// <summary>Most lines given at once, whatever the request.</summary>
        public int MaxLines { get; set; } = int.MaxValue;

        /// <summary>Why the next requests fail, if they do.</summary>
        public LogServiceError? Error { get; set; }

        /// <summary>What each answer waits for.</summary>
        public Task Delay { get; set; } = Task.CompletedTask;

        public async Task<LogFile> OpenFileAsync(string path)
        {
            this.OpenedPaths.Add(path);
            await this.AnswerAsync();
            return new LogFile(path);
        }

        public async Task<LogPage> GetLinesAsync(LogFile file, long start, int count)
        {
            this.ClosedIds.ShouldNotContain(file.Id);
            this.Requests.Add((start, count));
            await this.AnswerAsync();
            int length = (int)Math.Min(Math.Min(count, this.MaxLines), totalLines - start);
            return new LogPage(totalLines, [.. Enumerable.Range((int)start, length).Select(index => new LogLine(index, $"line {index}", IsTruncated: false))]);
        }

        public Task CloseFileAsync(LogFile file)
        {
            this.ClosedIds.Add(file.Id);
            return this.AnswerAsync();
        }

        private async Task AnswerAsync()
        {
            await this.Delay;
            if (this.Error is LogServiceError error)
            {
                throw new LogServiceException(error);
            }
        }
    }
}
