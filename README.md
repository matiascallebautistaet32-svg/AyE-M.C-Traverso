# Copa de Penales

Un juego de tiros de penal para **MonoGame**, hecho en C#. Incluye una cancha y estadio dibujados en tiempo real, arquero móvil, marcador y torneo con cuartos de final, semifinal y gran final. Los gráficos se generan con formas, así que no hace falta descargar imágenes ni instalar contenido adicional.

## Requisitos

- .NET 8 SDK
- Windows, macOS o Linux

## Ejecutar

Desde la carpeta del proyecto:

```bash
dotnet run
```

## Controles

- **A / D** o **← / →**: apuntar.
- **W / S** o **↑ / ↓**: regular la potencia.
- **Espacio**: patear.
- **Enter**: continuar tras cada tanda o comenzar una nueva copa.
- **Escape**: salir.

Cada fase se decide en una tanda de cinco penales. Si ganas, avanzas a la siguiente ronda; si ganas la final, aparece **9/12/18**. Si pierdes, aparece **LUNA 6767**.
