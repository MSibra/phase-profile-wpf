using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PhasePlot.Core;
using static PhasePlot.Core.Tratamiento;

namespace PhasePlot.Wpf;

public partial class MainWindow : Window
{
    private readonly string ruta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PhasePlot", "profiles.json");
    private SortedDictionary<string, Perfil> perfiles = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<Punto>? puntos;
    private Ventana? limites;

    public MainWindow() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Intentar(() =>
        {
            Dibujar(true);
            RefrescarLista();
        });
    }

    private void RefrescarLista()
    {
        perfiles = Catalogo.Cargar(ruta);
        SavedProfiles.ItemsSource = perfiles.Values.Select(p => p.Nombre).ToArray();
    }

    private void Intentar(Action accion)
    {
        try { accion(); }
        catch (Exception ex)
        {
            StatusLine.Foreground = System.Windows.Media.Brushes.Firebrick;
            StatusLine.Text = ex.Message;
        }
    }

    private void Informar(string mensaje)
    {
        StatusLine.Foreground = System.Windows.Media.Brushes.Teal;
        StatusLine.Text = mensaje;
    }

    private Perfil Dibujar(bool ajustar)
    {
        var t = FromString(ProfileName.Text, Stages.Text);
        decimal inicial = Numero(Initial.Text, "La temperatura inicial");
        var serie = t.Puntos(inicial);
        var vista = ajustar ? Ventana.Ajustada(serie) : new Ventana(
            Numero(XMin.Text, "El tiempo mínimo"), Numero(XMax.Text, "El tiempo máximo"),
            Numero(YMin.Text, "La temperatura mínima"), Numero(YMax.Text, "La temperatura máxima"));
        vista.Validar();
        puntos = serie;
        limites = vista;
        XMin.Text = Formato(vista.XMin);
        XMax.Text = Formato(vista.XMax);
        YMin.Text = Formato(vista.YMin);
        YMax.Text = Formato(vista.YMax);
        ChartTitle.Text = t.Nombre;
        Summary.Text = $"{t.NFases} fases   ·   {Formato(t.Duracion)} u. t.   ·   " +
            $"Rango con inicio incluido {Formato(serie.Min(p => p.Temperatura))}–{Formato(serie.Max(p => p.Temperatura))} °C";
        Grafica.Render(Plot, serie, vista);
        Informar("Perfil dibujado. Los cambios se guardan al pulsar Guardar.");
        return new Perfil(t.Nombre, t.ToString(), inicial);
    }

    private void LoadProfile(object sender, SelectionChangedEventArgs e)
    {
        if (SavedProfiles.SelectedItem is not string key || !perfiles.TryGetValue(key, out var p)) return;
        ProfileName.Text = p.Nombre;
        Stages.Text = p.Fases;
        Initial.Text = Formato(p.Inicial);
        Intentar(() => { Dibujar(true); Informar("Perfil recuperado."); });
    }

    private void SaveClick(object sender, RoutedEventArgs e) => Intentar(() =>
    {
        Perfil perfil = Dibujar(true);
        var actuales = Catalogo.Cargar(ruta);
        string pregunta = actuales.ContainsKey(perfil.Nombre)
            ? $"¿Sustituir el perfil «{perfil.Nombre}»?"
            : $"¿Guardar el perfil «{perfil.Nombre}»?";
        if (MessageBox.Show(this, pregunta, "PhasePlot", MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            Informar("Guardado cancelado.");
            return;
        }
        actuales[perfil.Nombre] = perfil;
        Catalogo.Guardar(ruta, actuales.Values);
        RefrescarLista();
        Informar("Perfil guardado en el catálogo local.");
    });

    private void ExportClick(object sender, RoutedEventArgs e) => Intentar(() =>
    {
        var perfil = Dibujar(true);
        var dialogo = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "perfil.csv" };
        if (dialogo.ShowDialog(this) != true) return;
        File.WriteAllText(dialogo.FileName, perfil.Leer().Csv(perfil.Inicial));
        Informar("Se ha exportado el perfil completo.");
    });

    private void FitClick(object sender, RoutedEventArgs e) => Intentar(() => Dibujar(true));
    private void LimitsClick(object sender, RoutedEventArgs e) => Intentar(() => Dibujar(false));
    private void PlotResized(object sender, SizeChangedEventArgs e)
    {
        if (puntos is not null && limites is not null) Grafica.Render(Plot, puntos, limites);
    }
}
