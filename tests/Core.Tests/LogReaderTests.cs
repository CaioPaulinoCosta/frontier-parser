using System;
using System.IO;
using System.Linq;
using Xunit;
using static FrontierParser.Core.Tests.TempFolder;

namespace FrontierParser.Core.Tests
{
    public sealed class LogReaderTests : IDisposable
    {
        private readonly TempFolder _folder = new TempFolder();

        public void Dispose() => _folder.Dispose();

        private string[] Read(params string[] lines)
        {
            var reader = new LogReader(_folder.Log("2026-12-25T061440", lines));
            reader.ReadNew();
            return reader.Lines.Select(line => line.ToString()).ToArray();
        }

        [Fact]
        public void ReadsChatAndIgnoresTheRestOfTheLog() => Assert.Equal(
            new[] { "[03:16:13] * João Conceição entrou no servidor.", "[03:21:19] Ana Sá diz: Até mais, querida." },
            Read(
                Begin("Fri Dec 25 06:14:40 2026"),
                Net(Frontier),
                Net("Creating script environments for ft_chat"),
                Chat("[03:16:13] * João Conceição entrou no servidor."),
                "[     94297] [b1491_GTAProce]             MainThrd/ Connecting to mumble, setting targets.",
                Chat("[03:21:19] Ana Sá diz: Até mais, querida.")));

        [Theory]
        [InlineData("[10:00:00] A diz: < /span> oi")]
        [InlineData("[10:00:00] A diz: x;\">y</span> z")]
        [InlineData("[10:00:00] A diz: eu <3 você & \"aspas\"")]
        public void KeepsWhatThePlayerTyped(string message) =>
            Assert.Equal(new[] { message }, Read(Net(Frontier), Chat(message)));

        [Fact]
        public void IgnoresOtherServers() =>
            Assert.Empty(Read(Net(OtherServer), Chat("Lillith Grey says: hi")));

        [Fact]
        public void SeparatesTwoConnectionsInTheSameLog() => Assert.Equal(
            new[] { "[01:00:00] A diz: um", "[03:00:00] A diz: três" },
            Read(
                Net(Frontier), Chat("[01:00:00] A diz: um"),
                Net(OtherServer), Chat("[02:00:00] A says: dois"),
                Net(Frontier), Chat("[03:00:00] A diz: três")));

        [Fact]
        public void ComputesMissingTimeAcrossMidnight()
        {
            // Início às 23:59:50 no horário local; as mensagens chegam 5 s e 15 s depois.
            DateTime startUtc = new DateTime(2026, 12, 25, 23, 59, 50, DateTimeKind.Local).ToUniversalTime();
            string begin = Begin(startUtc.ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture));

            Assert.Equal(
                new[] { "[23:59:55] A diz: antes", "[00:00:05] A diz: depois" },
                Read(begin, Net(Frontier), Chat("A diz: antes", 5578), Chat("A diz: depois", 15578)));
        }

        [Theory]
        [InlineData("Fri Dec 25 06:14:40 2026", 25)]
        [InlineData("Sat Dec  5 06:14:40 2026", 5)]
        public void ReadsSessionStartAsUtc(string date, int day)
        {
            var reader = new LogReader(_folder.Log("2020-01-01T000000", Begin(date)));
            reader.ReadNew();
            Assert.Equal(new DateTime(2026, 12, day, 6, 14, 40, DateTimeKind.Utc).ToLocalTime(), reader.StartedAt);
        }

        [Fact]
        public void ReadsOnlyWhatWasAppendedWhileTheGameKeepsTheFileOpen()
        {
            string path = _folder.Log("2026-12-25T061440", Net(Frontier), Chat("[10:00:00] A diz: um"));
            var reader = new LogReader(path);
            Assert.Single(reader.ReadNew());
            Assert.Empty(reader.ReadNew());

            using (var game = new StreamWriter(new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)))
            {
                string line = Chat("[10:00:01] Zé diz: ação");
                game.Write(line.Substring(0, line.Length - 12));
                game.Flush();
                Assert.Empty(reader.ReadNew());

                game.Write(line.Substring(line.Length - 12) + "\r\n");
                game.Flush();
                Assert.Equal("[10:00:01] Zé diz: ação", Assert.Single(reader.ReadNew()).ToString());
            }

            Assert.Equal(2, reader.Lines.Count);
        }

        [Fact]
        public void PicksTheLatestLogThatHasChat()
        {
            _folder.Log("2026-12-23T100000", Net(Frontier), Chat("[10:00:00] A diz: antigo"));
            string expected = _folder.Log("2026-12-24T100000", Net(Frontier), Chat("[10:00:00] A diz: recente"));
            _folder.Log("2026-12-25T100000", Net(OtherServer), Chat("A says: other"));
            _folder.Log("2026-12-25T110000", Begin("Fri Dec 25 11:00:00 2026"));

            Assert.Equal(expected, LogLocator.LatestWithChat(_folder.Logs)!.Path);
        }

        [Fact]
        public void AcceptsAnyFolderOfTheInstall()
        {
            Assert.Equal(_folder.Logs, LogLocator.ResolveLogs(_folder.Root));
            Assert.Equal(_folder.Logs, LogLocator.ResolveLogs(_folder.Root + "\\"));
            Assert.Equal(_folder.Logs, LogLocator.ResolveLogs(Path.Combine(_folder.Root, "RedM.app")));
            Assert.Equal(_folder.Logs, LogLocator.ResolveLogs(_folder.Logs));
            Assert.Null(LogLocator.ResolveLogs(Path.GetTempPath()));
            Assert.Null(LogLocator.ResolveLogs(""));
            Assert.Null(LogLocator.ResolveLogs("<|>"));
        }
    }
}
