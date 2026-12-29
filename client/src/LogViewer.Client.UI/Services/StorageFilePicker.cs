namespace LogViewer.Client.UI.Services
{
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Controls.ApplicationLifetimes;
    using Avalonia.Platform.Storage;
    using LogViewer.Client.Core.Services;

    /// <summary>The file picker of the system, above the main window.</summary>
    public sealed class StorageFilePicker : IFilePicker
    {
        /// <summary>What the user can choose from: the first type is the one shown when the picker opens.</summary>
        public static IReadOnlyList<FilePickerFileType> FileTypes { get; } =
        [
            new("Log files") { Patterns = ["*.log", "*.txt"] },
            new("All files") { Patterns = ["*"] }, // Logs often have another name, such as app.log.1.
        ];

        public async Task<IReadOnlyList<string>> PickFilesAsync()
        {
            Window window = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow
                ?? throw new InvalidOperationException("The file picker needs the main window.");

            IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(
                new FilePickerOpenOptions { Title = "Open log files", FileTypeFilter = FileTypes, AllowMultiple = true });

            return [.. files.Select(file => file.TryGetLocalPath()).OfType<string>()];
        }
    }
}
