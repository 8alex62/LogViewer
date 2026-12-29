namespace LogViewer.Client.Mocks.Services
{
    using LogViewer.Client.Core.Services;

    /// <summary>A user who always chooses the same files, or always cancels.</summary>
    public sealed class MockFilePicker(params string[] paths) : IFilePicker
    {
        public Task<IReadOnlyList<string>> PickFilesAsync() => Task.FromResult<IReadOnlyList<string>>(paths);
    }
}
