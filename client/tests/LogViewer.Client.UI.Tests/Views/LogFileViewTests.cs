namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia.Controls;
    using Avalonia.Headless.XUnit;
    using Avalonia.Threading;
    using Avalonia.VisualTree;
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.Mocks.Services;
    using LogViewer.Client.UI.Views;

    public class LogFileViewTests
    {
        [AvaloniaFact]
        public void ShowsTheVisibleLinesWithTheirNumbers()
        {
            LogFileView view = Show(new MockLogService(totalLines: 1_000_000));

            string[] lines = VisibleLines(view);
            lines[0].ShouldBe("      1 2026-12-28 10:00:00 INFO Sample line 1");
            lines[1].ShouldBe("      2 2026-12-28 10:00:00 INFO Sample line 2");
            lines.Length.ShouldBeLessThan(100, "Only the visible lines have a view.");
        }

        [AvaloniaFact]
        public void ScrollsToTheEndOfTheFile()
        {
            LogFileView view = Show(new MockLogService(totalLines: 1_000_000));

            view.FindControl<ListBox>("Lines").ShouldNotBeNull().ScrollIntoView(999_999);
            Dispatcher.UIThread.RunJobs();

            VisibleLines(view)[^1].ShouldBe("1000000 2026-12-28 10:00:00 INFO Sample line 1000000");
        }

        [AvaloniaFact]
        public void AnEmptyFileShowsNothing()
        {
            LogFileView view = Show(new MockLogService(totalLines: 0));

            VisibleLines(view).ShouldBeEmpty();
            Message(view).IsVisible.ShouldBeFalse();
        }

        [AvaloniaFact]
        public void TellsWhyTheFileIsNotOpen()
        {
            LogFileView view = Show(new MockLogService(totalLines: 0, LogServiceError.FileNotFound));

            Message(view).IsVisible.ShouldBeTrue();
            Message(view).Text.ShouldBe("This file does not exist: app.log");
        }

        [AvaloniaFact]
        public async Task ShowsAnotherFileFromItsStart()
        {
            LogFileView view = Show(new MockLogService(totalLines: 1_000_000));
            ListBox list = view.FindControl<ListBox>("Lines").ShouldNotBeNull();
            list.ScrollIntoView(500_000);
            list.SelectedIndex = 500_000;
            Dispatcher.UIThread.RunJobs();

            await view.ViewModel.ShouldNotBeNull().OpenAsync("other.log");
            Dispatcher.UIThread.RunJobs();

            VisibleLines(view)[0].ShouldBe("      1 2026-12-28 10:00:00 INFO Sample line 1");
            list.SelectedIndex.ShouldBe(-1);
        }

        private static LogFileView Show(MockLogService logs)
        {
            LogFileView view = new() { ViewModel = new LogFileViewModel(new MockCoreStatus(CoreState.Ready), logs, new LaunchOptions("app.log")) };
            new Window { Content = view, Width = 800, Height = 600 }.Show();
            Dispatcher.UIThread.RunJobs(); // The bindings start once the view is loaded.
            return view;
        }

        private static TextBlock Message(LogFileView view) => view.FindControl<TextBlock>("Message").ShouldNotBeNull();

        // As on the screen, from top to bottom.
        private static string[] VisibleLines(LogFileView view) =>
            [.. view.GetVisualDescendants().OfType<LogLineView>()
                .Where(line => line.IsEffectivelyVisible)
                .Select(line => string.Join(' ', line.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text)))
                .Order(StringComparer.Ordinal)];
    }
}
