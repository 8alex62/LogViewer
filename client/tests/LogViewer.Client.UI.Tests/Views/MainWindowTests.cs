namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia.Controls;
    using Avalonia.Headless.XUnit;
    using Avalonia.Threading;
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

        [AvaloniaTheory]
        [InlineData(CoreState.Starting, false)]
        [InlineData(CoreState.Ready, false)]
        [InlineData(CoreState.Stopped, true)]
        public void TellsWhenTheCoreIsStopped(CoreState state, bool told)
        {
            MainWindowViewModel viewModel = new(new MockCoreStatus(state));
            MainWindow window = new() { ViewModel = viewModel };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            TextBlock message = window.FindControl<TextBlock>("CoreMessage").ShouldNotBeNull();
            message.IsVisible.ShouldBe(told);
            message.Text.ShouldBe(viewModel.CoreMessage);
        }
    }
}
