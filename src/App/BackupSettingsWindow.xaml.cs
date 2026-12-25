using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using FrontierParser.Core;

namespace FrontierParser.App
{
    /// <summary>As opções passam a valer quando a janela fecha.</summary>
    public partial class BackupSettingsWindow
    {
        public BackupSettingsWindow()
        {
            InitializeComponent();
            Show(App.Settings.Backup);
        }

        private void Show(BackupSettings settings)
        {
            DirectoryBox.Text = settings.Directory;
            OnGameClose.IsChecked = settings.OnGameClose;
            OnInterval.IsChecked = settings.OnInterval;
            Interval.Value = settings.IntervalMinutes;
            RemoveTimestamps.IsChecked = settings.RemoveTimestamps;
            SuppressNotifications.IsChecked = settings.SuppressNotifications;
            WarnWhenChatNotRecorded.IsChecked = settings.WarnWhenChatNotRecorded;
            AlwaysCloseToTray.IsChecked = settings.AlwaysCloseToTray;
            StartWithWindows.IsChecked = settings.StartWithWindows;
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            string? folder = Dialogs.PickFolder("Escolha onde guardar os backups do chat", DirectoryBox.Text);
            if (folder == null) return;

            if (Path.GetPathRoot(folder) == folder)
            {
                Dialogs.Show("Escolha uma pasta, não a raiz do disco.", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            DirectoryBox.Text = folder;
        }

        private void Reset_Click(object sender, RoutedEventArgs e) => Show(new BackupSettings { Directory = DirectoryBox.Text });

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            string directory = DirectoryBox.Text;
            if (OnGameClose.IsChecked == true && !Directory.Exists(directory))
            {
                Dialogs.Show("Escolha uma pasta válida ou desligue o backup automático.", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Cancel = true;
                return;
            }

            string previous = App.Settings.Backup.Directory;
            App.Settings.Backup = new BackupSettings
            {
                Directory = directory,
                OnGameClose = OnGameClose.IsChecked == true,
                OnInterval = OnInterval.IsChecked == true,
                IntervalMinutes = (int)(Interval.Value ?? new BackupSettings().IntervalMinutes),
                RemoveTimestamps = RemoveTimestamps.IsChecked == true,
                SuppressNotifications = SuppressNotifications.IsChecked == true,
                WarnWhenChatNotRecorded = WarnWhenChatNotRecorded.IsChecked == true,
                AlwaysCloseToTray = AlwaysCloseToTray.IsChecked == true,
                StartWithWindows = StartWithWindows.IsChecked == true
            };
            App.SaveSettings();
            WindowsStartup.Refresh(App.Settings.Backup);

            if (previous != directory) OfferToMove(previous, directory);
        }

        private static void OfferToMove(string previous, string directory)
        {
            try
            {
                if (!BackupStore.HasBackups(previous)
                    || Dialogs.Show("Mover os backups que já existem para a pasta nova?", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;

                (int moved, int skipped) = BackupStore.Move(previous, directory);
                Dialogs.Information($"Backups movidos: {moved}." + (skipped == 0 ? "" : $"\nJá existiam na pasta nova e ficaram onde estavam: {skipped}."));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Dialogs.Error("Não foi possível mover todos os backups.\n\n" + exception.Message);
            }
        }
    }
}
