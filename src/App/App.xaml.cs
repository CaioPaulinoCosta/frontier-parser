using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using FrontierParser.Core;

namespace FrontierParser.App
{
    public partial class App
    {
        public const string Title = "Frontier 1899 Chat Log Assistant";
        public const string MinimizedArgument = "--minimized";

        private const string InstanceName = "Frontier1899Parser";

        private Mutex? _instance;
        private EventWaitHandle? _showRequest;

        public static Settings Settings { get; private set; } = new Settings();

        public static Version Version => Assembly.GetExecutingAssembly().GetName().Version;
        public static string VersionText => "v" + Version.ToString(3);

        public static void SaveSettings()
        {
            try
            {
                Settings.Save(Settings.DefaultPath);
            }
            catch (Exception exception) when (exception is System.IO.IOException || exception is UnauthorizedAccessException)
            {
                Dialogs.Error("Não foi possível salvar as configurações.\n\n" + exception.Message);
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Show");
            _instance = new Mutex(true, InstanceName, out bool isFirst);
            if (!isFirst)
            {
                // Já está aberto, talvez na bandeja: pede para a outra janela aparecer.
                _showRequest.Set();
                Shutdown();
                return;
            }

            Settings = Settings.Load(Settings.DefaultPath);
            Theme.Apply(Settings.Program);
            WindowsStartup.Refresh(Settings.Backup);

            var window = new MainWindow();
            MainWindow = window;
            SessionEnding += (sender, args) => window.PrepareForSessionEnd();
            ThreadPool.RegisterWaitForSingleObject(_showRequest,
                (state, timedOut) => Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(window.Restore)),
                null, Timeout.Infinite, false);

            window.Open(e.Args.Contains(MinimizedArgument, StringComparer.OrdinalIgnoreCase));
        }
    }
}
