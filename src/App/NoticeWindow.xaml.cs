using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FrontierParser.App
{
    /// <summary>Aviso com a textura e a borda rasgada dos menus do jogo, no lugar da caixa de mensagem do Windows.</summary>
    public partial class NoticeWindow
    {
        // Faixas de cima e de baixo têm altura fixa; a do meio estica, com 1 px de sobreposição.
        private static readonly Lazy<(double Width, double Height, Geometry Shape)[]> TornStrips = new Lazy<(double, double, Geometry)[]>(() =>
            Assets.ReadLines("Rasgado.txt").Select(line => line.Split('|')).Select(parts => (
                double.Parse(parts[0], CultureInfo.InvariantCulture),
                double.Parse(parts[1], CultureInfo.InvariantCulture),
                Assets.ParseShape(parts[2]))).ToArray());

        private MessageBoxResult _result;

        public NoticeWindow(string text, MessageBoxButton buttons, MessageBoxImage image)
        {
            InitializeComponent();
            Title = App.Title;
            Message.Text = text;
            Heading.Text = image switch
            {
                MessageBoxImage.Error => "Erro",
                MessageBoxImage.Warning => "Atenção",
                MessageBoxImage.Question => "Confirmar",
                _ => "Informação"
            };

            // Fechar com Esc ou Alt+F4 vale como na caixa do Windows: Cancelar, ou Não quando só há Sim e Não.
            switch (buttons)
            {
                case MessageBoxButton.YesNo:
                    _result = MessageBoxResult.No;
                    AddButton("Não", MessageBoxResult.No, isCancel: true);
                    AddButton("Sim", MessageBoxResult.Yes, isPrimary: true);
                    break;
                case MessageBoxButton.YesNoCancel:
                    _result = MessageBoxResult.Cancel;
                    AddButton("Cancelar", MessageBoxResult.Cancel, isCancel: true);
                    AddButton("Não", MessageBoxResult.No);
                    AddButton("Sim", MessageBoxResult.Yes, isPrimary: true);
                    break;
                default:
                    _result = MessageBoxResult.OK;
                    AddButton("OK", MessageBoxResult.OK, isCancel: true, isPrimary: true);
                    break;
            }
        }

        public MessageBoxResult Ask()
        {
            ShowDialog();
            return _result;
        }

        private void AddButton(string label, MessageBoxResult result, bool isCancel = false, bool isPrimary = false)
        {
            var button = new Button { Content = label, MinWidth = 88, Margin = new Thickness(4, 0, 4, 0), IsCancel = isCancel, IsDefault = isPrimary };
            if (isPrimary) button.Style = (Style)FindResource("Primary");
            button.Click += (sender, e) =>
            {
                _result = result;
                Close();
            };
            Buttons.Children.Add(button);
            if (isPrimary) Loaded += (sender, e) => button.Focus();
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double width = ActualWidth, height = ActualHeight;
            var (top, middle, bottom) = (TornStrips.Value[0], TornStrips.Value[1], TornStrips.Value[2]);

            Geometry paper = Geometry.Combine(
                Strip(top, width, 0, top.Height),
                Strip(middle, width, top.Height - 1, height - top.Height - bottom.Height + 2),
                GeometryCombineMode.Union, null);
            Paper.Data = Geometry.Combine(paper, Strip(bottom, width, height - bottom.Height, bottom.Height), GeometryCombineMode.Union, null);
        }

        private static Geometry Strip((double Width, double Height, Geometry Shape) strip, double width, double top, double height)
        {
            Geometry shape = strip.Shape.Clone();
            shape.Transform = new MatrixTransform(width / strip.Width, 0, 0, height / strip.Height, 0, top);
            return shape;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
    }
}
