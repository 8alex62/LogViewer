namespace LogViewer.Client.Core.ViewModels
{
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;
    using ReactiveUI;
    using ReactiveUI.Primitives;

    /// <summary>A file in its tab: its lines, or why they are not shown.</summary>
    public sealed class LogFileViewModel(ILogService logs, string filePath) : ReactiveObject
    {
        private const string Opening = "Opening the file…";

        private readonly ILogService logs = logs;
        private LogFile? file; // Only while the Core holds it.
        private LogLineCollection? lines;
        private string? message = Opening;
        private bool isOpening;
        private bool isClosed;

        /// <summary>Full path of the file.</summary>
        public string FilePath { get; } = filePath;

        /// <summary>Name of the file, without its directory.</summary>
        public string FileName { get; } = Path.GetFileName(filePath);

        /// <summary>Asks to close the tab. The main window does it.</summary>
        public ReactiveCommand<RxVoid, RxVoid> Close { get; } = ReactiveCommand.Create(() => { });

        /// <summary>The lines of the file, once it is open.</summary>
        public LogLineCollection? Lines
        {
            get => this.lines;
            private set => this.RaiseAndSetIfChanged(ref this.lines, value);
        }

        /// <summary>What to tell the user about the file, if anything.</summary>
        public string? Message
        {
            get => this.message;
            private set => this.RaiseAndSetIfChanged(ref this.message, value);
        }

        /// <summary>
        /// Opens the file, or tries again if it could not be read. Does nothing when it is already open.
        /// <see cref="Message"/> tells if it cannot be read.
        /// </summary>
        public async Task OpenAsync()
        {
            if (this.isOpening || this.isClosed || this.Lines is not null)
            {
                return;
            }

            this.isOpening = true;
            this.Message = Opening;
            try
            {
                this.file = await this.logs.OpenFileAsync(this.FilePath);
                if (this.isClosed)
                {
                    await this.ReleaseAsync(); // The user closed the tab before the answer.
                    return;
                }

                LogPage start = await this.logs.GetLinesAsync(this.file, start: 0, count: 1); // Only for the number of lines.
                this.Lines = new LogLineCollection(this.logs, this.file, start.TotalLines, error => this.Message = this.Describe(error));
                this.Message = null;
            }
            catch (LogServiceException exception)
            {
                this.Message = this.Describe(exception.Error);
                await this.ReleaseAsync();
            }
            finally
            {
                this.isOpening = false;
            }
        }

        /// <summary>Lets the Core forget the file, once its tab is closed.</summary>
        public Task CloseAsync()
        {
            this.isClosed = true;
            return this.ReleaseAsync();
        }

        private async Task ReleaseAsync()
        {
            if (this.file is not LogFile open)
            {
                return;
            }

            this.file = null;
            try
            {
                await this.logs.CloseFileAsync(open);
            }
            catch (LogServiceException)
            {
                // Nothing to tell: the Core has stopped, so it does not hold the file anymore.
            }
        }

        private string? Describe(LogServiceError? error) => error switch
        {
            null => null,
            LogServiceError.CoreUnavailable => null, // The main window already tells it.
            LogServiceError.FileNotFound => $"This file does not exist: {this.FilePath}",
            LogServiceError.AccessDenied => $"You are not allowed to read this file: {this.FilePath}",
            _ => $"LogViewer could not read this file: {this.FilePath}",
        };
    }
}
