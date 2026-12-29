namespace LogViewer.Client.Core.Services
{
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;

    /// <summary>Reads log files, through the Core.</summary>
    public interface ILogService
    {
        /// <summary>Opens a file. The answer can take time: the Core first reads the file whole, to find its lines.</summary>
        /// <exception cref="LogServiceException">The file cannot be read.</exception>
        Task<LogFile> OpenFileAsync(string path);

        /// <summary>Reads the lines that start at the index <paramref name="start"/>.</summary>
        /// <returns>
        /// At most <paramref name="count"/> lines, or fewer: at the end of the file, or when the lines are long. Before
        /// the end of the file, there is always at least one.
        /// </returns>
        /// <exception cref="LogServiceException">The file cannot be read.</exception>
        Task<LogPage> GetLinesAsync(LogFile file, long start, int count);

        /// <summary>Lets the Core forget a file. Its lines cannot be read anymore.</summary>
        /// <exception cref="LogServiceException">The file is not open, or the Core has stopped.</exception>
        Task CloseFileAsync(LogFile file);
    }
}
