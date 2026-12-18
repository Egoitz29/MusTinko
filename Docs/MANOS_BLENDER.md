# Tus manos con pose de Blender

Cómo se hacen las manos que sujetan tus cartas en primera persona, como en los juegos profesionales: **la pose se coloca a mano en Blender una vez** y el juego solo la pone delante de tus cartas. Ya no se doblan dedos por código.

## Cómo funciona

- Unity apunta cómo se ve tu abanico de cartas en la partida y escribe un script de Blender (`Herramientas/Blender/referencia_manos.py`).
- Ese script monta en Blender **tus cuatro cartas tal y como se ven**, la **cámara del jugador** y **dos manos** del asset Simple Hands para posar. También pone dos mangas y cuatro vacíos `Ref_*`.
- Tú colocas las manos mirando por esa cámara.
- `exportar_manos.py` congela la pose y la guarda en `Assets/Resources/Manos/ManosCartas.fbx`.
- En el juego, `PoseManosMus` encaja la pose en tu abanico con los vacíos `Ref_*` y la pinta con el color de las manoplas y mangas de tu Tinko.
- Si ese FBX no existe, se usan las manos de antes (`ManoHumanaMus`).

## Manos Tinko (variante D), sin posar a mano
El `ManosCartas.fbx` que hay ahora lo genera `Herramientas/Blender/manos_tinko_d.py`: manos de piel con 3 dedos gordos por detrás de tus cartas de fuera, el pulgar por delante, el antebrazo de piel, el rodete y la manga, que sale de la pantalla por las esquinas de abajo. Todo va en el FBX: `PoseManosMus` solo lo coloca y lo pinta (el rodete, algo más oscuro que la manga). Para regenerarlo:

```
blender -b --python Herramientas/Blender/manos_tinko_d.py -- Assets/Resources/Manos/ManosCartas.fbx [vista_previa.png]
```

El script toma la colocación de tus cartas de la escena Mesamus (`CartasMano3D`). Si la cambias, cambia también `CARTAS` en el script.
Las manos de los demás jugadores (`ManoHumanaMus`) también son Tinko. Con `ManoHumanaMus.manoTinko = false` vuelven las de Simple Hands.

La pose de antes, hecha a mano con los pasos de abajo, sigue en el historial de git.

## Pasos (posar a mano)

### 0. Instalar Blender (una vez)
Descarga Blender de blender.org (probado con la 5.3); es gratis. Ábrelo y cierra la ventana de bienvenida.

### 1. Sacar la referencia de Unity
1. En Unity, dale a **Play** y empieza una partida contra bots.
2. **Mira abajo a tus cartas**, como cuando juegas.
3. Menú **Mus TINKO → Manos → 1. Exportar referencia para Blender**.
4. Se abre la carpeta `Herramientas/Blender` con `referencia_manos.py`.

### 2. Montar la escena en Blender
1. En Blender, arriba, pestaña **Scripting**.
2. En el editor de texto: **Abrir** → `C:\MusTinko\Herramientas\Blender\referencia_manos.py`.
3. Pulsa el botón **▶ (Ejecutar script)**.
4. **Archivo → Guardar como** → `C:\MusTinko\Herramientas\Blender\manos.blend`.

Verás dos colecciones:
- **Referencia (no se exporta)**: las cartas y la cámara. No las toques.
- **Exportar**: las manos, las mangas y los vacíos `Ref_*`. **No muevas los `Ref_*`.**

### 3. Mirar por la cámara del jugador
- Vuelve a la pestaña **Layout**.
- Con el ratón sobre la vista 3D, pulsa **0 del teclado numérico** (o menú **Vista → Cámara**). Lo que ves es exactamente lo que verá el jugador.
- Pulsa **Z → Vista previa de material** para ver los colores.
- Para trabajar cómodo, abre una segunda vista 3D (o sal de la cámara con el ratón central) y vuelve a la cámara para comprobar.

### 4. Posar las manos
**Atajo: pose de partida.** Scripting → **Abrir** → `C:\MusTinko\Herramientas\Blender\pose_inicial.py` → **▶ Ejecutar**. Deja las manos sujetando las cartas (dedos detrás, pulgar delante, mangas en la muñeca). Desde ahí solo retocas; si te lías, vuelve a ejecutarlo.

**Colocar la mano entera** (modo Objeto):
- Clic en `ManoDerecha` → **G** mover, **R** girar, **S** escalar.
- Tras G o R puedes pulsar **X**, **Y** o **Z** para hacerlo solo en ese eje.
- Ponla detrás de las cartas y abajo, con la palma hacia las cartas.

**Doblar los dedos** (modo Pose):
- Con la mano seleccionada, **Ctrl+Tab** → modo Pose.
- Clic en un hueso de un dedo → **R** para girarlo. Pulsa **R R** para girarlo libre.
- Los huesos se llaman `Bone`, `Bone.001`… (el asset no les pone nombre). Qué es cada uno:

| Huesos | Parte |
|---|---|
| `Bone` | Muñeca |
| `Bone.001` | Palma |
| `Bone.002`, `Bone.003` | Pulgar |
| `Bone.004` a `Bone.006` | Índice |
| `Bone.007` a `Bone.009` | Corazón |
| `Bone.010` a `Bone.012` | Anular |
| `Bone.013` a `Bone.015` | Meñique |

- **Alt+R** deja el hueso como estaba.
- **Ctrl+Tab** otra vez para volver al modo Objeto.

**Cómo se sujetan unas cartas** (mira una foto de alguien con cartas en la mano como referencia):
- El **pulgar por delante**, pisando la parte baja de las cartas.
- El **índice, corazón, anular y meñique por detrás**, algo doblados. Solo asoman las puntas por los lados.
- La muñeca un poco girada hacia dentro.
- **Que ningún dedo atraviese una carta.** Mira por la cámara a menudo.

Haz lo mismo con `ManoIzquierda`, que es la derecha reflejada.

**Mangas:** mueve, gira y escala `MangaDerecha` y `MangaIzquierda` para que salgan de la muñeca hacia abajo y fuera de la cámara. Puedes cambiarlas por una malla mejor, pero su material tiene que seguir llamándose **Manga**. El de las manos, **Piel**.

Guarda (**Ctrl+S**) a menudo.

### 5. Exportar a Unity
1. Pestaña **Scripting** → **Abrir** → `C:\MusTinko\Herramientas\Blender\exportar_manos.py` → **▶ Ejecutar**.
2. El script guarda tu .blend, crea `Assets/Resources/Manos/ManosCartas.fbx` y vuelve a abrir tu .blend tal cual, con el esqueleto intacto para seguir retocando.

### 6. Verlo en el juego
- Vuelve a Unity: el FBX se importa solo.
- Dale a **Play** y mira tus cartas.
- Para retocar: cambia la pose en Blender, ejecuta otra vez `exportar_manos.py` y vuelve a darle a Play.

### Volver a las manos de antes
Menú **Mus TINKO → Manos → 2. Volver a las manos de siempre**. Borra el FBX.

## Si algo sale raro
| Qué pasa | Qué hacer |
|---|---|
| Las manos salen en otro sitio o giradas | ¿Has movido algún `Ref_*`? Vuelve a montar la referencia (paso 2) y copia la pose. |
| Se ven por dentro (transparentes por un lado) | Avisa a Claude: hay que dar la vuelta a las caras de esa mano. |
| No salen en el juego | Mira la Consola de Unity: si pone `[MANOS]`, dice qué falta. |
| Los colores no son los de tu Tinko | Los materiales tienen que llamarse `Piel` y `Manga`. |
| Si cambias cómo se colocan tus cartas en la escena | Repite desde el paso 1 para que la pose encaje con el abanico nuevo. |
