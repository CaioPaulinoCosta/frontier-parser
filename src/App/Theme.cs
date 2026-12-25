using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ControlzEx.Theming;
using FrontierParser.Core;
using Microsoft.Win32;

namespace FrontierParser.App
{
    /// <summary>
    /// Cores da interface: poucos tons de quase-preto e um só destaque. O modo claro usa tons de papel.
    /// A cor escolhida nas configurações troca apenas o destaque.
    /// </summary>
    internal static class Theme
    {
        private static readonly Color Gold = Parse("#C0A67F");
        private static readonly Color GoldOnPaper = Parse("#86673A");

        private static readonly Dictionary<string, string> Dark = new Dictionary<string, string>
        {
            ["Background"] = "#080706",
            ["Panel"] = "#12100E",
            ["Raised"] = "#1C1916",
            ["Field"] = "#211E1A",
            ["Hover"] = "#2A2621",
            ["Line"] = "#26221D",
            ["LineStrong"] = "#3D372F",
            ["Text"] = "#ECE8E1",
            ["Text2"] = "#B8B1A6",
            ["Text3"] = "#969085",
            ["Success"] = "#8FB167",
            ["Danger"] = "#EC7383"
        };

        private static readonly Dictionary<string, string> Light = new Dictionary<string, string>
        {
            ["Background"] = "#FBF8F2",
            ["Panel"] = "#F1EBDF",
            ["Raised"] = "#FBF8F2",
            ["Field"] = "#E3DACA",
            ["Hover"] = "#D8CDB9",
            ["Line"] = "#DDD3C1",
            ["LineStrong"] = "#BDAF98",
            ["Text"] = "#1F1A15",
            ["Text2"] = "#4F473D",
            ["Text3"] = "#6B6155",
            ["Success"] = "#4C6B27",
            ["Danger"] = "#B02A3C"
        };

        private static ProgramSettings? _current;

        /// <summary>Cores oferecidas nas configurações, com a padrão em primeiro lugar.</summary>
        public static string[] ColorSchemes => new[] { ProgramSettings.DefaultColorScheme }
            .Concat(ThemeManager.Current.Themes.Where(theme => !theme.IsRuntimeGenerated).Select(theme => theme.ColorScheme).Distinct().OrderBy(name => name))
            .ToArray();

        public static void Apply(ProgramSettings settings)
        {
            if (_current == null) SystemEvents.UserPreferenceChanged += SystemPreferenceChanged;
            _current = settings;

            bool dark = settings.FollowSystemMode ? !WindowsThemeHelper.AppsUseLightTheme() : settings.DarkMode;
            Color accent = GetAccent(settings, dark);

            // Base dos controles que ainda vêm do MahApps (moldura da janela, campo numérico).
            ThemeManager.Current.ThemeSyncMode = ThemeSyncMode.DoNotSync;
            Application app = Application.Current;
            ThemeManager.Current.ChangeTheme(app, RuntimeThemeGenerator.Current.GenerateRuntimeTheme(
                dark ? ThemeManager.BaseColorDark : ThemeManager.BaseColorLight, accent)!);

            ResourceDictionary resources = app.Resources;
            Dictionary<string, string> palette = dark ? Dark : Light;
            foreach (KeyValuePair<string, string> color in palette) resources["Frontier." + color.Key] = Solid(Parse(color.Value));

            resources["Frontier.Accent"] = Solid(accent);
            resources["Frontier.AccentHover"] = Solid(Mix(accent, dark ? Colors.White : Colors.Black, 0.2));
            resources["Frontier.OnAccent"] = Solid(Luminance(accent) > 0.3 ? Parse("#141210") : Colors.White);
            resources["Frontier.Window"] = dark ? Textured(palette["Panel"], 0.6) : resources["Frontier.Panel"];
            resources["Frontier.Notice"] = dark ? Textured(palette["Raised"], 0.6) : resources["Frontier.Raised"];

            resources["MahApps.Brushes.ThemeBackground"] = resources["Frontier.Panel"];
            resources["MahApps.Brushes.ThemeForeground"] = resources["Frontier.Text"];
            resources["MahApps.Brushes.Text"] = resources["Frontier.Text"];
        }

        private static void SystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General && e.Category != UserPreferenceCategory.Color) return;

            Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_current != null && (_current.FollowSystemColor || _current.FollowSystemMode)) Apply(_current);
            }));
        }

        private static Color GetAccent(ProgramSettings settings, bool dark)
        {
            Color? chosen = settings.FollowSystemColor
                ? WindowsThemeHelper.GetWindowsAccentColor()
                : ThemeManager.Current.Themes.FirstOrDefault(theme => !theme.IsRuntimeGenerated && theme.ColorScheme == settings.ColorScheme)?.PrimaryAccentColor;
            return chosen ?? (dark ? Gold : GoldOnPaper);
        }

        /// <summary>A textura dos menus do jogo, coberta pela cor da superfície.</summary>
        private static Brush Textured(string surface, double cover)
        {
            var area = new Rect(0, 0, 515, 773);
            var texture = new BitmapImage(new Uri("pack://application:,,,/Assets/Textura.png"));
            var drawing = new DrawingGroup();
            drawing.Children.Add(new ImageDrawing(texture, area));
            drawing.Children.Add(new GeometryDrawing(new SolidColorBrush(Parse(surface)) { Opacity = cover }, null, new RectangleGeometry(area)));

            var brush = new DrawingBrush(drawing) { Stretch = Stretch.UniformToFill };
            brush.Freeze();
            return brush;
        }

        private static Brush Solid(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static Color Parse(string color) => (Color)ColorConverter.ConvertFromString(color);

        private static Color Mix(Color color, Color other, double amount)
        {
            byte Channel(byte from, byte to) => (byte)Math.Round(from + (to - from) * amount);
            return Color.FromRgb(Channel(color.R, other.R), Channel(color.G, other.G), Channel(color.B, other.B));
        }

        // Luminância relativa da WCAG.
        private static double Luminance(Color color)
        {
            double Channel(byte value)
            {
                double part = value / 255.0;
                return part <= 0.03928 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
        }
    }
}
