# PhasePlot · Editor de perfiles por fases

Aplicación de escritorio en **C# y WPF** para describir un tratamiento térmico mediante una serie de fases, visualizar su evolución y exportar los puntos de la curva. El modelo es independiente de la interfaz gráfica. Los ejemplos son ficticios.

![Perfil de cinco fases con dos mesetas, generado por el visor](docs/profile.svg)

## Probarlo

- **Sin instalar nada**. Descarga [PhasePlot.html](PhasePlot.html) y ábrelo en el navegador. Elige uno de los tres ejemplos, modifica las fases, pulsa **Dibujar** y descarga el CSV. Funciona sin conexión.
- **Aplicación de Windows**. Con el SDK de .NET 8 instalado, descomprime el repositorio y ejecuta [INICIAR.cmd](INICIAR.cmd). También puedes abrir [PhasePlot.sln](PhasePlot.sln) en Visual Studio con la carga de trabajo de escritorio .NET y seleccionar `PhasePlot.Wpf` como proyecto de inicio.

Para compilar desde la raíz y ejecutar la versión WPF en Windows se pueden usar estos comandos.

```powershell
dotnet build PhasePlot.sln -c Release
dotnet run --project src/PhasePlot.Wpf -c Release --no-build
```

La versión WPF añade un catálogo local y control manual de los dos ejes. El visor HTML es una implementación independiente en JavaScript para explorar el ejemplo. No comparte el catálogo de Windows.

## Interpretar una curva

Cada par contiene la **temperatura final y la duración de la fase**. La coma separa ambos campos, el signo `+` separa las fases y el punto marca los decimales. Por ejemplo, `125.5,40` indica una temperatura final de 125,5 °C después de 40 unidades de tiempo. Cada duración se suma al tiempo de las fases anteriores.

Con una temperatura inicial de 20 °C, el ejemplo de la gráfica se escribe así.

```text
200,60+200,40+450,80+450,40+80,80
```

| Fase | Duración | Tiempo acumulado | Temperatura al final |
| --- | ---: | ---: | ---: |
| Inicio | — | 0 | 20 °C |
| 1 | 60 | 60 | 200 °C |
| 2 | 40 | 100 | 200 °C |
| 3 | 80 | 180 | 450 °C |
| 4 | 40 | 220 | 450 °C |
| 5 | 80 | 300 | 80 °C |

Las fases 2 y 4 mantienen constante la temperatura. La aplicación une los puntos mediante segmentos rectos. El tiempo se expresa en unidades genéricas porque la entrada no especifica segundos ni minutos.

## Uso en Windows

1. Introduce el nombre, la temperatura inicial y las fases. Pulsa **Dibujar y ajustar** para mostrar el perfil completo.
2. Para ampliar una región, introduce los límites de tiempo y temperatura. Pulsa **Aplicar límites**. Cada máximo debe superar al mínimo de su eje.
3. Pulsa **Guardar** y confirma la operación. Los perfiles se guardan en `%LOCALAPPDATA%\PhasePlot\profiles.json`. Un nombre ya existente actualiza el perfil con confirmación. El catálogo no distingue mayúsculas de minúsculas.
4. Selecciona un perfil guardado para recuperar sus fases y su temperatura inicial. Al cambiar de perfil se sustituyen los campos de edición. Guarda antes cualquier cambio que quieras conservar.
5. Pulsa **Exportar CSV** para guardar la curva completa, incluido el punto inicial. Tanto el guardado como la exportación reajustan la vista.

## Diseño

| Componente | Responsabilidad |
| --- | --- |
| [Fase y Tratamiento](src/PhasePlot.Core/Tratamiento.cs) | Validación, conversión desde y hacia texto, cálculo de puntos, normalización de coordenadas y CSV. |
| [Catalogo](src/PhasePlot.Core/Catalogo.cs) | Lectura, validación y escritura del catálogo JSON mediante un archivo temporal. |
| [Interfaz XAML](src/PhasePlot.Wpf/MainWindow.xaml) y [eventos](src/PhasePlot.Wpf/MainWindow.xaml.cs) | Carga de perfiles, confirmaciones, mensajes de error y acciones de usuario. |
| [Grafica](src/PhasePlot.Wpf/Grafica.cs) | Representación en Canvas, escalado, recorte de la curva y redibujado al cambiar el tamaño. |

El modelo acepta temperaturas de 0 a 1500 y duraciones de 20 a 10000 por fase, con ambos extremos incluidos. Las propiedades `TemperaturaMin` y `TemperaturaMax` describen los finales de fase. El resumen de la gráfica también considera el punto inicial. En el ejemplo, la menor temperatura final es 80 °C y el mínimo de toda la curva es 20 °C.

## Verificación

El [conjunto de 29 pruebas de C#](tests/PhasePlot.Tests/Program.cs) se ejecuta como aplicación de consola con el SDK .NET 8. El [ensayo del visor](tests/check-preview.cjs) utiliza Node.js y simula los controles de entrada. Ambos devuelven un código de error si alguna comprobación falla.

```sh
dotnet run --project tests/PhasePlot.Tests -c Release
node tests/check-preview.cjs
```

El [flujo de integración continua](.github/workflows/check.yml) está configurado para compilar en Windows y ejecutar los dos conjuntos de comprobaciones. Para revisar la interfaz, comprueba el guardado y la cancelación, vuelve a abrir la aplicación, recupera el ejemplo y amplía el intervalo de 60 a 180. La primera meseta debe seguir visible hasta el tiempo 100.

El proyecto visualiza datos de entrada. No simula la respuesta física de un equipo ni envía señales de control.
