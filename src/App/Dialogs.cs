using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using MahApps.Metro.Controls;
using Microsoft.Win32;
using FrontierParser.Core;
using WinForms = System.Windows.Forms;

namespace FrontierParser.App
{
    /// <summary>Avisos, respeitando as opções que os desativam, e as caixas de arquivo e pasta.</summary>
    internal static class Dialogs
    {
        private const string TextFilter = "Arquivo de texto|*.txt";

        public static void Information(string text)
        {
            if (!App.Settings.Program.DisableInformationPopups) Show(text, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public static void Warning(string text)
        {
            if (!App.Settings.Program.DisableWarningPopups) Show(text, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public static void Error(string text)
        {
            if (!App.Settings.Program.DisableErrorPopups) Show(text, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        /// <summary>Perguntas e respostas a um clique em um menu aparecem sempre.</summary>
        public static MessageBoxResult Show(string text, MessageBoxButton buttons, MessageBoxImage image)
        {
            Window? owner = Application.Current.Windows.OfType<Window>().LastOrDefault(window => window.IsVisible && window.IsActive);
            var notice = new NoticeWindow(text, buttons, image)
            {
                Owner = owner,
                ShowInTaskbar = owner == null,
                WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner
            };

            // Escurece a janela de trás, para o aviso se destacar.
            var behind = owner as MetroWindow;
            behind?.ShowOverlay();
            try
            {
                return notice.Ask();
            }
            finally
            {
                behind?.HideOverlay();
            }
        }

        public static string? PickFolder(string description, string current)
        {
            using (var dialog = new WinForms.FolderBrowserDialog { Description = description, SelectedPath = current })
                return dialog.ShowDialog() == WinForms.DialogResult.OK ? dialog.SelectedPath : null;
        }

        public static string? OpenText(string directory)
        {
            var dialog = new OpenFileDialog { Filter = TextFilter };
            if (Directory.Exists(directory)) dialog.InitialDirectory = directory;
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public static void SaveText(string text, string fileName)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                Error("Não há nada para salvar ainda.");
                return;
            }

            var dialog = new SaveFileDialog { FileName = fileName, Filter = TextFilter };
            if (dialog.ShowDialog() != true) return;

            try
            {
                File.WriteAllText(dialog.FileName, NormalizeLineEndings(text), new UTF8Encoding(false));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Error("Não foi possível salvar o arquivo.\n\n" + exception.Message);
            }
        }

        public static void Copy(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                Error("Não há nada para copiar ainda.");
                return;
            }

            try
            {
                Clipboard.SetDataObject(NormalizeLineEndings(text), true);
            }
            catch (ExternalException)
            {
                Error("Outro programa está usando a área de transferência. Tente de novo.");
            }
        }

        private static string NormalizeLineEndings(string text) => string.Join(Environment.NewLine, ChatText.SplitLines(text));
    }
}
