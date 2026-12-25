using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace FrontierParser.Core
{
    /// <summary>Preferências do usuário, gravadas em %LOCALAPPDATA%\Frontier1899Parser\settings.json.</summary>
    public sealed class Settings
    {
        public const int MinInterval = 1;
        public const int MaxInterval = 60;

        public static readonly string DefaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Frontier1899Parser", "settings.json");

        // 1: tema "Frontier" (programa 1.1).
        private const int CurrentFormat = 1;

        /// <summary>Formato do arquivo. Ausente (0) nos gravados pela versão 1.0.</summary>
        public int Format { get; set; }

        // Janela principal
        public bool FirstStart { get; set; } = true;
        public string RedMDirectory { get; set; } = "";
        public bool RemoveTimestamps { get; set; }
        public bool LivePreview { get; set; }
        public bool CheckForUpdatesAutomatically { get; set; }

        public BackupSettings Backup { get; set; } = new BackupSettings();
        public FilterSettings Filter { get; set; } = new FilterSettings();
        public ProgramSettings Program { get; set; } = new ProgramSettings();

        public static Settings Load(string path)
        {
            try
            {
                if (File.Exists(path))
                    return (JsonConvert.DeserializeObject<Settings>(File.ReadAllText(path)) ?? new Settings()).Normalize();
            }
            catch (Exception exception) when (exception is JsonException || exception is IOException || exception is UnauthorizedAccessException)
            {
                // Arquivo corrompido ou inacessível: volta ao padrão em vez de impedir a abertura.
            }

            return new Settings();
        }

        public void Save(string path)
        {
            Format = CurrentFormat;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AtomicFile.Write(path, JsonConvert.SerializeObject(this, Formatting.Indented));
        }

        private Settings Normalize()
        {
            RedMDirectory ??= "";
            Backup ??= new BackupSettings();
            Filter ??= new FilterSettings();
            Program ??= new ProgramSettings();
            Backup.Directory ??= "";
            Backup.IntervalMinutes = Clamp(Backup.IntervalMinutes);
            Filter.Words ??= "";
            Filter.Disabled ??= new HashSet<ChatCategory>();
            Program.UpdateTimeoutSeconds = Clamp(Program.UpdateTimeoutSeconds);
            Program.ColorScheme ??= ProgramSettings.DefaultColorScheme;

            if (Format < 1)
            {
                // A 1.0 não tinha o tema "Frontier": passa para as cores padrão uma única vez.
                var defaults = new ProgramSettings();
                Program.ColorScheme = defaults.ColorScheme;
                Program.FollowSystemColor = defaults.FollowSystemColor;
                Program.FollowSystemMode = defaults.FollowSystemMode;
            }

            return this;
        }

        private static int Clamp(int value) => Math.Min(MaxInterval, Math.Max(MinInterval, value));
    }

    public sealed class BackupSettings
    {
        public string Directory { get; set; } = "";
        public bool OnGameClose { get; set; }
        public bool OnInterval { get; set; }
        public int IntervalMinutes { get; set; } = 10;
        public bool RemoveTimestamps { get; set; }
        public bool SuppressNotifications { get; set; }
        public bool WarnWhenChatNotRecorded { get; set; }
        public bool AlwaysCloseToTray { get; set; }
        public bool StartWithWindows { get; set; }
    }

    public sealed class FilterSettings
    {
        public HashSet<ChatCategory> Disabled { get; set; } = new HashSet<ChatCategory>();
        public string Words { get; set; } = "";
        public bool RemoveTimestamps { get; set; }
    }

    public sealed class ProgramSettings
    {
        public const string DefaultColorScheme = "Frontier";

        public bool HideDiscord { get; set; }
        public bool HideWebsite { get; set; }
        public bool HideChatlogStudio { get; set; }
        public bool HideReleases { get; set; }
        public bool HideProject { get; set; }

        public bool DisableInformationPopups { get; set; }
        public bool DisableWarningPopups { get; set; }
        public bool DisableErrorPopups { get; set; }

        public int UpdateTimeoutSeconds { get; set; } = 4;
        public bool IgnoreBetaVersions { get; set; } = true;

        public bool FollowSystemColor { get; set; }
        public bool FollowSystemMode { get; set; }
        public string ColorScheme { get; set; } = DefaultColorScheme;
        public bool DarkMode { get; set; } = true;
    }
}
