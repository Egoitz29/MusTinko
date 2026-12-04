# Base de datos para entrenar los bots (mus original)

Solo mus original: las partidas del modo Mañas no se guardan.

## Generar partidas entre bots

Desde `Herramientas/SimuladorMus` (hace falta el SDK de .NET 8):

```
dotnet run -c Release -- basedatos 1000000
```

- Guarda lotes comprimidos de 5.000 partidas en `Entrenamiento/BaseDatos/lote_000001.jsonl.gz`, `lote_000002…`
- Si se corta, vuelve a lanzarlo: los lotes que ya existen se saltan.
- Para añadir más otro día sin repetir partidas, indica el lote por el que empezar:
  `dotnet run -c Release -- basedatos 1000000 ../../Entrenamiento/BaseDatos 201`
- Bots que juegan: Probabilista 35 %, Entrenado 20 %, Equilibrado, Agresivo, Prudente y SinSenales 10 % cada uno, Aleatorio 5 %.
- Referencia: 10.000 partidas tardan unos 5 s con 4 núcleos y ocupan unos 27 MB (unas 940.000 decisiones).

La carpeta `BaseDatos/` no se sube a Git.

## Formato

Una línea JSON por decisión: cartas, fase, marcador, envite, señas, historial de la mano,
jugadas posibles (`legales`) y la elegida (`accionTipo`, `accionValor`), más:

- `recompensaMano`: tantos ganados menos perdidos por su pareja en esa mano.
- `resultadoPartida`: 1 si su pareja ganó la partida, -1 si perdió, 0 si no acabó.

## Partidas reales (online)

El anfitrión guarda las suyas en `decisiones_online.jsonl`, dentro de la carpeta de datos de Unity
(en Windows: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Mus TINKO`). Ahí cada mano se escribe
al terminar con `"resultadoPartida":0`, y al final de la partida hay una línea
`"tipo":"finPartida"` con `parejaGanadora`, para unirlas por el campo `partida`.
