namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia.Headless.XUnit;
    using Avalonia.Threading;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.UI.Views;
    using Splat;

    public class MainWindowTests
    {
        [AvaloniaFact]
        public void ShowsTheTitleOfItsViewModel()
        {
            var viewModel = AppLocator.GetService<MainWindowViewModel>().ShouldNotBeNull();
            var window = new MainWindow { ViewModel = viewModel };

            window.Show();
            Dispatcher.UIThread.RunJobs(); // The bindings start once the window is loaded.

            window.Title.ShouldBe(viewModel.Title);
        }
    }
}
