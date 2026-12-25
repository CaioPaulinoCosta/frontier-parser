using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FrontierParser.Core
{
    /// <summary>Uma mensagem do chat: horário "HH:mm:ss" e texto sem o horário.</summary>
    public sealed class ChatLine
    {
        public ChatLine(string time, string text)
        {
            Time = time;
            Text = text;
        }

        public string Time { get; }
        public string Text { get; }

        public override string ToString() => $"[{Time}] {Text}";
    }

    public static class ChatText
    {
        private static readonly Regex Timestamp = new Regex(@"^\[\d{1,2}:\d{2}:\d{2}\] ", RegexOptions.Multiline | RegexOptions.CultureInvariant);

        /// <summary>Remove o horário só no início de cada linha; um horário escrito na mensagem fica.</summary>
        public static string RemoveTimestamps(string text) => Timestamp.Replace(text, string.Empty);

        public static string Join(IEnumerable<ChatLine> lines, bool removeTimestamps) =>
            string.Join(Environment.NewLine, lines.Select(line => removeTimestamps ? line.Text : line.ToString()));

        public static string[] SplitLines(string text) =>
            text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);

        public static int CountLines(string text) => string.IsNullOrEmpty(text) ? 0 : SplitLines(text).Length;
    }
}
