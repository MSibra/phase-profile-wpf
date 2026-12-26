using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PhasePlot.Core;

namespace PhasePlot.Wpf;

internal static class Grafica
{
    private static readonly Brush Tinta = new SolidColorBrush(Color.FromRgb(62, 90, 110));
    private static readonly Brush Rejilla = new SolidColorBrush(Color.FromRgb(222, 232, 238));
    private static readonly Brush Trazo = new SolidColorBrush(Color.FromRgb(0, 115, 106));

    public static void Render(Canvas lienzo, IReadOnlyList<Punto> serie, Ventana vista)
    {
        lienzo.Children.Clear();
        const double izq = 75, arriba = 20;
        double ancho = lienzo.ActualWidth - izq - 40;
        double alto = lienzo.ActualHeight - arriba - 36;
        if (ancho <= 0 || alto <= 0) return;

        void Agregar(UIElement item, double x, double y)
        {
            Canvas.SetLeft(item, x);
            Canvas.SetTop(item, y);
            lienzo.Children.Add(item);
        }

        for (int i = 0; i <= 5; i++)
        {
            double x = izq + ancho * i / 5;
            double y = arriba + alto * i / 5;
            Agregar(new Line { X2 = ancho, Stroke = Rejilla }, izq, y);
            Agregar(new Line { Y2 = alto, Stroke = Rejilla }, x, arriba);
            decimal tx = vista.XMin + (vista.XMax - vista.XMin) * i / 5;
            decimal ty = vista.YMax - (vista.YMax - vista.YMin) * i / 5;
            Agregar(Etiqueta(tx, TextAlignment.Center), x - 35, arriba + alto + 6);
            Agregar(Etiqueta(ty, TextAlignment.Right), izq - 75, y - 9);
        }

        var area = new Canvas { Width = ancho, Height = alto, ClipToBounds = true };
        Agregar(area, izq, arriba);
        var curva = new Polyline { Stroke = Trazo, StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round };
        area.Children.Add(curva);
        for (int i = 0; i < serie.Count; i++)
        {
            var p = serie[i];
            var (u, v) = vista.Normalizar(p);
            double x = u * ancho, y = v * alto;
            curva.Points.Add(new Point(x, y));
            if (u < 0 || u > 1 || v < 0 || v > 1) continue;
            var marca = new Ellipse
            {
                Width = 10, Height = 10, Fill = Brushes.White, Stroke = Trazo, StrokeThickness = 2,
                ToolTip = $"{(i == 0 ? "Inicio" : $"Fase {i}")} · {p.Tiempo} u. t. · {p.Temperatura} °C"
            };
            Agregar(marca, izq + x - 5, arriba + y - 5);
        }
    }

    private static TextBlock Etiqueta(decimal valor, TextAlignment alineacion) => new()
    {
        Text = valor.ToString("0.#####"), TextAlignment = alineacion, Foreground = Tinta,
        Width = 70, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = valor
    };
}
