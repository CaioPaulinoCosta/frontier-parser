using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FrontierParser.Core
{
    public enum ChatCategory
    {
        Speech,
        Me,
        Do,
        Attempt,
        Ooc,
        Pm,
        Announcement,
        Connection,
        Other
    }

    public static class ChatFilter
    {
        // Formatos de ft_chat (server/chat.lua, server/main.lua, client/commands.lua), ft_try, ft_rumors e rsg-core.
        // O primeiro que casar vence: tentativas e entradas também começam com "* ".
        private static readonly KeyValuePair<ChatCategory, Regex>[] Rules =
        {
            Rule(ChatCategory.Ooc, @"^(\(\( \[[^\]]+\] .+?: .*\)\)$|OOC( por proximidade)? \| )"),
            Rule(ChatCategory.Pm, @"^\(\(PM (de|para) .+? \(\d+\): .*\)\)$"),
            Rule(ChatCategory.Attempt, @"^\* \[(SUCESSO|FRACASSO)\] "),
            Rule(ChatCategory.Connection, @"^\* .+ (entrou no servidor\.|saiu do servidor \(.*\))$"),
            Rule(ChatCategory.Do, @"^\* .+ \(\( [^()]+ \)\)$"),
            Rule(ChatCategory.Me, @"^\* \S"),
            Rule(ChatCategory.Speech, @"^[^:\[(*][^:]* (diz|grita|sussurra|murmura): "),
            Rule(ChatCategory.Announcement, @"^(\[(Anúncio|Staff|Weazel News|Rumor)\] |\[BOATO\]: )")
        };

        public static ChatCategory Classify(string line)
        {
            string text = ChatText.RemoveTimestamps(line);
            foreach (KeyValuePair<ChatCategory, Regex> rule in Rules)
                if (rule.Value.IsMatch(text)) return rule.Key;

            return ChatCategory.Other;
        }

        /// <param name="words">Uma palavra, frase ou nome por item; vazio não restringe.</param>
        public static string Apply(string chat, ICollection<ChatCategory> enabled, IReadOnlyCollection<string> words, bool removeTimestamps)
        {
            IEnumerable<string> lines = ChatText.SplitLines(chat)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Where(line => enabled.Contains(Classify(line)))
                .Where(line => words.Count == 0 || ContainsAny(ChatText.RemoveTimestamps(line), words));

            string result = string.Join(Environment.NewLine, lines);
            return removeTimestamps ? ChatText.RemoveTimestamps(result) : result;
        }

        public static string[] ParseWords(string text) =>
            ChatText.SplitLines(text).Select(word => word.Trim()).Where(word => word.Length > 0).ToArray();

        private static bool ContainsAny(string line, IEnumerable<string> words) =>
            words.Any(word => line.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0);

        private static KeyValuePair<ChatCategory, Regex> Rule(ChatCategory category, string pattern) =>
            new KeyValuePair<ChatCategory, Regex>(category, new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant));
    }
}
