namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Headless;
    using Avalonia.Headless.XUnit;
    using Avalonia.Input;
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
            MainWindowViewModel viewModel = Create(core, totalLines: 0);
            MainWindow window = new() { ViewModel = viewModel };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            window.FindControl<Button>("OpenFile").ShouldNotBeNull().IsEffectivelyEnabled.ShouldBe(state == CoreState.Ready);
            TextBlock message = window.FindControl<TextBlock>("CoreMessage").ShouldNotBeNull();
            message.IsVisible.ShouldBe(told);
            message.Text.ShouldBe(viewModel.CoreMessage);
        }

        [AvaloniaTheory]
        [InlineData(false)]
        [InlineData(true)]
        public void OpensTheChosenFileWithTheButtonOrTheKeyboard(bool keyboard)
        {
            MainWindow window = new() { ViewModel = Create(new MockCoreStatus(CoreState.Ready), totalLines: 5) };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.GetVisualDescendants().OfType<LogLineView>().ShouldBeEmpty();

            if (keyboard)
            {
                window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control);
            }
            else
            {
                Button button = window.FindControl<Button>("OpenFile").ShouldNotBeNull();
                Point center = button.TranslatePoint(button.Bounds.WithX(0).WithY(0).Center, window).ShouldNotBeNull();
                window.MouseDown(center, MouseButton.Left);
                window.MouseUp(center, MouseButton.Left);
            }

            Dispatcher.UIThread.RunJobs();

            window.GetVisualDescendants().OfType<LogLineView>().Count(line => line.IsEffectivelyVisible).ShouldBe(5);
        }

        private static MainWindowViewModel Create(MockCoreStatus core, long totalLines) =>
            new(core, new MockFilePicker("picked.log"), new LogFileViewModel(core, new MockLogService(totalLines), new LaunchOptions(null)));
    }
}
