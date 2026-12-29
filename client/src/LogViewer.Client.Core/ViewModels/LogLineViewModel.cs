namespace LogViewer.Client.Core.ViewModels
{
    using System.Buffers;
    using System.Globalization;
    using LogViewer.Client.Core.Models;
    using ReactiveUI;

    /// <summary>One line of the file, empty until it is loaded.</summary>
    /// <param name="index">Position in the file, from 0.</param>
    /// <param name="numberWidth">Number of characters of the longest line number, to align them.</param>
    public sealed class LogLineViewModel(long index, int numberWidth) : ReactiveObject
    {
        // Some of them end a line for the view, such as a lone \r: the rest of the text would not be shown.
        private static readonly SearchValues<char> ControlCharacters = SearchValues.Create(
            [.. Enumerable.Range(0, 0x20).Select(code => (char)code).Where(code => code != '\t'), '\u007F', '\u0085', '\u2028', '\u2029']);

        private string text = string.Empty;

        /// <summary>Position in the file, from 0.</summary>
        public long Index { get; } = index;

        /// <summary>Number to show, from 1.</summary>
        public string Number { get; } = (index + 1).ToString(CultureInfo.InvariantCulture).PadLeft(numberWidth);

        /// <summary>Text to show, with a symbol in place of each control character but the tab.</summary>
        public string Text
        {
            get => this.text;
            private set => this.RaiseAndSetIfChanged(ref this.text, value);
        }

        public void Load(LogLine line)
        {
            string visible = line.Text.AsSpan().ContainsAny(ControlCharacters) ? string.Concat(line.Text.Select(ToVisible)) : line.Text;
            this.Text = line.IsTruncated ? $"{visible}… [line too long, the end is not shown]" : visible;
        }

        // Unicode has a symbol for each ASCII control character, in the same order from U+2400: ␀, ␁…
        private static char ToVisible(char character) => character switch
        {
            '\t' => character,
            < ' ' => (char)('\u2400' + character),
            '\u007F' => '␡',
            '\u0085' or '\u2028' or '\u2029' => '␤',
            _ => character,
        };
    }
}
