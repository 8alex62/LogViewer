namespace LogViewer.Client.UI.Tests.Services
{
    using LogViewer.Client.UI.Services;

    public class StorageFilePickerTests
    {
        // The picker itself belongs to the system: it is checked by hand.
        [Fact]
        public void OffersTheLogFilesThenAllFiles() =>
            StorageFilePicker.FileTypes.Select(type => string.Join(' ', type.Patterns.ShouldNotBeNull()))
                .ShouldBe(["*.log *.txt", "*"]);
    }
}
