namespace LogViewer.Client.Core.Tests.Services
{
    using LogViewer.Client.Core.Services;

    /// <summary>A user who chooses the files set by the test, or cancels.</summary>
    internal sealed class FakeFilePicker : IFilePicker
    {
        public IReadOnlyList<string> Paths { get; set; } = [];

        public Task<IReadOnlyList<string>> PickFilesAsync() => Task.FromResult(this.Paths);
    }
}
