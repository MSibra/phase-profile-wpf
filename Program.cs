using System.Globalization;
using PhasePlot.Core;

static void Igual<T>(T esperado, T real)
{
    if (!EqualityComparer<T>.Default.Equals(esperado, real))
        throw new Exception($"Se esperaba {esperado} y se obtuvo {real}.");
}

static void Rechaza<T>(Action accion) where T : Exception
{
    try { accion(); }
    catch (T) { return; }
    throw new Exception($"Faltó {typeof(T).Name}.");
}

static Tratamiento Parse(string fases) => Tratamiento.FromString(" Ejemplo ", fases);

static void ConCatalogo(Action<string> prueba)
{
    var carpeta = Directory.CreateTempSubdirectory("phaseplot-");
    try { prueba(Path.Combine(carpeta.FullName, "perfiles.json")); }
    finally { carpeta.Delete(true); }
}

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");
var ejemplo = Parse("200,60+200,40+450,80+450,40+80,80");
var puntos = ejemplo.Puntos(20);
var perfil = new Perfil("Ejemplo", ejemplo.ToString(), 20);
var pruebas = new (string Nombre, Action Probar)[]
{
    ("nombre", () => Igual("Ejemplo", ejemplo.Nombre)),
    ("fases", () => Igual(5, ejemplo.NFases)),
    ("duración", () => Igual(300m, ejemplo.Duracion)),
    ("extremos finales", () => Igual((80m, 450m), (ejemplo.TemperaturaMin, ejemplo.TemperaturaMax))),
    ("inicio independiente", () => Igual(new Punto(0, 20), puntos[0])),
    ("tiempos acumulados", () => Igual(new Punto(180, 450), puntos[3])),
    ("último punto", () => Igual(new Punto(300, 80), puntos[^1])),
    ("cotas inclusivas", () => Igual("0,20+1500,10000", Parse("0,20+1500,10000").ToString())),
    ("decimales es-ES", () => Igual("150.5,20.25", Parse(" 150.50 , 20.25 ").ToString())),
    ("ida y vuelta", () => Igual(ejemplo.ToString(), Parse(ejemplo.ToString()).ToString())),
    ("nombre vacío", () => Rechaza<FormatException>(() => Tratamiento.FromString(" ", "120,45"))),
    ("sin fases", () => Rechaza<FormatException>(() => Parse(""))),
    ("campo ausente", () => Rechaza<FormatException>(() => Parse("15"))),
    ("tres campos", () => Rechaza<FormatException>(() => Parse("45,5,21"))),
    ("separador final", () => Rechaza<FormatException>(() => Parse("25,25+"))),
    ("no finito", () => Rechaza<FormatException>(() => Parse("NaN,25"))),
    ("duración baja", () => Rechaza<FormatException>(() => Parse("200,19.99"))),
    ("duración alta", () => Rechaza<FormatException>(() => Parse("200,10001"))),
    ("temperatura baja", () => Rechaza<FormatException>(() => Parse("-1,21"))),
    ("temperatura alta", () => Rechaza<FormatException>(() => Parse("1501,21"))),
    ("inicio inválido", () => Rechaza<FormatException>(() => ejemplo.Puntos(-1))),
    ("eje X vacío", () => Rechaza<FormatException>(() => new Ventana(1, 1, 0, 5).Validar())),
    ("eje Y invertido", () => Rechaza<FormatException>(() => new Ventana(0, 1, 4, 3).Validar())),
    ("escalado", () => Igual((0.5, 0.75), new Ventana(10, 30, 0, 100).Normalizar(new Punto(20, 25)))),
    ("autoajuste", () => Igual(new Ventana(0, 300, 0, 500), Ventana.Ajustada(puntos))),
    ("CSV", () => Igual("tiempo_acumulado,temperatura_final\n0,20\n30,90.5\n", Parse("90.5,30").Csv(20))),
    ("guardar y cargar", () => ConCatalogo(ruta =>
    {
        Catalogo.Guardar(ruta, new[] { perfil });
        Igual(perfil, Catalogo.Cargar(ruta)["EJEMPLO"]);
    })),
    ("rechazar duplicados y conservar archivo", () => ConCatalogo(ruta =>
    {
        Catalogo.Guardar(ruta, new[] { perfil });
        Rechaza<InvalidDataException>(() => Catalogo.Guardar(ruta, new[] { perfil, perfil with { Nombre = "ejemplo" } }));
        Igual(perfil, Catalogo.Cargar(ruta)["Ejemplo"]);
    })),
    ("reemplazo", () => ConCatalogo(ruta =>
    {
        Catalogo.Guardar(ruta, new[] { perfil });
        Catalogo.Guardar(ruta, new[] { perfil with { Inicial = 32m } });
        Igual(32m, Catalogo.Cargar(ruta)["ejemplo"].Inicial);
    }))
};
int errores = 0;
foreach (var prueba in pruebas)
{
    try { prueba.Probar(); Console.WriteLine($"OK  {prueba.Nombre}"); }
    catch (Exception ex) { errores++; Console.Error.WriteLine($"ERROR  {prueba.Nombre} — {ex.Message}"); }
}
Console.WriteLine($"{pruebas.Length - errores}/{pruebas.Length} correctas");
return errores == 0 ? 0 : 1;
