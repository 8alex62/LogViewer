namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia.Controls;
    using Avalonia.Controls.Primitives;
    using Avalonia.Headless;
    using Avalonia.Headless.XUnit;
    using Avalonia.Input;
    using Avalonia.Threading;
    using Avalonia.VisualTree;
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;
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

        [AvaloniaTheory]
        [InlineData(false)]
        [InlineData(true)]
        public void AFarJumpKeepsTheHorizontalScroll(bool keyboard)
        {
            LogFileView view = Show(new MockLogService(totalLines: 1_000_000), width: 300); // Too narrow for the lines.
            IScrollable scroll = ScrollTo(view, x: 50);

            if (keyboard)
            {
                view.FocusLines();
                TopLevel.GetTopLevel(view).ShouldNotBeNull().KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            }
            else
            {
                scroll.Offset = scroll.Offset.WithY(1_000_000);
            }

            Dispatcher.UIThread.RunJobs();
            scroll.Offset.Y.ShouldBeGreaterThanOrEqualTo(1_000_000);
            scroll.Offset.X.ShouldBe(50);
        }

        [AvaloniaFact]
        public void KeepsTheHorizontalScrollWhileTheLinesAreLoading()
        {
            SlowLogService logs = new();
            LogFileView view = Show(logs, width: 300);
            IScrollable scroll = ScrollTo(view, x: 50);

            logs.Hold();
            scroll.Offset = scroll.Offset.WithY(1_000_000);
            Dispatcher.UIThread.RunJobs();
            VisibleLines(view).ShouldAllBe(line => !line.Contains("Sample"), "They are still empty.");
            scroll.Offset.X.ShouldBe(50);

            logs.Release();
            Dispatcher.UIThread.RunJobs();
            VisibleLines(view).ShouldAllBe(line => line.Contains("Sample"));
            scroll.Offset.X.ShouldBe(50);
        }

        [AvaloniaFact]
        public void DoesNotScrollHorizontallyWhenTheLinesFit()
        {
            LogFileView view = Show(new MockLogService(totalLines: 1_000), width: 1_600);
            IScrollable scroll = view.FindControl<ListBox>("Lines").ShouldNotBeNull().Scroll.ShouldNotBeNull();
            Window window = TopLevel.GetTopLevel(view).ShouldBeOfType<Window>();

            window.Width = 1_000;
            Dispatcher.UIThread.RunJobs();

            scroll.Viewport.Width.ShouldBe(1_000);
            scroll.Extent.Width.ShouldBe(1_000, "The width of the window is not the one of the lines.");
        }

        private static LogFileView Show(ILogService logs, double width = 800)
        {
            LogFileViewModel file = new(logs, "app.log");
            _ = file.OpenAsync(); // The mock answers at once.
            LogFileView view = new() { ViewModel = file };
            new Window { Content = view, Width = width, Height = 600 }.Show();
            Dispatcher.UIThread.RunJobs(); // The bindings start once the view is loaded.
            return view;
        }

        private static IScrollable ScrollTo(LogFileView view, double x)
        {
            IScrollable scroll = view.FindControl<ListBox>("Lines").ShouldNotBeNull().Scroll.ShouldNotBeNull();
            scroll.Offset = scroll.Offset.WithX(x);
            Dispatcher.UIThread.RunJobs();
            scroll.Offset.X.ShouldBe(x);
            return scroll;
        }

        private static TextBlock Message(LogFileView view) => view.FindControl<TextBlock>("Message").ShouldNotBeNull();

        // As on the screen, from top to bottom.
        private static string[] VisibleLines(LogFileView view) =>
            [.. view.GetVisualDescendants().OfType<LogLineView>()
                .Where(line => line.IsEffectivelyVisible)
                .Select(line => string.Join(' ', line.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text)))
                .Order(StringComparer.Ordinal)];

        // Gives no line while it is held.
        private sealed class SlowLogService : ILogService
        {
            private readonly MockLogService logs = new(totalLines: 1_000_000);
            private TaskCompletionSource answer = new();

            public SlowLogService() => this.Release();

            public void Hold() => this.answer = new TaskCompletionSource();

            public void Release() => this.answer.SetResult();

            public Task<LogFile> OpenFileAsync(string path) => this.logs.OpenFileAsync(path);

            public async Task<LogPage> GetLinesAsync(LogFile file, long start, int count)
            {
                await this.answer.Task;
                return await this.logs.GetLinesAsync(file, start, count);
            }

            public Task CloseFileAsync(LogFile file) => this.logs.CloseFileAsync(file);
        }
    }
}
