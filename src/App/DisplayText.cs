using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;

namespace FrontierParser.App
{
    /// <summary>
    /// Texto com a letra dos títulos do servidor, desenhado a partir de Assets/Titulos.txt (gerado por tools/titulos.py).
    /// Um texto que não esteja lá aparece com a fonte do sistema.
    /// </summary>
    public sealed class DisplayText : FrameworkElement
    {
        private const double CapHeight = 0.737;

        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(DisplayText),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double), typeof(DisplayText),
            new FrameworkPropertyMetadata(15.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(DisplayText),
            new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Lazy<Dictionary<string, (double Width, Geometry Shape)>> Titles =
            new Lazy<Dictionary<string, (double, Geometry)>>(Load);

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        /// <summary>Tamanho da letra, como em FontSize. A altura do elemento é a das maiúsculas.</summary>
        public double Size
        {
            get => (double)GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        public Brush Foreground
        {
            get => (Brush)GetValue(ForegroundProperty);
            set => SetValue(ForegroundProperty, value);
        }

        private string Caption => (Text ?? "").ToUpper(CultureInfo.GetCultureInfo("pt-BR"));

        protected override Size MeasureOverride(Size availableSize) => Titles.Value.TryGetValue(Caption, out var title)
            ? new Size(title.Width * Size / 100, CapHeight * Size)
            : new Size(Fallback().Width, Fallback().Height);

        protected override void OnRender(DrawingContext context)
        {
            if (!Titles.Value.TryGetValue(Caption, out var title))
            {
                context.DrawText(Fallback(), new Point());
                return;
            }

            context.PushTransform(new MatrixTransform(Size / 100, 0, 0, Size / 100, 0, CapHeight * Size));
            context.DrawGeometry(Foreground, null, title.Shape);
            context.Pop();
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new TextPeer(this);

        private FormattedText Fallback() => new FormattedText(Caption, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
            Size, Foreground, VisualTreeHelper.GetDpi(this).PixelsPerDip);

        private static Dictionary<string, (double, Geometry)> Load()
        {
            var titles = new Dictionary<string, (double, Geometry)>();
            foreach (string line in Assets.ReadLines("Titulos.txt"))
            {
                string[] parts = line.Split('|');
                titles[parts[0]] = (double.Parse(parts[1], CultureInfo.InvariantCulture), Assets.ParseShape(parts[2]));
            }

            return titles;
        }

        private sealed class TextPeer : FrameworkElementAutomationPeer
        {
            public TextPeer(DisplayText owner) : base(owner) { }

            protected override string GetNameCore() => ((DisplayText)Owner).Text;
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        }
    }

    internal static class Assets
    {
        public static IEnumerable<string> ReadLines(string name)
        {
            using (var reader = new StreamReader(Application.GetResourceStream(new Uri("pack://application:,,,/Assets/" + name))!.Stream))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                    if (line.Length > 0) yield return line;
            }
        }

        public static Geometry ParseShape(string path)
        {
            Geometry shape = Geometry.Parse("F1 " + path);
            shape.Freeze();
            return shape;
        }
    }
}
