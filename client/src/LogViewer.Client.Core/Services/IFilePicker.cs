namespace LogViewer.Client.Core.Services
{
    /// <summary>Lets the user choose a file to open.</summary>
    public interface IFilePicker
    {
        /// <summary>Shows the file picker of the system, and waits for the user.</summary>
        /// <returns>The full path of the file, or null if the user cancelled.</returns>
        Task<string?> PickFileAsync();
    }
}
