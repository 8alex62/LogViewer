namespace LogViewer.Client.Core.Models
{
    /// <summary>Lines that follow each other in a file.</summary>
    /// <param name="TotalLines">Number of lines of the whole file, not of the page.</param>
    /// <param name="Lines">The lines, in the order of the file.</param>
    public sealed record LogPage(long TotalLines, IReadOnlyList<LogLine> Lines);
}
