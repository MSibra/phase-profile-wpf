using System.Text.Json;

namespace PhasePlot.Core;

public sealed record Perfil(string Nombre, string Fases, decimal Inicial)
{
    public Tratamiento Leer()
    {
        var tratamiento = Tratamiento.FromString(Nombre, Fases);
        _ = tratamiento.Puntos(Inicial);
        return tratamiento;
    }
}

public static class Catalogo
{
    public static SortedDictionary<string, Perfil> Cargar(string ruta)
    {
        var perfiles = new SortedDictionary<string, Perfil>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(ruta)) return perfiles;
        var lista = JsonSerializer.Deserialize<Perfil[]>(File.ReadAllText(ruta))
                    ?? throw new InvalidDataException("Catálogo sin datos.");
        foreach (var perfil in lista)
        {
            if (perfil is null) throw new InvalidDataException("Perfil vacío.");
            var t = perfil.Leer();
            if (!perfiles.TryAdd(t.Nombre, new Perfil(t.Nombre, t.ToString(), perfil.Inicial)))
                throw new InvalidDataException($"Perfil repetido «{t.Nombre}».");
        }
        return perfiles;
    }

    public static void Guardar(string ruta, IEnumerable<Perfil> perfiles)
    {
        var lista = perfiles.ToArray();
        var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var perfil in lista)
            if (!nombres.Add(perfil.Leer().Nombre)) throw new InvalidDataException("Nombre repetido.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
        var temporal = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporal, JsonSerializer.Serialize(lista, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporal, ruta, true);
        }
        finally { File.Delete(temporal); }
    }
}
