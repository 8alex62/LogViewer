namespace LogViewer.Client.Core.ViewModels
{
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Core.States;
    using ReactiveUI;
    using ReactiveUI.Primitives;

    /// <summary>The open file: its lines, or why they are not shown.</summary>
    public sealed class LogFileViewModel : ReactiveObject
    {
        private const string Opening = "Opening the file…";

        private readonly ILogService logs;
        private LogLineCollection? lines;
        private string? message;
        private int openings; // Number of files opened so far.

        /// <summary>Opens the file given at launch, if any, as soon as the Core is ready.</summary>
        public LogFileViewModel(ICoreStatus core, ILogService logs, LaunchOptions options)
        {
            this.logs = logs;
            if (options.FilePath is not string path)
            {
                return;
            }

            this.message = Opening;
            core.State
                .Where(state => state != CoreState.Starting) // Also when it cannot start: the answer ends the opening.
                .Take(1)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(async _ => await this.OpenAsync(path));
        }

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

        /// <summary>Opens a file in place of the current one. <see cref="Message"/> tells if it cannot be read.</summary>
        public async Task OpenAsync(string path)
        {
            // The user can open another file before the end: only the last one is shown.
            int opening = ++this.openings;
            this.Lines = null;
            this.Message = Opening;
            try
            {
                LogFile file = await this.logs.OpenFileAsync(path);
                LogPage start = await this.logs.GetLinesAsync(file, start: 0, count: 1); // Only for the number of lines.
                if (opening == this.openings)
                {
                    this.Lines = new LogLineCollection(this.logs, file, start.TotalLines, error => this.Tell(opening, error, path));
                    this.Message = null;
                }
            }
            catch (LogServiceException exception)
            {
                this.Tell(opening, exception.Error, path);
            }
        }

        private static string? Describe(LogServiceError? error, string path) => error switch
        {
            null => null,
            LogServiceError.CoreUnavailable => null, // The main window already tells it.
            LogServiceError.FileNotFound => $"This file does not exist: {path}",
            LogServiceError.AccessDenied => $"You are not allowed to read this file: {path}",
            _ => $"LogViewer could not read this file: {path}",
        };

        // Nothing about a file that is not the one shown anymore.
        private void Tell(int opening, LogServiceError? error, string path)
        {
            if (opening == this.openings)
            {
                this.Message = Describe(error, path);
            }
        }
    }
}
