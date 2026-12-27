namespace LogViewer.Client.UI.Tests
{
    using Avalonia.Headless.XUnit;

    public class DesignDataTests
    {
        // A view model missing from the mocks gives an empty preview, without any error.
        [AvaloniaFact]
        public void EveryPreviewHasItsViewModel()
        {
            var properties = typeof(DesignData).GetProperties();

            properties.ShouldNotBeEmpty();
            properties.ShouldAllBe(property => property.GetValue(null) != null);
        }
    }
}
