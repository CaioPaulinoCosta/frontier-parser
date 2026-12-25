using System.Windows;
using ControlzEx.Theming;
using FrontierParser.Core;

namespace FrontierParser.App
{
    internal static class Theme
    {
        public static void Apply(ProgramSettings settings)
        {
            ThemeManager manager = ThemeManager.Current;
            manager.ThemeSyncMode = ThemeSyncMode.DoNotSync;

            string baseColor = settings.DarkMode ? ThemeManager.BaseColorDark : ThemeManager.BaseColorLight;
            if (manager.ChangeTheme(Application.Current, baseColor, settings.ColorScheme) == null)
                manager.ChangeTheme(Application.Current, baseColor, ProgramSettings.DefaultColorScheme);

            ThemeSyncMode mode = ThemeSyncMode.DoNotSync;
            if (settings.FollowSystemColor) mode |= ThemeSyncMode.SyncWithAccent;
            if (settings.FollowSystemMode) mode |= ThemeSyncMode.SyncWithAppMode;
            if (mode == ThemeSyncMode.DoNotSync) return;

            manager.ThemeSyncMode = mode;
            manager.SyncTheme();
        }
    }
}
