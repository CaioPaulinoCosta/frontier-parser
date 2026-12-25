using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FrontierParser.Core
{
    /// <summary>Acompanha a sessão mais recente e passa para a próxima assim que ela tiver chat.</summary>
    public sealed class LiveFeed
    {
        private readonly string _logs;
        private LogReader? _next;

        public LiveFeed(string logsDirectory, LogReader? current)
        {
            _logs = logsDirectory;
            Current = current;
        }

        public LogReader? Current { get; private set; }

        /// <returns>
        /// As mensagens novas e se elas substituem o que estava na tela (outra sessão ou log recriado).
        /// </returns>
        public (bool Replaced, IReadOnlyList<ChatLine> Lines) Refresh()
        {
            try
            {
                string? newest = LogLocator.LogFiles(_logs).FirstOrDefault();
                if (newest != null && newest != Current?.Path)
                {
                    if (_next?.Path != newest) _next = new LogReader(newest);
                    _next.ReadNew();

                    if (_next.Lines.Count > 0)
                    {
                        Current = _next;
                        _next = null;
                        return (true, Current.Lines);
                    }
                }

                if (Current == null) return (false, Array.Empty<ChatLine>());

                int before = Current.Lines.Count;
                IReadOnlyList<ChatLine> added = Current.ReadNew();
                return Current.Lines.Count == before + added.Count ? (false, added) : (true, Current.Lines);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // O log pode ser apagado pelo RedM entre a listagem e a leitura.
                return (false, Array.Empty<ChatLine>());
            }
        }
    }
}
