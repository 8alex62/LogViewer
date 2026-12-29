namespace LogViewer.Client.Core.Tests.Services
{
    using LogViewer.Client.Core.Services;

    /// <summary>A user who chooses the file set by the test, or cancels.</summary>
    internal sealed class FakeFilePicker : IFilePicker
    {
        public string? Path { get; set; }

        public Task<string?> PickFileAsync() => Task.FromResult(this.Path);
    }
}
