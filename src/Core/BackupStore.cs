using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FrontierParser.Core
{
    /// <summary>Arquivos de backup: pasta\2026\12-dezembro\2026-12-25_03-14-40.txt.</summary>
    public static class BackupStore
    {
        private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
        private static readonly Regex BackupName = new Regex(@"^\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}\.txt$", RegexOptions.CultureInvariant);

        public static string PathFor(string directory, DateTime sessionStart) => Path.Combine(
            directory,
            sessionStart.ToString("yyyy", CultureInfo.InvariantCulture),
            sessionStart.ToString("MM-MMMM", Portuguese),
            sessionStart.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + ".txt");

        /// <summary>Grava a sessão; um backup existente só é trocado por um maior.</summary>
        public static string Save(string directory, DateTime sessionStart, string text)
        {
            string path = PathFor(directory, sessionStart);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            if (!File.Exists(path) || new FileInfo(path).Length < Encoding.UTF8.GetByteCount(text))
                AtomicFile.Write(path, text);

            return path;
        }

        public static bool HasBackups(string directory) => FindBackups(directory).Length > 0;

        /// <summary>
        /// Move só os arquivos criados por este programa. Um arquivo que já existe no destino fica onde está.
        /// </summary>
        /// <returns>Quantos foram movidos e quantos ficaram.</returns>
        public static (int Moved, int Skipped) Move(string source, string destination)
        {
            int moved = 0, skipped = 0;
            string root = Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            foreach (string file in FindBackups(source))
            {
                string target = Path.Combine(destination, file.Substring(root.Length));
                if (File.Exists(target))
                {
                    skipped++;
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(file, target);
                moved++;
            }

            return (moved, skipped);
        }

        // Só desce em ano\mês: a pasta escolhida pode ter outros arquivos do usuário.
        private static string[] FindBackups(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return Array.Empty<string>();

            return Directory.GetDirectories(Path.GetFullPath(directory), "????")
                .SelectMany(year => Directory.GetDirectories(year, "??-*"))
                .SelectMany(month => Directory.GetFiles(month, "*.txt"))
                .Where(file => BackupName.IsMatch(Path.GetFileName(file)))
                .ToArray();
        }
    }
}
