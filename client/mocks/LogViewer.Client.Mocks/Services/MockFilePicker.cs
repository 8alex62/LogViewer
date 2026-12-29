namespace LogViewer.Client.Mocks.Services
{
    using LogViewer.Client.Core.Services;

    /// <summary>A user who always chooses the same file, or always cancels.</summary>
    public sealed class MockFilePicker(string? path) : IFilePicker
    {
        public Task<string?> PickFileAsync() => Task.FromResult(path);
    }
}
