namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia.Controls;
    using Avalonia.Headless.XUnit;
    using Avalonia.Threading;
    using Avalonia.VisualTree;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.Mocks.Services;
    using LogViewer.Client.UI.Views;
    using Splat;

    public class MainWindowTests
    {
        [AvaloniaFact]
        public void ShowsTheTitleOfItsViewModel()
        {
            MainWindowViewModel viewModel = AppLocator.GetService<MainWindowViewModel>().ShouldNotBeNull();
            MainWindow window = new() { ViewModel = viewModel };

            window.Show();
            Dispatcher.UIThread.RunJobs(); // The bindings start once the window is loaded.

            window.Title.ShouldBe(viewModel.Title);
        }

        [AvaloniaFact]
        public void ShowsTheLinesOfTheFile()
        {
            MainWindow window = new() { ViewModel = AppLocator.GetService<MainWindowViewModel>() };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            window.GetVisualDescendants().OfType<LogLineView>().ShouldNotBeEmpty();
        }

        [AvaloniaTheory]
        [InlineData(CoreState.Starting, false)]
        [InlineData(CoreState.Ready, false)]
        [InlineData(CoreState.Stopped, true)]
        public void TellsWhenTheCoreIsStopped(CoreState state, bool told)
        {
            MockCoreStatus core = new(state);
            MainWindowViewModel viewModel = new(core, new LogFileViewModel(core, new MockLogService(totalLines: 0), new LaunchOptions(null)));
            MainWindow window = new() { ViewModel = viewModel };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            TextBlock message = window.FindControl<TextBlock>("CoreMessage").ShouldNotBeNull();
            message.IsVisible.ShouldBe(told);
            message.Text.ShouldBe(viewModel.CoreMessage);
        }
    }
}
