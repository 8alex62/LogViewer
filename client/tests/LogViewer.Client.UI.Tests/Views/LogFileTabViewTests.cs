namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia.Controls;
    using Avalonia.Headless.XUnit;
    using Avalonia.Threading;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.Mocks.Services;
    using LogViewer.Client.UI.Views;

    public class LogFileTabViewTests
    {
        [AvaloniaFact]
        public void ShowsTheNameOfTheFileWithoutItsDirectory()
        {
            LogFileViewModel file = new(new MockLogService(totalLines: 5), Path.Combine("logs", "app.log"));
            LogFileTabView view = new() { ViewModel = file };

            new Window { Content = view }.Show();
            Dispatcher.UIThread.RunJobs();

            view.FindControl<TextBlock>("FileName").ShouldNotBeNull().Text.ShouldBe("app.log");
            view.FindControl<Button>("Close").ShouldNotBeNull().Command.ShouldBe(file.Close);
        }
    }
}
