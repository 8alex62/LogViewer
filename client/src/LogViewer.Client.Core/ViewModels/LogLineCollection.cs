namespace LogViewer.Client.Core.ViewModels
{
    using System.Collections;
    using System.Globalization;
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;

    /// <summary>
    /// The lines of a file, as a list that the view can scroll at once: a line is given empty, then filled when its
    /// page arrives. Only the last pages used stay in memory. Not thread-safe: for the UI thread only.
    /// </summary>
    /// <param name="logs">Reads the pages.</param>
    /// <param name="file">The open file.</param>
    /// <param name="totalLines">Number of lines of the file.</param>
    /// <param name="pageRead">Called after each page, with the error if it could not be read.</param>
    // IList and not only IReadOnlyList: Avalonia copies the other collections, so it would load the whole file.
    public sealed class LogLineCollection(ILogService logs, LogFile file, long totalLines, Action<LogServiceError?> pageRead)
        : IReadOnlyList<LogLineViewModel>, IList
    {
        /// <summary>Number of lines of a page.</summary>
        public const int PageSize = 100;

        /// <summary>Number of pages kept: enough for a very tall window and the pages around it.</summary>
        public const int MaxPages = 10;

        private readonly ILogService logs = logs;
        private readonly LogFile file = file;
        private readonly Action<LogServiceError?> pageRead = pageRead;
        private readonly int numberWidth = totalLines.ToString(CultureInfo.InvariantCulture).Length;
        private readonly Dictionary<int, LogLineViewModel[]> pages = [];
        private readonly List<int> lastUsed = []; // Page numbers, the last one used at the end.

        /// <summary>Number of lines. A list cannot hold more than two billion of them: the next ones are not shown.</summary>
        public int Count { get; } = (int)Math.Min(totalLines, int.MaxValue);

        bool IList.IsFixedSize => true;

        bool IList.IsReadOnly => true;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        /// <summary>Gives a line at once, and asks for its page if it is not in memory.</summary>
        public LogLineViewModel this[int index]
        {
            get
            {
                ArgumentOutOfRangeException.ThrowIfNegative(index);
                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, this.Count);

                (int page, int line) = Math.DivRem(index, PageSize);
                return this.GetPage(page)[line];
            }
        }

        object? IList.this[int index]
        {
            get => this[index];
            set => throw new NotSupportedException();
        }

        // Going through all the lines would load the whole file.
        IEnumerator<LogLineViewModel> IEnumerable<LogLineViewModel>.GetEnumerator() => throw new NotSupportedException();

        // Avalonia goes through the list that another one replaces, to find the controls in it: there is none, so the
        // lines in memory are enough.
        IEnumerator IEnumerable.GetEnumerator() => this.pages.Values.SelectMany(lines => lines).GetEnumerator();

        void ICollection.CopyTo(Array array, int index) => throw new NotSupportedException();

        bool IList.Contains(object? value) => ((IList)this).IndexOf(value) >= 0;

        int IList.IndexOf(object? value) =>
            value is LogLineViewModel line && line.Index < this.Count ? (int)line.Index : -1;

        int IList.Add(object? value) => throw new NotSupportedException();

        void IList.Clear() => throw new NotSupportedException();

        void IList.Insert(int index, object? value) => throw new NotSupportedException();

        void IList.Remove(object? value) => throw new NotSupportedException();

        void IList.RemoveAt(int index) => throw new NotSupportedException();

        private LogLineViewModel[] GetPage(int number)
        {
            this.lastUsed.Remove(number);
            this.lastUsed.Add(number);
            if (this.pages.TryGetValue(number, out LogLineViewModel[]? lines))
            {
                return lines;
            }

            if (this.lastUsed.Count > MaxPages)
            {
                this.pages.Remove(this.lastUsed[0]);
                this.lastUsed.RemoveAt(0);
            }

            int start = number * PageSize;
            lines = new LogLineViewModel[Math.Min(PageSize, this.Count - start)];
            for (int line = 0; line < lines.Length; line++)
            {
                lines[line] = new LogLineViewModel(start + line, this.numberWidth);
            }

            this.pages.Add(number, lines);
            _ = this.LoadAsync(number, lines);
            return lines;
        }

        private async Task LoadAsync(int number, LogLineViewModel[] lines)
        {
            try
            {
                // The Core gives fewer lines than asked when they are long.
                int loaded = 0;
                while (loaded < lines.Length)
                {
                    LogPage page = await this.logs.GetLinesAsync(this.file, lines[loaded].Index, lines.Length - loaded);
                    if (page.Lines.Count == 0)
                    {
                        break; // Never before the end of the file, but asking again would never end.
                    }

                    foreach (LogLine line in page.Lines)
                    {
                        lines[loaded++].Load(line);
                    }
                }

                this.pageRead(null);
            }
            catch (LogServiceException exception)
            {
                // Forget the page, to ask for it again the next time it is shown.
                if (this.pages.GetValueOrDefault(number) == lines)
                {
                    this.pages.Remove(number);
                    this.lastUsed.Remove(number);
                }

                this.pageRead(exception.Error);
            }
        }
    }
}
