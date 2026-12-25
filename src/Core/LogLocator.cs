using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace FrontierParser.Core
{
    public static class LogLocator
    {
        private const string LogPattern = "CitizenFX_log_*.log";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        /// <summary>Procura a instalação do RedM no registro e depois na pasta padrão.</summary>
        public static string? FindRedM()
        {
            string fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RedM");
            return RegisteredInstalls().Concat(new[] { fallback }).FirstOrDefault(path => ResolveLogs(path) != null);
        }

        /// <summary>Aceita a pasta RedM, RedM.app ou logs e devolve a de logs, ou null se não servir.</summary>
        public static string? ResolveLogs(string? directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) return null;

            try
            {
                string root = Path.GetFullPath(directory!.Trim());
                string[] candidates = { Path.Combine(root, "RedM.app", "logs"), Path.Combine(root, "logs") };
                string? found = candidates.FirstOrDefault(Directory.Exists);
                if (found != null) return found;

                bool isLogs = Directory.Exists(root)
                    && string.Equals(new DirectoryInfo(root).Name, "logs", StringComparison.OrdinalIgnoreCase);
                return isLogs ? root : null;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is NotSupportedException || exception is IOException)
            {
                return null;
            }
        }

        /// <summary>Logs do mais novo para o mais antigo. O nome traz o início da sessão em UTC.</summary>
        public static IEnumerable<string> LogFiles(string logsDirectory) =>
            Directory.GetFiles(logsDirectory, LogPattern).OrderByDescending(Path.GetFileName, StringComparer.Ordinal);

        /// <summary>
        /// Sessão mais recente com chat do Frontier 1899. Logs sem chat ou de outros servidores são
        /// ignorados, então reabrir o RedM não esconde a sessão anterior.
        /// </summary>
        public static LogReader? LatestWithChat(string logsDirectory)
        {
            foreach (string file in LogFiles(logsDirectory))
            {
                LogReader? reader = TryRead(file);
                if (reader != null && reader.Lines.Count > 0) return reader;
            }

            return null;
        }

        /// <summary>Lê um log inteiro; null se ele sumiu ou não pode ser aberto.</summary>
        public static LogReader? TryRead(string file)
        {
            try
            {
                var reader = new LogReader(file);
                reader.ReadNew();
                return reader;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static IEnumerable<string> RegisteredInstalls()
        {
            using (RegistryKey? root = Registry.CurrentUser.OpenSubKey(UninstallKey))
            {
                if (root == null) yield break;

                foreach (string name in root.GetSubKeyNames())
                {
                    using (RegistryKey? key = root.OpenSubKey(name))
                    {
                        if (key?.GetValue("DisplayName") as string == "RedM" && key.GetValue("InstallLocation") is string path)
                            yield return path;
                    }
                }
            }
        }
    }
}
