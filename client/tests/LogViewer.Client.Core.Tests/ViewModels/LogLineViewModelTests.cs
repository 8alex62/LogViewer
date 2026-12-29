namespace LogViewer.Client.Core.Tests.ViewModels
{
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.ViewModels;

    public class LogLineViewModelTests
    {
        [Theory]
        [InlineData(0, "   1")]
        [InlineData(999, "1000")]
        public void NumbersStartAtOneAndAreAligned(long index, string number) =>
            new LogLineViewModel(index, numberWidth: 4).Number.ShouldBe(number);

        // A view would hide what follows a lone \r.
        [Theory]
        [InlineData("a\rb", "a␍b")]
        [InlineData("\u001b[31mred", "␛[31mred")]
        [InlineData("a\u0085b\u2028c\u2029d\u007f", "a␤b␤c␤d␡")]
        [InlineData("tab\té 🚀", "tab\té 🚀")]
        public void ControlCharactersAreVisible(string text, string shown)
        {
            LogLineViewModel line = new(index: 0, numberWidth: 1);

            line.Load(new LogLine(0, text, IsTruncated: false));

            line.Text.ShouldBe(shown);
        }

        [Fact]
        public void TellsWhenTheEndOfTheLineIsMissing()
        {
            LogLineViewModel line = new(index: 0, numberWidth: 1);

            line.Load(new LogLine(0, "start", IsTruncated: true));

            line.Text.ShouldStartWith("start…");
            line.Text.ShouldContain("line too long");
        }
    }
}
