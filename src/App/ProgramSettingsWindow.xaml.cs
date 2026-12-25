using System.ComponentModel;
using System.Linq;
using System.Windows;
using ControlzEx.Theming;
using FrontierParser.Core;

namespace FrontierParser.App
{
    public partial class ProgramSettingsWindow
    {
        private const string SystemScheme = "Windows";

        private string _colorScheme = ProgramSettings.DefaultColorScheme;
        private bool _loading;

        public ProgramSettingsWindow()
        {
            InitializeComponent();
            Show(App.Settings.Program);
        }

        private void Show(ProgramSettings settings)
        {
            _loading = true;
            HideDiscord.IsChecked = settings.HideDiscord;
            HideWebsite.IsChecked = settings.HideWebsite;
            HideChatlogStudio.IsChecked = settings.HideChatlogStudio;
            HideReleases.IsChecked = settings.HideReleases;
            HideProject.IsChecked = settings.HideProject;
            DisableInformation.IsChecked = settings.DisableInformationPopups;
            DisableWarning.IsChecked = settings.DisableWarningPopups;
            DisableError.IsChecked = settings.DisableErrorPopups;
            UpdateTimeout.Value = settings.UpdateTimeoutSeconds;
            IgnoreBeta.IsChecked = settings.IgnoreBetaVersions;
            FollowColor.IsChecked = settings.FollowSystemColor;
            FollowMode.IsChecked = settings.FollowSystemMode;
            DarkMode.IsChecked = settings.DarkMode;
            _colorScheme = settings.ColorScheme;
            RefreshThemeControls();
            _loading = false;
        }

        private ProgramSettings Read() => new ProgramSettings
        {
            HideDiscord = HideDiscord.IsChecked == true,
            HideWebsite = HideWebsite.IsChecked == true,
            HideChatlogStudio = HideChatlogStudio.IsChecked == true,
            HideReleases = HideReleases.IsChecked == true,
            HideProject = HideProject.IsChecked == true,
            DisableInformationPopups = DisableInformation.IsChecked == true,
            DisableWarningPopups = DisableWarning.IsChecked == true,
            DisableErrorPopups = DisableError.IsChecked == true,
            UpdateTimeoutSeconds = (int)(UpdateTimeout.Value ?? new ProgramSettings().UpdateTimeoutSeconds),
            IgnoreBetaVersions = IgnoreBeta.IsChecked == true,
            FollowSystemColor = FollowColor.IsChecked == true,
            FollowSystemMode = FollowMode.IsChecked == true,
            ColorScheme = _colorScheme,
            DarkMode = DarkMode.IsChecked == true
        };

        // Cor e modo só podem ser escolhidos quando não seguem o Windows.
        private void RefreshThemeControls()
        {
            bool followColor = FollowColor.IsChecked == true;
            ColorScheme.IsEnabled = !followColor;
            ColorScheme.ItemsSource = followColor
                ? new[] { SystemScheme }
                : ThemeManager.Current.Themes.Where(theme => !theme.IsRuntimeGenerated).Select(theme => theme.ColorScheme).Distinct().OrderBy(name => name).ToArray();
            ColorScheme.SelectedItem = followColor ? SystemScheme : _colorScheme;
            DarkMode.IsEnabled = FollowMode.IsChecked != true;
        }

        private void Theme_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;

            _loading = true;
            if (ColorScheme.IsEnabled && ColorScheme.SelectedItem is string selected) _colorScheme = selected;
            RefreshThemeControls();
            _loading = false;
            Theme.Apply(Read());
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            Show(new ProgramSettings());
            Theme.Apply(Read());
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            App.Settings.Program = Read();
            App.SaveSettings();
        }
    }
}
