using System;
using System.Linq;
using Xunit;

namespace FrontierParser.Core.Tests
{
    public class ChatFilterTests
    {
        private static readonly ChatCategory[] All = (ChatCategory[])Enum.GetValues(typeof(ChatCategory));
        private static readonly string[] NoWords = Array.Empty<string>();

        [Theory]
        [InlineData(ChatCategory.Speech, "João Conceição diz: Até mais: querida.")]
        [InlineData(ChatCategory.Speech, "José d'Ávila Neto grita: Ei!")]
        [InlineData(ChatCategory.Speech, "Ana Sá-Lima sussurra: vem cá")]
        [InlineData(ChatCategory.Speech, "Ana murmura: (( diz: ))")]
        [InlineData(ChatCategory.Me, "* João Araújo tira o chapéu.")]
        [InlineData(ChatCategory.Do, "* A porta está aberta. (( João Araújo ))")]
        [InlineData(ChatCategory.Attempt, "* [SUCESSO] Ana Sá tentou abrir a porta e conseguiu!")]
        [InlineData(ChatCategory.Attempt, "* [FRACASSO] Ana Sá tentou abrir a porta e falhou.")]
        [InlineData(ChatCategory.Ooc, "(( [ABC12345] Ana Sá: já volto ))")]
        [InlineData(ChatCategory.Ooc, "OOC | Jogador: oi")]
        [InlineData(ChatCategory.Pm, "((PM de Ana Sá (12): oi))")]
        [InlineData(ChatCategory.Pm, "((PM para Ana Sá (12): tudo bem (sim)))")]
        [InlineData(ChatCategory.Announcement, "[Anúncio] Baile hoje")]
        [InlineData(ChatCategory.Announcement, "[Staff] Reinício em 5 minutos")]
        [InlineData(ChatCategory.Announcement, "[Weazel News] Extra!")]
        [InlineData(ChatCategory.Announcement, "[BOATO]: Ana diz: algo")]
        [InlineData(ChatCategory.Announcement, "[Rumor] Ana espalhou: \"algo\"")]
        [InlineData(ChatCategory.Connection, "* Fulano123 entrou no servidor.")]
        [InlineData(ChatCategory.Connection, "* Fulano123 saiu do servidor (Exiting)")]
        [InlineData(ChatCategory.Other, "Sincronização do clima: desativada")]
        [InlineData(ChatCategory.Other, "[PM] Este jogador bloqueou PMs!")]
        public void Classifies(ChatCategory expected, string text)
        {
            Assert.Equal(expected, ChatFilter.Classify(text));
            Assert.Equal(expected, ChatFilter.Classify("[03:16:13] " + text));
        }

        private const string Chat = "[10:00:00] Ana Sá diz: Olá\n\n[10:00:01] * Ana Sá acena.\r\n[10:00:02] (( [A1] Zé: brb ))";

        [Fact]
        public void KeepsOnlyEnabledCategories() => Assert.Equal(
            "[10:00:00] Ana Sá diz: Olá" + Environment.NewLine + "[10:00:01] * Ana Sá acena.",
            ChatFilter.Apply(Chat, new[] { ChatCategory.Speech, ChatCategory.Me }, NoWords, false));

        [Fact]
        public void CombinesWordsWithCategories()
        {
            string[] words = ChatFilter.ParseWords(" ana sá \n\nbrb");
            Assert.Equal(new[] { "ana sá", "brb" }, words);
            Assert.Equal("* Ana Sá acena." + Environment.NewLine + "(( [A1] Zé: brb ))",
                ChatFilter.Apply(Chat, All.Except(new[] { ChatCategory.Speech }).ToArray(), words, true));
        }

        [Fact]
        public void WordsDoNotMatchTheTimestamp() =>
            Assert.Equal("", ChatFilter.Apply(Chat, All, new[] { "10:00" }, false));

        [Fact]
        public void RemovesTimestampsOnlyAtLineStart() => Assert.Equal(
            "A diz: cheguei [10:00:00] ontem\r\nB diz: ok",
            ChatText.RemoveTimestamps("[11:00:00] A diz: cheguei [10:00:00] ontem\r\n[11:00:01] B diz: ok"));
    }
}
