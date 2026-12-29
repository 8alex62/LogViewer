namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia;
    using Avalonia.Automation;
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
        private static readonly string[] Paths =
            [Path.Combine("logs", "a.log"), Path.Combine("logs", "b.log"), Path.Combine("logs", "c.log")];

        [AvaloniaFact]
        public void ShowsTheTitleOfItsViewModel()
        {
            MainWindowViewModel viewModel = AppLocator.GetService<MainWindowViewModel>().ShouldNotBeNull();

            Show(viewModel).Title.ShouldBe(viewModel.Title);
        }

        [AvaloniaFact]
        public void ShowsTheLinesOfTheFile()
        {
            MainWindow window = Show(AppLocator.GetService<MainWindowViewModel>().ShouldNotBeNull());

            window.GetVisualDescendants().OfType<LogLineView>().ShouldNotBeEmpty();
        }

        [AvaloniaTheory]
        [InlineData(CoreState.Starting, false)]
        [InlineData(CoreState.Ready, false)]
        [InlineData(CoreState.Stopped, true)]
        public void TellsWhenTheCoreIsStopped(CoreState state, bool told)
        {
            MainWindowViewModel viewModel = Create(state);
            MainWindow window = Show(viewModel);

            window.FindControl<Button>("OpenFiles").ShouldNotBeNull().IsEffectivelyEnabled.ShouldBe(state == CoreState.Ready);
            TextBlock message = window.FindControl<TextBlock>("CoreMessage").ShouldNotBeNull();
            message.IsVisible.ShouldBe(told);
            message.Text.ShouldBe(viewModel.CoreMessage);
        }

        [AvaloniaTheory]
        [InlineData(false)]
        [InlineData(true)]
        public void OpensTheChosenFilesWithTheButtonOrTheKeyboard(bool keyboard)
        {
            MainWindow window = Show(Create());
            Tabs(window).ShouldBeEmpty();

            if (keyboard)
            {
                window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control);
                Dispatcher.UIThread.RunJobs();
            }
            else
            {
                Click(window, window.FindControl<Button>("OpenFiles").ShouldNotBeNull());
            }

            Names(window).ShouldBe(["a.log", "b.log", "c.log"]);
            Selected(window).ShouldBe("c.log");
            VisibleLines(window).ShouldNotBeEmpty();
        }

        [AvaloniaFact]
        public void ATabTellsThePathOfItsFile()
        {
            TabItem tab = Tabs(ShowThreeTabs())[0];

            ToolTip.GetTip(tab).ShouldBe(Paths[0]);
            AutomationProperties.GetName(tab).ShouldBe("a.log");
        }

        [AvaloniaFact]
        public void ATabKeepsItsLinesWhereTheyWere()
        {
            MainWindow window = ShowThreeTabs();
            Lines(window).ScrollIntoView(500_000);
            Lines(window).SelectedIndex = 500_000;
            Dispatcher.UIThread.RunJobs();
            string[] lines = VisibleLines(window);
            lines.ShouldContain(line => line.Contains("500001"));

            ClickTab(window, Tabs(window)[0]);
            Selected(window).ShouldBe("a.log");
            VisibleLines(window)[0].ShouldStartWith("      1 ");

            ClickTab(window, Tabs(window)[2]);
            Selected(window).ShouldBe("c.log");
            VisibleLines(window).ShouldBe(lines);
            Lines(window).SelectedIndex.ShouldBe(500_000);
        }

        [AvaloniaTheory]
        [InlineData(false)]
        [InlineData(true)]
        public void ClosesATabWithItsButtonOrAMiddleClick(bool middleClick)
        {
            MainWindow window = ShowThreeTabs();

            Close(window, tab: 0, middleClick);
            Names(window).ShouldBe(["b.log", "c.log"]);
            Selected(window).ShouldBe("c.log", "Another tab was closed.");

            Close(window, tab: 1, middleClick);
            Names(window).ShouldBe(["b.log"]);
            Selected(window).ShouldBe("b.log");
            VisibleLines(window).ShouldNotBeEmpty();

            Close(window, tab: 0, middleClick);
            Tabs(window).ShouldBeEmpty();
            VisibleLines(window).ShouldBeEmpty();
        }

        [AvaloniaFact]
        public void AMiddleClickOnTheLinesClosesNothing()
        {
            MainWindow window = ShowThreeTabs();

            Click(window, Lines(window), MouseButton.Middle);

            Tabs(window).Length.ShouldBe(3);
        }

        private static MainWindowViewModel Create(CoreState state = CoreState.Ready) =>
            new(
                new MockCoreStatus(state),
                new MockFilePicker(Paths),
                new MockLogService(totalLines: 1_000_000),
                new LaunchOptions(null));

        private static MainWindow Show(MainWindowViewModel viewModel)
        {
            MainWindow window = new() { ViewModel = viewModel };
            window.Show();
            Dispatcher.UIThread.RunJobs(); // The bindings start once the window is loaded.
            return window;
        }

        // The last one is selected.
        private static MainWindow ShowThreeTabs()
        {
            MainWindow window = Show(Create());
            Click(window, window.FindControl<Button>("OpenFiles").ShouldNotBeNull());
            return window;
        }

        private static void Close(MainWindow window, int tab, bool middleClick)
        {
            TabItem item = Tabs(window)[tab];
            if (middleClick)
            {
                ClickTab(window, item, MouseButton.Middle);
            }
            else
            {
                Click(window, item.GetVisualDescendants().OfType<Button>().ShouldHaveSingleItem());
            }
        }

        // On its left edge: depending on the font of the system, its center can be the button that closes it.
        private static void ClickTab(MainWindow window, TabItem tab, MouseButton button = MouseButton.Left) =>
            Click(window, tab, new Point(4, tab.Bounds.Height / 2), button);

        private static void Click(MainWindow window, Control control, MouseButton button = MouseButton.Left) =>
            Click(window, control, new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), button);

        private static void Click(MainWindow window, Control control, Point position, MouseButton button)
        {
            Point point = control.TranslatePoint(position, window).ShouldNotBeNull();
            window.MouseDown(point, button);
            window.MouseUp(point, button);
            Dispatcher.UIThread.RunJobs();
        }

        private static TabItem[] Tabs(MainWindow window) => [.. window.GetVisualDescendants().OfType<TabItem>()];

        private static IEnumerable<string?> Names(MainWindow window) =>
            Tabs(window).Select(tab => tab.GetVisualDescendants().OfType<TextBlock>().First(text => text.Name == "FileName").Text);

        private static string? Selected(MainWindow window) =>
            Tabs(window).Where(tab => tab.IsSelected).ShouldHaveSingleItem().DataContext.ShouldBeOfType<LogFileViewModel>().FileName;

        private static ListBox Lines(MainWindow window) =>
            window.GetVisualDescendants().OfType<LogFileView>().ShouldHaveSingleItem().FindControl<ListBox>("Lines").ShouldNotBeNull();

        // As on the screen, from top to bottom.
        private static string[] VisibleLines(MainWindow window) =>
            [.. window.GetVisualDescendants().OfType<LogLineView>()
                .Where(line => line.IsEffectivelyVisible)
                .Select(line => string.Join(' ', line.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text)))
                .Order(StringComparer.Ordinal)];
    }
}
