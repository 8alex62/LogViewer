namespace LogViewer.Client.Core.Models
{
    /// <summary>A file opened by the Core.</summary>
    /// <param name="Id">How the Core knows the file. Only valid until the Core stops.</param>
    public sealed record LogFile(string Id);
}
