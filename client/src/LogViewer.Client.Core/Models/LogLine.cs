namespace LogViewer.Client.Core.Models
{
    /// <summary>One line of a file.</summary>
    /// <param name="Index">Position in the file, from 0.</param>
    /// <param name="Text">Text without its line ending.</param>
    /// <param name="IsTruncated">Whether <paramref name="Text"/> is only the start of a line that is too long.</param>
    public sealed record LogLine(long Index, string Text, bool IsTruncated);
}
