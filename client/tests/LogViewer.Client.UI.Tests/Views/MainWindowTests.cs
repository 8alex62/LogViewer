namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.Primitives;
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
                Press(window, PhysicalKey.O, RawInputModifiers.Control);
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

        [AvaloniaFact]
        public void GoesFromATabToAnotherWithTheKeyboard()
        {
            MainWindow window = ShowThreeTabs();

            Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
            Selected(window).ShouldBe("a.log", "The first tab comes after the last one.");

            Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
            Selected(window).ShouldBe("b.log");

            Press(window, PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift);
            Selected(window).ShouldBe("a.log");
        }

        [AvaloniaTheory]
        [InlineData(PhysicalKey.Digit1, "a.log")]
        [InlineData(PhysicalKey.Digit2, "b.log")]
        [InlineData(PhysicalKey.NumPad2, "b.log")]
        [InlineData(PhysicalKey.Digit9, "c.log")] // There is no ninth tab.
        public void GoesToATabByItsPositionWithTheKeyboard(PhysicalKey key, string selected)
        {
            MainWindow window = ShowThreeTabs();

            Press(window, key, RawInputModifiers.Control);

            Selected(window).ShouldBe(selected);
        }

        [AvaloniaFact]
        public void ClosesTheSelectedTabWithTheKeyboard()
        {
            MainWindow window = ShowThreeTabs();
            ClickTab(window, Tabs(window)[1]);

            Press(window, PhysicalKey.W, RawInputModifiers.Control);
            Names(window).ShouldBe(["a.log", "c.log"]);
            Selected(window).ShouldBe("c.log");

            Press(window, PhysicalKey.W, RawInputModifiers.Control);
            Press(window, PhysicalKey.W, RawInputModifiers.Control);
            Press(window, PhysicalKey.W, RawInputModifiers.Control); // Nothing left to close.
            Tabs(window).ShouldBeEmpty();
        }

        [AvaloniaTheory]
        [InlineData(PhysicalKey.Tab)]
        [InlineData(PhysicalKey.W)]
        public void TheArrowsMoveInTheLinesOfTheTabShownWithTheKeyboard(PhysicalKey key)
        {
            MainWindow window = ShowThreeTabs();
            Click(window, Lines(window));

            Press(window, key, RawInputModifiers.Control);
            Lines(window).SelectedIndex.ShouldBe(-1);
            Press(window, PhysicalKey.ArrowDown);

            Lines(window).SelectedIndex.ShouldBe(1, "The first line had the focus.");
        }

        [AvaloniaTheory]
        [InlineData(null)]
        [InlineData(500_010)]
        [InlineData(3)] // Out of sight.
        public void ATabShownWithTheKeyboardKeepsItsLinesWhereTheyWere(int? selectedIndex)
        {
            MainWindow window = ShowThreeTabs();
            Lines(window).SelectedIndex = selectedIndex ?? -1;
            Dispatcher.UIThread.RunJobs();
            Lines(window).ScrollIntoView(500_000);
            Lines(window).ScrollIntoView(500_020);
            Dispatcher.UIThread.RunJobs();
            Vector offset = Lines(window).Scroll.ShouldNotBeNull().Offset;

            Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
            Press(window, PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift);

            Selected(window).ShouldBe("c.log");
            Lines(window).Scroll.ShouldNotBeNull().Offset.ShouldBe(offset);
            Lines(window).SelectedIndex.ShouldBe(selectedIndex ?? -1);

            Press(window, PhysicalKey.ArrowDown);
            int next = Lines(window).SelectedIndex;
            next.ShouldBeInRange(499_900, 500_100, "The arrows start from the lines that are visible.");
            if (selectedIndex == 500_010)
            {
                next.ShouldBe(500_011);
            }
        }

        [AvaloniaFact]
        public void TheShortcutOfTheTabThatIsShownDoesNotScroll()
        {
            MainWindow window = ShowThreeTabs();
            window.Width = window.MinWidth; // Too narrow for the lines.
            Dispatcher.UIThread.RunJobs();
            IScrollable scroll = Lines(window).Scroll.ShouldNotBeNull();
            scroll.Offset = new Vector(5, 0);
            Dispatcher.UIThread.RunJobs();
            scroll.Offset.X.ShouldBe(5);

            Press(window, PhysicalKey.Digit3, RawInputModifiers.Control);

            Lines(window).IsKeyboardFocusWithin.ShouldBeTrue();
            scroll.Offset.X.ShouldBe(5);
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

        private static void Press(MainWindow window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.KeyPressQwerty(key, modifiers);
            window.KeyReleaseQwerty(key, modifiers);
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
