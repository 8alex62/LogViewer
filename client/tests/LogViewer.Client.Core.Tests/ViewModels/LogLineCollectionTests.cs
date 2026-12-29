namespace LogViewer.Client.Core.Tests.ViewModels
{
    using System.Collections;
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Tests.Services;
    using LogViewer.Client.Core.ViewModels;

    public class LogLineCollectionTests
    {
        private readonly List<LogServiceError?> pagesRead = [];

        [Fact]
        public void ALineIsEmptyUntilItsPageArrives()
        {
            TaskCompletionSource answer = new();
            FakeLogService logs = new(totalLines: 3) { Delay = answer.Task };

            LogLineViewModel line = this.Open(logs, 3)[1];
            line.Number.ShouldBe("2");
            line.Text.ShouldBeEmpty();

            answer.SetResult();
            line.Text.ShouldBe("line 1");
        }

        [Fact]
        public void ReadsOnlyThePageOfTheLineOnce()
        {
            FakeLogService logs = new(totalLines: 1_000_000);
            LogLineCollection lines = this.Open(logs, 1_000_000);

            lines.Count.ShouldBe(1_000_000);
            lines[250].Text.ShouldBe("line 250");
            lines[299].ShouldBeSameAs(lines[299]);

            logs.Requests.ShouldBe([(200, 100)]);
        }

        [Fact]
        public void TheLastPageStopsAtTheEndOfTheFile()
        {
            FakeLogService logs = new(totalLines: 250);

            this.Open(logs, 250)[249].Text.ShouldBe("line 249");

            logs.Requests.ShouldBe([(200, 50)]);
        }

        [Fact]
        public void ReadsTheRestOfAPageThatTheCoreCuts()
        {
            FakeLogService logs = new(totalLines: 100) { MaxLines = 40 };

            this.Open(logs, 100)[99].Text.ShouldBe("line 99");

            logs.Requests.ShouldBe([(0, 100), (40, 60), (80, 20)]);
        }

        [Fact]
        public void KeepsOnlyTheLastPagesUsed()
        {
            FakeLogService logs = new(totalLines: 10_000);
            LogLineCollection lines = this.Open(logs, 10_000);
            for (int page = 0; page < LogLineCollection.MaxPages; page++)
            {
                _ = lines[page * LogLineCollection.PageSize];
            }

            _ = lines[0]; // The second page becomes the oldest one.
            _ = lines[LogLineCollection.MaxPages * LogLineCollection.PageSize];
            logs.Requests.Clear();

            _ = lines[0];
            logs.Requests.ShouldBeEmpty();
            _ = lines[LogLineCollection.PageSize];
            logs.Requests.ShouldBe([(100, 100)]);
        }

        [Fact]
        public void AsksAgainForAPageThatCouldNotBeRead()
        {
            FakeLogService logs = new(totalLines: 10) { Error = LogServiceError.Unknown };
            LogLineCollection lines = this.Open(logs, 10);

            lines[0].Text.ShouldBeEmpty();
            logs.Error = null;
            lines[0].Text.ShouldBe("line 0");

            this.pagesRead.ShouldBe([LogServiceError.Unknown, null]);
        }

        [Fact]
        public void FindsALineWithoutReadingTheFile()
        {
            FakeLogService logs = new(totalLines: 1_000);
            LogLineCollection lines = this.Open(logs, 1_000);
            LogLineViewModel line = lines[500];
            logs.Requests.Clear();

            ((IList)lines).IndexOf(line).ShouldBe(500);
            ((IList)lines).IndexOf(null).ShouldBe(-1);
            Should.Throw<NotSupportedException>(() => ((IEnumerable<LogLineViewModel>)lines).GetEnumerator());
            logs.Requests.ShouldBeEmpty();
        }

        [Fact]
        public void OnlyGivesTheLinesInMemoryToAvalonia()
        {
            FakeLogService logs = new(totalLines: 1000);
            LogLineCollection lines = this.Open(logs, totalLines: 1000);
            _ = lines[500];

            // Not Cast: it would use the typed enumerator, which is refused.
            List<long> given = [];
            foreach (object line in (IEnumerable)lines)
            {
                given.Add(((LogLineViewModel)line).Index);
            }

            given.ShouldBe(Enumerable.Range(500, 100).Select(index => (long)index));
            logs.Requests.ShouldBe([(500, 100)]);
        }

        private LogLineCollection Open(FakeLogService logs, long totalLines) =>
            new(logs, new LogFile("7"), totalLines, this.pagesRead.Add);
    }
}
