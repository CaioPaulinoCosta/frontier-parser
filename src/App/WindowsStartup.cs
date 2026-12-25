using System.Reflection;
using FrontierParser.Core;
using Microsoft.Win32;

namespace FrontierParser.App
{
    /// <summary>Entrada "iniciar com o Windows" do usuário atual.</summary>
    internal static class WindowsStartup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "Frontier1899Parser";

        /// <summary>Alinha o registro com a configuração e com o local atual do programa.</summary>
        public static void Refresh(BackupSettings settings)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (settings.OnGameClose && settings.StartWithWindows)
                    key.SetValue(ValueName, $"\"{Assembly.GetExecutingAssembly().Location}\" {App.MinimizedArgument}");
                else
                    key.DeleteValue(ValueName, false);
            }
        }
    }
}
