using System;
using System.IO;

namespace FrontierParser.Core.Tests
{
    /// <summary>Instalação falsa do RedM em uma pasta temporária.</summary>
    public sealed class TempFolder : IDisposable
    {
        public const string Frontier = "Required resources: monitor ox_lib ft_chat ft_try";
        public const string OtherServer = "Required resources: monitor vorp_core chat";

        public TempFolder()
        {
            Root = Path.Combine(Path.GetTempPath(), "frontier-parser-" + Guid.NewGuid().ToString("N"));
            Logs = Path.Combine(Root, "RedM.app", "logs");
            Directory.CreateDirectory(Logs);
        }

        public string Root { get; }
        public string Logs { get; }

        public string Log(string stamp, params string[] lines)
        {
            string path = Path.Combine(Logs, "CitizenFX_log_" + stamp + ".log");
            File.WriteAllText(path, string.Concat(Array.ConvertAll(lines, line => line + "\r\n")));
            return path;
        }

        public static string Begin(string date) => "[       578] [          RedM]             MainThrd/ --- BEGIN LOGGING AT " + date + " ---";
        public static string Net(string text) => "[     54125] [b1491_GTAProce]  UV loop: httpClient/ " + text;
        public static string Chat(string text, long ms = 93969) =>
            $"[{ms,10}] [b1491_GTAProce]             MainThrd/ <span style=\"color: rgb(255, 255, 255);\">{text}</span>";

        public void Dispose() => Directory.Delete(Root, true);
    }
}
