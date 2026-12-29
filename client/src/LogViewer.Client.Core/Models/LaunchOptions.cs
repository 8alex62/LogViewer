namespace LogViewer.Client.Core.Models
{
    /// <summary>What the user asked for when launching the application.</summary>
    /// <param name="FilePath">The file to open, if any.</param>
    public sealed record LaunchOptions(string? FilePath);
}
