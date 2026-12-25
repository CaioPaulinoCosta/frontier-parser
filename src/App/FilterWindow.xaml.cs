using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using FrontierParser.Core;

namespace FrontierParser.App
{
    public partial class FilterWindow
    {
        private static readonly (ChatCategory Category, string Label, string Hint)[] Options =
        {
            (ChatCategory.Speech, "Falas", "diz, grita, sussurra e murmura"),
            (ChatCategory.Me, "Me / Ame", "* Nome ação"),
            (ChatCategory.Do, "Do", "* descrição (( Nome ))"),
            (ChatCategory.Attempt, "Tentativas", "/try: [SUCESSO] e [FRACASSO]"),
            (ChatCategory.Ooc, "OOC", "(( [ID] Nome: mensagem ))"),
            (ChatCategory.Pm, "PM", "mensagens privadas"),
            (ChatCategory.Announcement, "Anúncios e boatos", "[Anúncio], [Staff], [Weazel News], [Rumor] e [BOATO]"),
            (ChatCategory.Connection, "Entradas e saídas", "jogadores que entraram ou saíram do servidor"),
            (ChatCategory.Other, "Outros", "avisos dos sistemas e o que não se encaixa acima")
        };

        private readonly Dictionary<ChatCategory, CheckBox> _boxes = new Dictionary<ChatCategory, CheckBox>();
        private string _chat = "";

        public FilterWindow()
        {
            InitializeComponent();

            FilterSettings settings = App.Settings.Filter;
            foreach ((ChatCategory category, string label, string hint) in Options)
            {
                var box = new CheckBox
                {
                    Content = label,
                    ToolTip = hint,
                    IsChecked = !settings.Disabled.Contains(category),
                    Style = (Style)FindResource("Option")
                };
                box.Click += Option_Click;
                _boxes.Add(category, box);
                Categories.Children.Add(box);
            }

            WordsBox.Text = settings.Words;
            RemoveTimestamps.IsChecked = settings.RemoveTimestamps;
            SetChat("", "");
        }

        private bool IsAdvanced => WordsPanel.Visibility == Visibility.Visible;

        private void SetChat(string chat, string source)
        {
            _chat = chat;
            bool loaded = chat.Length > 0;
            StatusLabel.Text = loaded ? $"Chatlog carregado: {source}" : "Nenhum chatlog carregado";
            StatusLabel.SetResourceReference(TextBlock.ForegroundProperty, loaded ? "Frontier.Success" : "Frontier.Danger");
            ApplyFilter();
        }

        private async void LoadCurrent_Click(object sender, RoutedEventArgs e)
        {
            string? logs = LogLocator.ResolveLogs(App.Settings.RedMDirectory);
            LogReader? session = logs == null ? null : await Task.Run(() => LogLocator.LatestWithChat(logs));
            if (session == null)
            {
                Dialogs.Show("Nenhum chat do Frontier 1899 foi encontrado nos logs do RedM.", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SetChat(ChatText.Join(session.Lines, false), $"sessão de {session.StartedAt:dd/MM/yyyy HH:mm}");
        }

        private void OpenSaved_Click(object sender, RoutedEventArgs e)
        {
            string? file = Dialogs.OpenText(App.Settings.Backup.Directory);
            if (file == null) return;

            try
            {
                SetChat(File.ReadAllText(file), Path.GetFileName(file));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Dialogs.Error("Não foi possível ler o arquivo.\n\n" + exception.Message);
            }
        }

        private void Mode_Click(object sender, RoutedEventArgs e)
        {
            WordsPanel.Visibility = IsAdvanced ? Visibility.Collapsed : Visibility.Visible;
            ModeButton.Content = IsAdvanced ? "Filtro simples" : "Filtro avançado";
            ApplyFilter();
        }

        private void Option_Click(object sender, RoutedEventArgs e) => ApplyFilter();

        private void Filter_Click(object sender, RoutedEventArgs e)
        {
            if (_chat.Length == 0)
            {
                Dialogs.Error("Carregue um chatlog primeiro.");
                return;
            }

            if (ChatFilter.ParseWords(WordsBox.Text).Length == 0)
            {
                Dialogs.Error("Escreva ao menos uma palavra ou nome.");
                return;
            }

            ApplyFilter();
            if (FilteredBox.Text.Length == 0) Dialogs.Information("Nenhuma linha corresponde ao filtro.");
        }

        private void ApplyFilter()
        {
            ChatCategory[] enabled = _boxes.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key).ToArray();
            string[] words = IsAdvanced ? ChatFilter.ParseWords(WordsBox.Text) : Array.Empty<string>();
            FilteredBox.Text = ChatFilter.Apply(_chat, enabled, words, RemoveTimestamps.IsChecked == true);
        }

        private void Save_Click(object sender, RoutedEventArgs e) => Dialogs.SaveText(FilteredBox.Text, "chatlog_filtrado.txt");

        private void Copy_Click(object sender, RoutedEventArgs e) => Dialogs.Copy(FilteredBox.Text);

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            FilterSettings settings = App.Settings.Filter;
            settings.Disabled = new HashSet<ChatCategory>(_boxes.Where(pair => pair.Value.IsChecked != true).Select(pair => pair.Key));
            settings.Words = WordsBox.Text;
            settings.RemoveTimestamps = RemoveTimestamps.IsChecked == true;
            App.SaveSettings();
        }
    }
}
