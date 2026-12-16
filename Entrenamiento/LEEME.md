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
  Si ya hay bot aprendido, también juega él (con un 5 % de jugadas al azar para explorar).
- Referencia: 10.000 partidas tardan unos 5 s con 4 núcleos y ocupan unos 27 MB (unas 940.000 decisiones).

La carpeta `BaseDatos/` no se sube a Git.

## Entrenar el bot aprendido

```
dotnet run -c Release -- aprender
```

Opciones: `aprender [épocas=4] [máx. decisiones=4000000] [neuronas=64] [partidas de evaluación=4000]`.
Con 8 millones de decisiones tarda unos 3 minutos y medio (4 núcleos).

1. Lee la base de datos, empezando por los lotes más nuevos.
2. Calcula, con la propia base de datos, las opciones de ganar la partida con cada marcador.
3. Entrena una red neuronal pequeña que predice cuánto cambian esas opciones con cada jugada
   (ganar o perder la partida en la mano, por ejemplo con un órdago, cuenta como el 100 %).
4. La enfrenta a los demás bots (y al bot aprendido que ya había).
5. **Solo la guarda si gana más de media que el bot que ya había.** El anterior queda en
   `Entrenamiento/BotAprendidoMus_anterior.txt`.

El bot se guarda en `Assets/Resources/Bots/BotAprendidoMus.txt` y la mesa de Unity lo usa
(casilla "Usar Bot Aprendido" de `PartidaOnlineMus`). En el modo Mañas usa el probabilista.

Para ver cómo juega el bot actual sin entrenar: `dotnet run -c Release -- evaluaraprendido 4000`

### Para mejorarlo: repetir el ciclo

```
dotnet run -c Release -- basedatos 100000 ../../Entrenamiento/BaseDatos 101
dotnet run -c Release -- aprender 4 8000000
```

Cambia el número del lote inicial (101, 121, 141…) cada vez para no repetir partidas.
Ojo: si en la base de datos hay demasiadas partidas del bot aprendido contra sí mismo, se
especializa en guerras de órdagos y empeora contra los demás; por eso el paso 5 no lo guarda.

### Resultados del bot actual (8.000 partidas contra cada uno)

| Rival        | Gana el aprendido |
|--------------|-------------------|
| Probabilista | 64,6 %            |
| Entrenado    | 55,5 %            |
| Equilibrado  | 58,8 %            |
| Agresivo     | 63,9 %            |
| Prudente     | 88,8 %            |

### El freno de los órdagos

La red echaba y quería órdagos con manos flojas, así que `FrenoOrdagosMus` (en `BotAprendidoMus.cs`) pide una mano mínima.
El valor es la probabilidad de ganar el lance contra cartas al azar. Quien echa un órdago no lleva cartas al azar, y por eso
para quererlo hay que pedir mucho más que un 75 %. Entre paréntesis, cuando los rivales están a punto de ganar y van por delante.

| | Antes | Ahora |
|---|---:|---:|
| Para echar un órdago | 85 % (70 %) | 97 % (80 %) |
| Para querer un órdago | 75 % (60 %) | 92 % (80 %) |
| Para querer 10 tantos o más | 75 % (60 %) | 85 % (70 %) |
| **Mesa de cuatro bots iguales** | | |
| Partidas que acaban por órdago | 60,7 % | 13,1 % |
| Partidas de una sola mano | 17,6 % | 6,6 % |
| Manos por partida | 3,7 | 4,4 |
| **Victorias** | | |
| Media contra los demás bots | 65,0 % | 66,4 % |
| Media contra los bots trampa | 88,5 % | 86,9 % |
| Contra el que echa órdagos de farol | 72,8 % | 62,9 % |

Lo que se pierde: al querer menos órdagos, un rival que los eche de farol saca más que antes, aunque sigue perdiendo.

Para probar otros valores: `dotnet run -c Release -- ordagos 8000 0.97/0.80/0.92/0.80/0.85/0.70`
(echar / echar apurado / querer / querer apurado / 10 tantos o más / 10 o más apurado; se pueden poner varios seguidos).

## Formato

Una línea JSON por decisión: cartas, fase, marcador, envite, señas, historial de la mano,
jugadas posibles (`legales`) y la elegida (`accionTipo`, `accionValor`), más:

- `recompensaMano`: tantos ganados menos perdidos por su pareja en esa mano.
- `resultadoPartida`: 1 si su pareja ganó la partida, -1 si perdió, 0 si no acabó.
- `puntosDespuesPropios`, `puntosDespuesRivales`, `ganaPartidaEnMano`: el marcador al acabar la mano
  y si la partida se decidió en ella (1 ganada, -1 perdida, 0 sigue).
- `estado`: lo que ve el bot aprendido, en el formato de `EstadoAprendidoMus` (lo usa el entrenamiento).

## Partidas reales (online)

El anfitrión guarda las suyas en `decisiones_online.jsonl`, dentro de la carpeta de datos de Unity
(en Windows: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Mus TINKO`). Ahí cada mano se escribe
al terminar con `"resultadoPartida":0`, y al final de la partida hay una línea
`"tipo":"finPartida"` con `parejaGanadora`, para unirlas por el campo `partida`.

Solo se guarda si todas las personas de la mesa han dado permiso para el estudio del TFG (chip DATOS del Perfil).
Las jugadas de personas llevan `"idJugador":"j…"`, su id anónimo, que sirve para juntar todo lo que ha hecho una misma persona
aunque cambie de silla o de mesa. Las de los bots y las que se eligen solas al acabarse el tiempo no llevan id.
Ver `Docs/TFG_DATOS.md`.

Para el TFG, estos registros se pasan a un formato que no depende del mus: ver `Docs/TFG_FORMATO.md`.
