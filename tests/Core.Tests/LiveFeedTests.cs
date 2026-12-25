using System;
using System.IO;
using System.Linq;
using Xunit;
using static FrontierParser.Core.Tests.TempFolder;

namespace FrontierParser.Core.Tests
{
    public sealed class LiveFeedTests : IDisposable
    {
        private readonly TempFolder _folder = new TempFolder();

        public void Dispose() => _folder.Dispose();

        [Fact]
        public void FollowsTheCurrentSessionAndSwitchesWhenTheNextOneHasChat()
        {
            string first = _folder.Log("2026-12-25T100000", Net(Frontier), Chat("[10:00:00] A diz: um"));
            var feed = new LiveFeed(_folder.Logs, LogLocator.LatestWithChat(_folder.Logs));

            File.AppendAllText(first, Chat("[10:00:01] A diz: dois") + "\r\n");
            var (replaced, lines) = feed.Refresh();
            Assert.False(replaced);
            Assert.Equal("A diz: dois", Assert.Single(lines).Text);

            string second = _folder.Log("2026-12-25T110000", Net(Frontier));
            (replaced, lines) = feed.Refresh();
            Assert.False(replaced);
            Assert.Empty(lines);
            Assert.Equal(first, feed.Current!.Path);

            File.AppendAllText(second, Chat("[11:00:00] A diz: três") + "\r\n");
            (replaced, lines) = feed.Refresh();
            Assert.True(replaced);
            Assert.Equal("A diz: três", lines.Single().Text);

            // Log recriado com menos conteúdo.
            _folder.Log("2026-12-25T110000", Chat("[12:00:00] B diz: x"));
            (replaced, lines) = feed.Refresh();
            Assert.True(replaced);
            Assert.Equal("B diz: x", lines.Single().Text);
        }

        [Fact]
        public void StartsEmptyAndWaitsForChat()
        {
            var feed = new LiveFeed(_folder.Logs, null);
            Assert.Empty(feed.Refresh().Lines);
            _folder.Log("2026-12-25T100000", Net(Frontier), Chat("[10:00:00] A diz: um"));
            Assert.True(feed.Refresh().Replaced);
        }
    }
}
