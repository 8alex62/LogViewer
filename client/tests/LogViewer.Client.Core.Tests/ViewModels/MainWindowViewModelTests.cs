namespace LogViewer.Client.Core.Tests.ViewModels
{
    using LogViewer.Client.Core.ViewModels;

    public class MainWindowViewModelTests
    {
        [Fact]
        public void TitleIsTheNameOfTheApplication() =>
            new MainWindowViewModel().Title.ShouldBe("LogViewer");
    }
}
