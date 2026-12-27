namespace LogViewer.Client.UI.Tests.Design
{
    using System.Reflection;
    using Avalonia.Headless.XUnit;
    using LogViewer.Client.UI.Design;

    public class DesignDataTests
    {
        // A view model missing from the mocks gives an empty preview, without any error.
        [AvaloniaFact]
        public void EveryPreviewHasItsViewModel()
        {
            PropertyInfo[] properties = typeof(DesignData).GetProperties();

            properties.ShouldNotBeEmpty();
            properties.ShouldAllBe(property => property.GetValue(null) != null);
        }
    }
}
