# Formato genérico de decisiones

Con qué datos aprende la herramienta de imitación del TFG. El formato no depende del mus: cada juego tiene un
adaptador que convierte su propio registro, y todo lo demás (entrenar, comparar, medir) solo conoce este formato.

```
registro del juego  →  adaptador  →  formato genérico  →  entrenamiento y métricas
(decisiones_online,    adaptador_     (este documento)
 BaseDatos de bots)    mus.py
```

El código está en `Herramientas/ImitacionMus`: `formato.py` (leer, escribir y validar) y `adaptador_mus.py`.
Solo hace falta Python 3, sin instalar nada más.

## Una línea por decisión

Es un JSONL (`.jsonl`, o `.jsonl.gz` comprimido) en UTF-8. Ejemplo recortado:

```json
{"v": 1, "juego": "mus", "partida": "online-81723", "turno": 12, "jugador": "j3f09c2a1b7d4",
 "situacion": "grande:responder",
 "estado": {"carta1": 1, "pares": "SinPares", "tantos_propios": 0, "mus_corrido": false,
            "historial": ["companero:mus:no_hay_mus", "rival_anterior:grande:envidar_3a5"]},
 "legales": ["quiero", "no_quiero", "subir_2", "ordago"],
 "accion": "no_quiero",
 "extra": {"mano": 2, "valor": 0}}
```

| Campo | Qué es |
|---|---|
| `v` | Versión del formato. Ahora, 1. |
| `juego` | Nombre del juego. |
| `partida` | Id de la partida. **La división entre entrenamiento y prueba se hace por este campo**, con partidas enteras. |
| `turno` | Orden de la decisión dentro de la partida, desde 0. Solo cuenta las decisiones que se guardan. |
| `jugador` | Quién decide. Siempre el mismo id para la misma persona. |
| `situacion` | Tipo de decisión, en un texto. Sirve para la referencia "acción más frecuente" y para comparar tendencias. |
| `estado` | Lo que sabía el jugador **al decidir**. Nunca lo que pasó después ni lo que no podía ver. |
| `legales` | Acciones posibles, dos o más. Si solo hay una, no hay decisión y no se guarda. |
| `accion` | La que eligió. Tiene que estar en `legales`. |
| `extra` | Opcional. Datos para consultar. **El modelo no los usa nunca.** |

Los valores de `estado` pueden ser de cinco tipos, y el tipo dice cómo se le dan al modelo:

| Tipo | Ejemplo | Entrada del modelo |
|---|---|---|
| Número | `"tantos_propios": 12` | Normalizado con la media y la desviación del entrenamiento |
| Sí/no | `"mus_corrido": false` | 0 o 1 |
| Texto | `"pares": "Duples"` | Una categoría (one-hot) |
| Lista de textos | `"historial": [...]` | Qué elementos aparecen, o la secuencia en orden |
| `null` | | No se sabe |

## Adaptador del mus

```
cd Herramientas/ImitacionMus
python adaptador_mus.py ../../Entrenamiento/Imitacion/bots.jsonl.gz ../../Entrenamiento/BaseDatos
python adaptador_mus.py ../../Entrenamiento/Imitacion/personas.jsonl.gz archivo_anfitrion1.jsonl archivo_anfitrion2.jsonl
python pruebas.py
```

Acepta varios archivos o carpetas a la vez y quita las líneas repetidas. Por eso se pueden juntar los registros de
varios anfitriones aunque alguno mande el suyo dos veces. `Entrenamiento/Imitacion/` no se sube a Git.

**Qué decisiones entran**
- De las mesas online, solo las de personas con permiso (las que tienen `idJugador`). Las de los bots de la mesa y las
  que se eligen solas por tiempo no entran como decisiones, pero sí aparecen en el historial de los demás.
- De la base de datos, las de los bots, con `jugador` = `bot:Agresivo`, `bot:Prudente`… Hacen de "jugadores falsos".
- Fuera: los descartes (no se estudian), las jugadas sin elección y las líneas del registro antiguo.
- Al terminar dice cuántas no ha usado y por qué.

**Acciones**
- `mus`, `no_hay_mus`, `pedrete`, `pasar`, `quiero`, `no_quiero` y `ordago`.
- Envites por tramos: `envidar_2`, `envidar_3a5`, `envidar_6a10` y `envidar_11mas`. Para subir, lo mismo con `subir_`.
  Se puede envidar cualquier cantidad, y con una acción por cada una habría muy pocos ejemplos. La cantidad exacta está en `extra.valor`.
- El registro del juego solo apunta el envite de 2 como posible. El adaptador añade los demás tramos que permite el límite de tantos.

**Situaciones**
- `mus`, y cada lance (`grande`, `chica`, `pares`, `juego` o `punto`) con `:abrir`, `:responder` o `:responder_ordago`.
- La fuerza de la mano y el marcador no van aquí. Si hace falta cruzarlos, la evaluación los saca de `estado`.

**Estado**
- La mano: `carta1` a `carta4` (rango de 1 = as a 8 = rey, de menor a mayor, con el 2 como as y el 3 como rey), `pares` y `puntos_juego`.
- La partida: `posicion` (0 = mano, 3 = postre), `tantos_propios`, `tantos_rivales`, `limite`, `mus_corrido` y `ronda_mus`.
- El envite: `tantos_apostados` y `envida` (`nadie`, `nosotros` o `rivales`).
- Los demás: `senas_companero` y cuántas cartas descartó cada uno (`descartes_…`).
- `historial`: todo lo hablado en la mano, en orden, como `quién:dónde:qué`. Los jugadores se nombran desde el que decide
  (`yo`, `rival_siguiente`, `companero`, `rival_anterior`), para que no importe en qué silla esté.
  En el lance de juego pone siempre `juego`, aunque se juegue al punto.

## Adaptador del póker

`adaptador_poker.py` convierte manos sin límite en formato PHH. Las apuestas van por tramos del bote (`apostar_poca`, `_media`, `_bote`,
`_mas`, `_todo`) y las subidas, por veces la apuesta anterior (`subir_x2`, `_x3`, `_x4mas`, `_todo`). Una `partida` es una mesa y un día.
Nunca guarda las cartas propias. Sus pruebas están en `pruebas_poker.py`.

## Para añadir otro juego

1. Escribir un adaptador que convierta su registro en estas líneas.
2. Guardarlas con `formato.escribir`, que comprueba cada una.

Las pruebas incluyen una decisión de póker para asegurar que el formato no depende del mus.

## Límites

- Las señas que hace cada persona no se estudian. Solo se guardan las que recibe, como parte de lo que sabía.
- Los tramos de los envites son una decisión de partida. Se cambian en `TRAMOS`, en `adaptador_mus.py`, y obligan a volver a convertir.
- Si la aplicación se cierra mientras escribe, la última línea puede quedar cortada. Se salta y se cuenta.
