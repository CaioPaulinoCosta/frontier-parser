using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FrontierParser.Core;
using Newtonsoft.Json;
using WinForms = System.Windows.Forms;

namespace FrontierParser.App
{
    public partial class MainWindow
    {
        private readonly BackupService _backup;
        private readonly WinForms.NotifyIcon _tray;
        private readonly DispatcherTimer _liveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

        private LogReader? _session;
        private LiveFeed? _live;
        private string? _withTimestamps;
        private bool _refreshing;
        private bool _exiting;

        public MainWindow()
        {
            InitializeComponent();

            Settings settings = App.Settings;
            if (settings.FirstStart)
            {
                settings.FirstStart = false;
                settings.RedMDirectory = LogLocator.FindRedM() ?? "";
                App.SaveSettings();
            }

            VersionLabel.Text = App.VersionText;
            DirectoryBox.Text = settings.RedMDirectory;
            AutoUpdate.IsChecked = settings.CheckForUpdatesAutomatically;
            RemoveTimestamps.IsChecked = settings.RemoveTimestamps;
            LivePreview.IsChecked = settings.LivePreview;
            RefreshLinks();
            RefreshBackupStatus();
            RefreshCounter();

            _tray = CreateTrayIcon();
            _liveTimer.Tick += async (sender, e) => await RefreshLiveAsync();

            _backup = new BackupService(() => (App.Settings.RedMDirectory, App.Settings.Backup));
            _backup.GameClosed += (sender, e) => Dispatcher.BeginInvoke(new Action(() => ReportBackup(e)));
            _backup.Start();
        }

        // Abertura, bandeja e saída

        public async void Open(bool minimized)
        {
            if (minimized) _tray.Visible = true;
            else Show();

            if (App.Settings.LivePreview) await StartLiveAsync();
            if (App.Settings.CheckForUpdatesAutomatically) await CheckUpdatesAsync(false);
        }

        public void Restore()
        {
            _tray.Visible = false;
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        public void PrepareForSessionEnd() => _exiting = true;

        private WinForms.NotifyIcon CreateTrayIcon()
        {
            var menu = new WinForms.ContextMenuStrip();
            menu.Items.Add("Abrir", null, (sender, e) => Restore());
            menu.Items.Add("Sair", null, (sender, e) =>
            {
                _exiting = true;
                Close();
            });

            using (Stream icon = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/App.ico"))!.Stream)
            {
                var tray = new WinForms.NotifyIcon { Icon = new Icon(icon, WinForms.SystemInformation.SmallIconSize), Text = App.Title, ContextMenuStrip = menu };
                tray.DoubleClick += (sender, e) => Restore();
                return tray;
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_exiting && App.Settings.Backup.OnGameClose)
            {
                MessageBoxResult answer = App.Settings.Backup.AlwaysCloseToTray
                    ? MessageBoxResult.Yes
                    : Dialogs.Show("O backup automático para de funcionar se o programa for fechado.\n\nDeixar o programa aberto na bandeja do sistema?",
                        MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);

                if (answer != MessageBoxResult.No)
                {
                    e.Cancel = true;
                    if (answer == MessageBoxResult.Yes)
                    {
                        Hide();
                        _tray.Visible = true;
                    }

                    return;
                }
            }

            _liveTimer.Stop();
            _backup.Dispose();
            _tray.Dispose();
            Application.Current.Shutdown();
        }

        // Diretório

        private void Directory_Click(object sender, MouseButtonEventArgs e)
        {
            if (DirectoryBox.Text.Length == 0) Browse_Click(sender, e);
        }

        private async void Browse_Click(object sender, RoutedEventArgs e)
        {
            string? folder = Dialogs.PickFolder("Escolha a pasta do RedM", App.Settings.RedMDirectory);
            if (folder == null) return;

            if (LogLocator.ResolveLogs(folder) == null)
            {
                Dialogs.Show("Essa pasta não tem os logs do RedM.\n\nEscolha a pasta RedM, normalmente em %LOCALAPPDATA%\\RedM.",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            App.Settings.RedMDirectory = DirectoryBox.Text = folder;
            App.SaveSettings();
            if (LivePreview.IsChecked == true) await StartLiveAsync();
        }

        /// <summary>Pasta de logs configurada, ou null depois de avisar que ela não serve.</summary>
        private static string? RequireLogs()
        {
            string? logs = LogLocator.ResolveLogs(App.Settings.RedMDirectory);
            if (logs == null)
                Dialogs.Show("O diretório do RedM não foi encontrado. Use o botão Procurar para escolher a pasta.", MessageBoxButton.OK, MessageBoxImage.Error);
            return logs;
        }

        // Leitura

        private async void Read_Click(object sender, RoutedEventArgs e)
        {
            string? logs = RequireLogs();
            if (logs == null) return;

            ReadButton.IsEnabled = false;
            try
            {
                LogReader? session = await Task.Run(() => LogLocator.LatestWithChat(logs));
                if (session == null)
                {
                    Dialogs.Show("Nenhum chat do Frontier 1899 foi encontrado nos logs do RedM.", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                ShowSession(session);
            }
            finally
            {
                ReadButton.IsEnabled = LivePreview.IsChecked != true;
            }
        }

        private void ShowSession(LogReader session)
        {
            _session = session;
            _withTimestamps = ChatText.Join(session.Lines, false);
            ChatBox.Text = RemoveTimestamps.IsChecked == true ? ChatText.Join(session.Lines, true) : _withTimestamps;
            ChatBox.ScrollToEnd();
        }

        private async void LivePreview_Click(object sender, RoutedEventArgs e)
        {
            App.Settings.LivePreview = LivePreview.IsChecked == true;
            App.SaveSettings();

            if (App.Settings.LivePreview) await StartLiveAsync();
            else StopLive();
        }

        private async Task StartLiveAsync()
        {
            StopLive();
            string? logs = RequireLogs();
            if (logs == null)
            {
                LivePreview.IsChecked = false;
                return;
            }

            ChatBox.IsReadOnly = true;
            ReadButton.IsEnabled = false;

            LogReader? session = await Task.Run(() => LogLocator.LatestWithChat(logs));
            if (LivePreview.IsChecked != true) return;

            _live = new LiveFeed(logs, session);
            if (session != null) ShowSession(session);
            _liveTimer.Start();
        }

        private void StopLive()
        {
            _liveTimer.Stop();
            _live = null;
            ChatBox.IsReadOnly = false;
            ReadButton.IsEnabled = true;
        }

        private async Task RefreshLiveAsync()
        {
            LiveFeed? live = _live;
            if (live == null || _refreshing) return;

            _refreshing = true;
            try
            {
                var (replaced, lines) = await Task.Run(live.Refresh);
                if (live != _live || (lines.Count == 0 && !replaced)) return;

                if (replaced)
                {
                    ShowSession(live.Current!);
                    return;
                }

                bool atEnd = ChatBox.VerticalOffset + ChatBox.ViewportHeight >= ChatBox.ExtentHeight - 1;
                _withTimestamps = ChatText.Join(live.Current!.Lines, false);
                ChatBox.AppendText((ChatBox.Text.Length == 0 ? "" : Environment.NewLine) + ChatText.Join(lines, RemoveTimestamps.IsChecked == true));
                if (atEnd) ChatBox.ScrollToEnd();
            }
            finally
            {
                _refreshing = false;
            }
        }

        private void RemoveTimestamps_Click(object sender, RoutedEventArgs e)
        {
            Option_Click(sender, e);
            if (ChatBox.Text.Length == 0) return;

            if (RemoveTimestamps.IsChecked == true)
            {
                // Guarda o texto como está, com as edições do usuário, para poder voltar atrás.
                _withTimestamps = ChatBox.Text;
                ChatBox.Text = ChatText.RemoveTimestamps(ChatBox.Text);
            }
            else if (_withTimestamps != null)
            {
                ChatBox.Text = _withTimestamps;
            }

            if (_live != null) ChatBox.ScrollToEnd();
        }

        private void Option_Click(object sender, RoutedEventArgs e)
        {
            App.Settings.RemoveTimestamps = RemoveTimestamps.IsChecked == true;
            App.Settings.CheckForUpdatesAutomatically = AutoUpdate.IsChecked == true;
            App.SaveSettings();
        }

        private void Chat_TextChanged(object sender, TextChangedEventArgs e) => RefreshCounter();

        private void RefreshCounter()
        {
            CounterLabel.Text = $"{ChatBox.Text.Length:N0} caracteres e {ChatText.CountLines(ChatBox.Text):N0} linhas";
            SessionLabel.Text = _session == null ? "" : $"Sessão de {_session.StartedAt:dd/MM/yyyy HH:mm}";
        }

        private void Save_Click(object sender, RoutedEventArgs e) =>
            Dialogs.SaveText(ChatBox.Text, _session == null ? "chatlog.txt" : $"chatlog_{_session.StartedAt:yyyy-MM-dd_HH-mm}.txt");

        private void Copy_Click(object sender, RoutedEventArgs e) => Dialogs.Copy(ChatBox.Text);

        // Janelas

        private void Filter_Click(object sender, RoutedEventArgs e)
        {
            if (RequireLogs() != null) new FilterWindow { Owner = this }.ShowDialog();
        }

        private void Backup_Click(object sender, RoutedEventArgs e)
        {
            if (RequireLogs() == null) return;
            new BackupSettingsWindow { Owner = this }.ShowDialog();
            RefreshBackupStatus();
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            new ProgramSettingsWindow { Owner = this }.ShowDialog();
            RefreshLinks();
        }

        private void About_Click(object sender, RoutedEventArgs e) => Dialogs.Show(
            $"{App.Title} {App.VersionText}\n\nLê o chat do Frontier 1899 nos logs do RedM deste computador.\nNada é enviado pela internet.\n\nLogs: {LogLocator.ResolveLogs(App.Settings.RedMDirectory) ?? "não encontrados"}",
            MessageBoxButton.OK, MessageBoxImage.Information);

        private void RefreshBackupStatus() =>
            BackupLabel.Text = "Backup automático: " + (App.Settings.Backup.OnGameClose ? "LIGADO" : "DESLIGADO");

        private static void ReportBackup(BackupEventArgs result)
        {
            BackupSettings settings = App.Settings.Backup;
            switch (result.Outcome)
            {
                case BackupOutcome.Saved:
                    if (!settings.SuppressNotifications) Dialogs.Information("Backup do chat salvo em:\n" + result.Detail);
                    break;
                case BackupOutcome.ChatNotRecorded:
                    if (settings.WarnWhenChatNotRecorded)
                        Dialogs.Warning("Você jogou no Frontier 1899, mas nenhuma mensagem do chat foi gravada no log do RedM. Avise a equipe do servidor.");
                    break;
                default:
                    Dialogs.Error("Não foi possível fazer o backup do chat.\n\n" + result.Detail);
                    break;
            }
        }

        // Links e atualizações

        private void RefreshLinks()
        {
            ProgramSettings settings = App.Settings.Program;
            SetLink(DiscordButton, Links.Discord, settings.HideDiscord);
            SetLink(WebsiteButton, Links.Website, settings.HideWebsite);
            SetLink(ChatlogStudioButton, Links.ChatlogStudio, settings.HideChatlogStudio);
            SetLink(ReleasesButton, Links.Releases, settings.HideReleases);
            SetLink(ProjectButton, Links.Project, settings.HideProject);
        }

        private static void SetLink(Button button, string address, bool hidden)
        {
            button.Tag = address;
            button.Visibility = hidden || address.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Link_Click(object sender, RoutedEventArgs e) => OpenLink((string)((Button)sender).Tag);

        private static void OpenLink(string address) =>
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });

        private async void CheckUpdates_Click(object sender, RoutedEventArgs e) => await CheckUpdatesAsync(true);

        private async Task CheckUpdatesAsync(bool manual)
        {
            if (Links.Repository.Length == 0)
            {
                if (manual) Dialogs.Show("Esta versão ainda não tem um endereço de atualizações.", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            UpdateMenu.IsEnabled = false;
            UpdateProgress.IsActive = true;
            ReleaseInfo? latest = null;
            bool failed = false;
            try
            {
                ProgramSettings settings = App.Settings.Program;
                latest = await UpdateChecker.GetLatestAsync(Links.Repository, settings.IgnoreBetaVersions, TimeSpan.FromSeconds(settings.UpdateTimeoutSeconds));
            }
            catch (Exception exception) when (exception is HttpRequestException || exception is TaskCanceledException || exception is JsonException)
            {
                failed = true;
            }
            finally
            {
                UpdateProgress.IsActive = false;
                UpdateMenu.IsEnabled = true;
            }

            if (latest != null && UpdateChecker.IsNewer(latest, App.Version))
            {
                if (!IsVisible) Restore();
                MessageBoxResult answer = Dialogs.Show(
                    $"Há uma versão nova.\n\nInstalada: {App.VersionText}\nDisponível: {latest.Tag}{(latest.IsBeta ? " (beta)" : "")}\n\nAbrir a página para baixar?",
                    MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (answer == MessageBoxResult.Yes) OpenLink(Links.Releases);
            }
            else if (manual)
            {
                Dialogs.Show(failed
                        ? "Não foi possível verificar as atualizações. Confira a internet ou aumente o tempo limite nas configurações."
                        : $"Você já tem a versão mais recente ({App.VersionText}).",
                    MessageBoxButton.OK, failed ? MessageBoxImage.Error : MessageBoxImage.Information);
            }
        }
    }
}
