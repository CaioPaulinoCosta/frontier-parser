using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace FrontierParser.Core
{
    public enum BackupOutcome
    {
        Saved,

        /// <summary>Houve conexão ao Frontier 1899, mas nenhuma mensagem foi gravada no log.</summary>
        ChatNotRecorded,

        Failed
    }

    public sealed class BackupEventArgs : EventArgs
    {
        public BackupEventArgs(BackupOutcome outcome, string detail)
        {
            Outcome = outcome;
            Detail = detail;
        }

        public BackupOutcome Outcome { get; }

        /// <summary>Caminho gravado ou mensagem de erro.</summary>
        public string Detail { get; }
    }

    /// <summary>Faz o backup quando o RedM fecha e, se ligado, a cada N minutos durante o jogo.</summary>
    public sealed class BackupService : IDisposable
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(10);

        // Ex.: RedM_b1491_GTAProcess. O número da build muda a cada atualização do jogo.
        private static readonly Regex GameProcess = new Regex("^RedM_.*GTAProcess$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private readonly object _sync = new object();
        private readonly Func<(string RedM, BackupSettings Backup)> _settings;
        private Timer? _timer;
        private bool _wasRunning;
        private DateTime _lastBackup;
        private string? _currentLog;

        public BackupService(Func<(string RedM, BackupSettings Backup)> settings) => _settings = settings;

        /// <summary>Resultado de um backup feito no fechamento do jogo. Dispara fora da thread da interface.</summary>
        public event EventHandler<BackupEventArgs>? GameClosed;

        public static bool IsGameRunning()
        {
            Process[] processes = Process.GetProcesses();
            try
            {
                return processes.Any(process => GameProcess.IsMatch(process.ProcessName));
            }
            finally
            {
                foreach (Process process in processes) process.Dispose();
            }
        }

        public void Start() =>
            _timer ??= new Timer(_ => TimerTick(), null, TimeSpan.Zero, CheckInterval);

        public void Dispose() => _timer?.Dispose();

        private void TimerTick()
        {
            // Um backup lento não pode se sobrepor ao próximo.
            if (!Monitor.TryEnter(_sync)) return;
            try
            {
                Tick(IsGameRunning(), DateTime.Now);
            }
            finally
            {
                Monitor.Exit(_sync);
            }
        }

        public void Tick(bool gameRunning, DateTime now)
        {
            bool started = gameRunning && !_wasRunning;
            bool closed = !gameRunning && _wasRunning;
            _wasRunning = gameRunning;
            if (started) _lastBackup = now;

            (string redM, BackupSettings backup) = _settings();

            // Guardado durante o jogo: se o RedM for reaberto logo, o log mais novo já é de outra sessão.
            if (gameRunning) _currentLog = NewestLog(redM);

            if (!backup.OnGameClose || string.IsNullOrWhiteSpace(backup.Directory)) return;

            if (closed)
            {
                BackupEventArgs? result = Run(backup);
                if (result != null) GameClosed?.Invoke(this, result);
            }
            else if (gameRunning && backup.OnInterval && now - _lastBackup >= TimeSpan.FromMinutes(backup.IntervalMinutes))
            {
                _lastBackup = now;
                Run(backup);
            }
        }

        private BackupEventArgs? Run(BackupSettings backup)
        {
            try
            {
                if (_currentLog == null) return new BackupEventArgs(BackupOutcome.Failed, "A pasta de logs do RedM não foi encontrada.");

                var reader = new LogReader(_currentLog);
                reader.ReadNew();

                if (reader.Lines.Count == 0)
                {
                    // Quem jogou só em outro servidor não precisa de aviso.
                    return reader.ConnectedToFrontier ? new BackupEventArgs(BackupOutcome.ChatNotRecorded, _currentLog) : null;
                }

                string text = ChatText.Join(reader.Lines, backup.RemoveTimestamps);
                return new BackupEventArgs(BackupOutcome.Saved, BackupStore.Save(backup.Directory, reader.StartedAt, text));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return new BackupEventArgs(BackupOutcome.Failed, exception.Message);
            }
        }

        private static string? NewestLog(string redM)
        {
            string? logs = LogLocator.ResolveLogs(redM);
            return logs == null ? null : LogLocator.LogFiles(logs).FirstOrDefault();
        }
    }
}
