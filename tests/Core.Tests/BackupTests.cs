using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using static FrontierParser.Core.Tests.TempFolder;

namespace FrontierParser.Core.Tests
{
    public sealed class BackupTests : IDisposable
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 25, 12, 0, 0);

        private readonly TempFolder _folder = new TempFolder();
        private readonly BackupSettings _settings;
        private readonly BackupService _service;
        private readonly List<BackupEventArgs> _events = new List<BackupEventArgs>();

        public BackupTests()
        {
            _settings = new BackupSettings { Directory = Path.Combine(_folder.Root, "backup"), OnGameClose = true };
            _service = new BackupService(() => (_folder.Root, _settings));
            _service.GameClosed += (sender, e) => _events.Add(e);
        }

        public void Dispose()
        {
            _service.Dispose();
            _folder.Dispose();
        }

        private string[] Files() => Directory.Exists(_settings.Directory)
            ? Directory.GetFiles(_settings.Directory, "*", SearchOption.AllDirectories)
            : Array.Empty<string>();

        [Fact]
        public void NamesTheFileAfterTheSessionStart() => Assert.Equal(
            @"C:\b\2026\03-março\2026-03-05_03-14-40.txt",
            BackupStore.PathFor(@"C:\b", new DateTime(2026, 3, 5, 3, 14, 40)));

        [Fact]
        public void SavesTheClosedSessionEvenIfTheGameWasReopened()
        {
            _folder.Log("2026-12-25T100000", Net(Frontier), Chat("[10:00:00] A diz: um"));
            _service.Tick(true, Now);
            Assert.Empty(Files());

            _folder.Log("2026-12-25T120000", Begin("Fri Dec 25 12:00:00 2026"));
            _service.Tick(false, Now.AddMinutes(1));

            Assert.Equal(BackupOutcome.Saved, Assert.Single(_events).Outcome);
            Assert.Equal("[10:00:00] A diz: um", File.ReadAllText(Assert.Single(Files())));

            _service.Tick(false, Now.AddMinutes(2));
            Assert.Single(_events);
        }

        [Fact]
        public void SavesOnIntervalAndGrowsTheSameFile()
        {
            _settings.OnInterval = true;
            _settings.IntervalMinutes = 1;
            _folder.Log("2026-12-25T100000", Net(Frontier), Chat("[10:00:00] A diz: um"));

            _service.Tick(true, Now);
            _service.Tick(true, Now.AddSeconds(50));
            Assert.Empty(Files());

            _service.Tick(true, Now.AddSeconds(60));
            Assert.Single(Files());

            _folder.Log("2026-12-25T100000", Net(Frontier), Chat("[10:00:00] A diz: um"), Chat("[10:00:05] A diz: dois"));
            _service.Tick(false, Now.AddSeconds(70));
            Assert.Equal(2, File.ReadAllLines(Assert.Single(Files())).Length);
            Assert.Single(_events);
        }

        [Fact]
        public void WarnsOnlyWhenTheFrontierChatWasNotRecorded()
        {
            _folder.Log("2026-12-25T100000", Net(OtherServer), Chat("A says: hi"));
            _service.Tick(true, Now);
            _service.Tick(false, Now);
            Assert.Empty(_events);

            _folder.Log("2026-12-25T110000", Net(Frontier));
            _service.Tick(true, Now);
            _service.Tick(false, Now);
            Assert.Equal(BackupOutcome.ChatNotRecorded, Assert.Single(_events).Outcome);
        }

        [Fact]
        public void DoesNothingWhenDisabled()
        {
            _settings.OnGameClose = false;
            _folder.Log("2026-12-25T100000", Net(Frontier), Chat("[10:00:00] A diz: um"));
            _service.Tick(true, Now);
            _service.Tick(false, Now);
            Assert.Empty(Files());
        }

        [Fact]
        public void NeverReplacesABackupWithASmallerOne()
        {
            string path = BackupStore.Save(_settings.Directory, Now, "texto completo");
            BackupStore.Save(_settings.Directory, Now, "texto");
            Assert.Equal("texto completo", File.ReadAllText(path));
        }

        [Fact]
        public void MovesOnlyItsOwnFilesAndKeepsConflicts()
        {
            string destination = Path.Combine(_folder.Root, "novo");
            BackupStore.Save(_settings.Directory, Now, "mover");
            string conflict = BackupStore.Save(_settings.Directory, Now.AddDays(1), "origem");
            BackupStore.Save(destination, Now.AddDays(1), "destino");
            string mine = Path.Combine(_settings.Directory, "2026", "12-dezembro", "anotações.txt");
            File.WriteAllText(mine, "do usuário");

            Assert.Equal((1, 1), BackupStore.Move(_settings.Directory, destination));
            Assert.True(File.Exists(mine));
            Assert.Equal("origem", File.ReadAllText(conflict));
            Assert.Equal("destino", File.ReadAllText(BackupStore.PathFor(destination, Now.AddDays(1))));
            Assert.Equal("mover", File.ReadAllText(BackupStore.PathFor(destination, Now)));
        }
    }

    public sealed class SettingsAndUpdateTests : IDisposable
    {
        private readonly TempFolder _folder = new TempFolder();

        public void Dispose() => _folder.Dispose();

        [Fact]
        public void SettingsSurviveARoundTrip()
        {
            string path = Path.Combine(_folder.Root, "nova", "settings.json");
            var settings = new Settings { RedMDirectory = @"C:\RedM" };
            settings.Filter.Disabled.Add(ChatCategory.Ooc);
            settings.Save(path);
            settings.Backup.IntervalMinutes = 25;
            settings.Save(path);

            Settings loaded = Settings.Load(path);
            Assert.Equal(@"C:\RedM", loaded.RedMDirectory);
            Assert.Equal(25, loaded.Backup.IntervalMinutes);
            Assert.Equal(ChatCategory.Ooc, Assert.Single(loaded.Filter.Disabled));
        }

        [Fact]
        public void SettingsFromVersion10GetTheDefaultThemeOnce()
        {
            string path = Path.Combine(_folder.Root, "settings.json");
            File.WriteAllText(path, "{\"RedMDirectory\":\"X\",\"Program\":{\"FollowSystemColor\":true,\"FollowSystemMode\":true,\"ColorScheme\":\"Brown\",\"HideProject\":true}}");

            Settings settings = Settings.Load(path);
            Assert.Equal(ProgramSettings.DefaultColorScheme, settings.Program.ColorScheme);
            Assert.False(settings.Program.FollowSystemColor);
            Assert.False(settings.Program.FollowSystemMode);
            Assert.True(settings.Program.HideProject);
            Assert.Equal("X", settings.RedMDirectory);

            // Depois disso, a escolha do usuário vale.
            settings.Program.ColorScheme = "Blue";
            settings.Program.FollowSystemColor = true;
            settings.Save(path);
            Assert.Equal("Blue", Settings.Load(path).Program.ColorScheme);
            Assert.True(Settings.Load(path).Program.FollowSystemColor);
        }

        [Theory]
        [InlineData("{ quebrado")]
        [InlineData("")]
        [InlineData("{\"Backup\":null,\"Program\":{\"UpdateTimeoutSeconds\":9999}}")]
        public void DamagedSettingsFallBackToValidValues(string json)
        {
            string path = Path.Combine(_folder.Root, "settings.json");
            File.WriteAllText(path, json);
            Settings loaded = Settings.Load(path);
            Assert.Equal(10, loaded.Backup.IntervalMinutes);
            Assert.InRange(loaded.Program.UpdateTimeoutSeconds, Settings.MinInterval, Settings.MaxInterval);
        }

        private const string Releases = @"[
            {""tag_name"":""v1.9.0"",""prerelease"":false},
            {""tag_name"":""v1.11.0"",""prerelease"":true},
            {""tag_name"":""v2.0.0"",""prerelease"":false,""draft"":true},
            {""tag_name"":""nightly"",""prerelease"":false},
            {""tag_name"":""v1.10"",""prerelease"":false}]";

        [Fact]
        public void PicksTheHighestVersion()
        {
            Assert.Equal("v1.10", UpdateChecker.SelectLatest(Releases, true)!.Tag);
            Assert.Equal("v1.11.0", UpdateChecker.SelectLatest(Releases, false)!.Tag);
            Assert.Null(UpdateChecker.SelectLatest("[]", true));
        }

        [Theory]
        [InlineData("1.9.0", true)]
        [InlineData("1.10.0", false)]
        [InlineData("1.10.0.0", false)]
        [InlineData("1.11.0", false)]
        public void ComparesAsVersionNotText(string installed, bool newer) =>
            Assert.Equal(newer, UpdateChecker.IsNewer(UpdateChecker.SelectLatest(Releases, true)!, Version.Parse(installed)));
    }
}
