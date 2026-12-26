using System.Globalization;
using System.Text;

namespace PhasePlot.Core;

public sealed class Fase
{
    public decimal Temperatura { get; }
    public decimal Tiempo { get; }

    public Fase(decimal temperatura, decimal tiempo)
    {
        if (temperatura is < 0 or > 1500)
            throw new ArgumentOutOfRangeException(nameof(temperatura), "La temperatura debe estar entre 0 y 1500.");
        if (tiempo is < 20 or > 10000)
            throw new ArgumentOutOfRangeException(nameof(tiempo), "La duración debe estar entre 20 y 10000.");
        Temperatura = temperatura;
        Tiempo = tiempo;
    }
}

public readonly record struct Punto(decimal Tiempo, decimal Temperatura);

public sealed class Tratamiento
{
    public string Nombre { get; }
    public IReadOnlyList<Fase> Fases { get; }
    public int NFases => Fases.Count;
    public decimal Duracion => Fases.Sum(f => f.Tiempo);
    public decimal TemperaturaMax => Fases.Max(f => f.Temperatura);
    public decimal TemperaturaMin => Fases.Min(f => f.Temperatura);

    private Tratamiento(string nombre, List<Fase> fases)
    {
        Nombre = nombre;
        Fases = fases.AsReadOnly();
    }

    public static string Formato(decimal numero) =>
        numero.ToString("0.############################", CultureInfo.InvariantCulture);

    public static decimal Numero(string texto, string campo)
    {
        const NumberStyles opciones = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (!decimal.TryParse(texto.Trim(), opciones, CultureInfo.InvariantCulture, out decimal valor))
            throw new FormatException($"{campo} requiere un número sin separador de miles y con punto decimal.");
        return valor;
    }

    // Cada par representa una temperatura FINAL y una duración RELATIVA.
    public static Tratamiento FromString(string nombre, string texto)
    {
        if (string.IsNullOrWhiteSpace(nombre)) throw new FormatException("Escribe un nombre para el perfil.");
        if (string.IsNullOrWhiteSpace(texto)) throw new FormatException("Introduce al menos una fase.");
        var fases = new List<Fase>();
        foreach (string fragmento in texto.Split('+'))
        {
            int n = fases.Count + 1;
            var campos = fragmento.Split(',');
            if (campos.Length != 2)
                throw new FormatException($"Fase {n}. Usa temperatura,duración (por ejemplo 150,60).");
            try
            {
                fases.Add(new Fase(Numero(campos[0], "La temperatura"), Numero(campos[1], "La duración")));
            }
            catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
            {
                throw new FormatException($"Fase {n}. {ex.Message}", ex);
            }
        }
        return new Tratamiento(nombre.Trim(), fases);
    }

    public override string ToString() =>
        string.Join("+", Fases.Select(f => $"{Formato(f.Temperatura)},{Formato(f.Tiempo)}"));

    public IReadOnlyList<Punto> Puntos(decimal inicial)
    {
        if (inicial is < 0 or > 1500) throw new FormatException("La temperatura inicial debe estar entre 0 y 1500.");
        var puntos = new List<Punto> { new(0, inicial) };
        decimal t = 0;
        foreach (var fase in Fases)
        {
            t += fase.Tiempo;
            puntos.Add(new Punto(t, fase.Temperatura));
        }
        return puntos.AsReadOnly();
    }

    public string Csv(decimal inicial)
    {
        var csv = new StringBuilder("tiempo_acumulado,temperatura_final\n");
        foreach (var punto in Puntos(inicial))
            csv.Append(Formato(punto.Tiempo)).Append(',').Append(Formato(punto.Temperatura)).Append('\n');
        return csv.ToString();
    }
}

public sealed record Ventana(decimal XMin, decimal XMax, decimal YMin, decimal YMax)
{
    public void Validar()
    {
        if (XMin >= XMax || YMin >= YMax)
            throw new FormatException("En cada eje el máximo debe superar al mínimo.");
        // Evita dominios degenerados al convertir las coordenadas del dibujo a double.
        if (XMin < -1_000_000_000m || XMax > 1_000_000_000m ||
            YMin < -1_000_000_000m || YMax > 1_000_000_000m ||
            XMax - XMin < 0.0001m || YMax - YMin < 0.0001m)
            throw new FormatException("Revisa la escala. Usa límites entre ±10⁹ y un intervalo mínimo de 0.0001.");
    }

    public static Ventana Ajustada(IReadOnlyList<Punto> puntos)
    {
        var techo = Math.Max(50m, Math.Ceiling(puntos.Max(p => p.Temperatura) * 1.1m / 50m) * 50m);
        return new Ventana(0, puntos[^1].Tiempo, 0, techo);
    }

    public (double X, double Y) Normalizar(Punto punto)
    {
        Validar();
        return ((double)((punto.Tiempo - XMin) / (XMax - XMin)),
                (double)((YMax - punto.Temperatura) / (YMax - YMin)));
    }
}
