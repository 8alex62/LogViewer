namespace LogViewer.Client.Core.Services
{
    /// <summary>Lets the user choose the files to open.</summary>
    public interface IFilePicker
    {
        /// <summary>Shows the file picker of the system, and waits for the user.</summary>
        /// <returns>The full path of each file, or nothing if the user cancelled.</returns>
        Task<IReadOnlyList<string>> PickFilesAsync();
    }
}
