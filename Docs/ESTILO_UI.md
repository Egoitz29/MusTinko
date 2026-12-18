# Guía de estilo de la interfaz de MusTinko

Referencia obligatoria para cualquier pantalla, menú o panel nuevo o rediseñado.
Si algo no encaja con esta guía, se cambia la guía a propósito (y se dice por qué), no se improvisa en el código.

## 1. Idea y ambiente

**Una taberna vasca donde se juega al mus con la baraja española.** Cálida, de madera y papel, con humor (los Tinkos, la txapela, el puro) pero sin parecer un casino ni un juego de móvil barato.

- Tres palabras: **taberna, baraja, cercano**.
- Materiales: madera (paneles), papel/pergamino (naipes, formularios), latón/oro (lo importante y las monedas).
- Detrás de los menús se ve **la taberna de verdad** (`FondoTabernaMus`): la escena 3D desde el otro lado de la mesa, desenfocada, con un tinte cálido y oscuro, un haz de luz con motas de polvo y una viñeta. Nunca un fondo negro vacío; si no hay taberna en la escena, el color `Fondo menús`.
- Por las ventanas y la puerta de la taberna se ve **la noche** (`Mat_CieloNocheMus`, shader `MusTinko/CieloNoche`): montes, luna, estrellas y luces de caseríos. Nunca el cielo azul por defecto de Unity; cualquier escena nueva usa ese material como skybox.
- **Pantalla de inicio** (al abrir la app): sin el logo de Unity. Sale el logo de MusTinko (`Assets/Art/Splash/logo_mustinko.png`: «Mus» en crema sobre «TINKO» en oro, Alfa Slab, con dos ases de oros y copas) durante 2 s sobre el marrón `#291A0F`. Se cambia en *Project Settings → Player → Splash Image*; la maqueta está en `Docs/Maquetas/Splash/`.
- Los elementos de juego se tratan como **naipes**: tarjetas de papel con un pequeño giro (±0,6–1,2°) y una pinta en la esquina.
- Se habla de tú, cercano y con guiños vascos ("¡Kaixo!"), en frases cortas.

Lo que **no** queremos: degradados de neón, brillos de tragaperras, iconos planos genéricos de material design, fondos negros vacíos, más de un botón "gritando" a la vez.

## 2. Paleta

Todos están en `PaletaMus` (`Assets/Scripts/PaletaMus.cs`): se cogen siempre de ahí, nunca con un `new Color(...)` suelto. Usar **solo** estos.

| Nombre | Hex | Uso |
|---|---|---|
| Fondo menús | `#170F0A` | Color de reserva detrás de los menús, tinte de la viñeta y de la cámara del fondo |
| Madera (sprite `panel_madera`) | ≈ `#7A4A28` | Paneles secundarios, tarjetas sobre fondo oscuro |
| Madera oscura (sprite `panel_madera_oscura`) | ≈ `#3F2615` | Barra lateral, listas, columnas |
| Pergamino (sprite `panel_pergamino`) | ≈ `#EFE6CF` | Naipes de modo, formularios, avisos |
| **Crema** | `#FFF2D6` | Texto principal sobre madera |
| Crema apagada | `#D9C4A1` | Texto secundario sobre madera |
| **Tinta** | `#382414` | Texto sobre papel y botones `gris` |
| Tinta suave | `#594533` | Texto secundario sobre papel |
| **Oro** | `#FFCC4D` | Títulos de pantalla, cifras importantes, monedas |
| Contorno | `#1E120A` | Contorno del texto claro sobre madera |
| Verde | `#2E8540` | Victoria, "conectado", acción de aceptar |
| Rojo oscuro | `#B33B30` | Derrota, insignias, borde de un campo con error |
| Aviso | `#FFB080` | Errores y avisos escritos sobre madera, donde el rojo oscuro no se lee (`PaletaMus.Aviso` / `HexAviso`) |
| Pareja azul / clara | `#2B70A6` / `#7FB2E8` | La pareja de las sillas de abajo y arriba (como en la sala). La clara, para escribir sobre madera (`PaletaMus.ParejaAzul`, `ParejaAzulClara`) |
| Pareja roja / clara | `#B83329` / `#FF7F6B` | La pareja de las sillas de los lados. La clara, para escribir sobre madera (`PaletaMus.ParejaRoja`, `ParejaRojaClara`) |

Pintas de la baraja (esquina de los naipes): oros `#E3B33D`, copas `#B83329`, espadas `#2B70A6`, bastos `#2E6B3D`. Solo hay cuatro palos, así que cada naipe lleva el del color de su botón (`PaletaMus.PintaDeBoton`): dorado = oros, rojo = copas, azul = espadas, morado o verde = bastos.

Colores de jugador (`ColoresJugadoresMus.Hex`): lila `#B88CF0`, mostaza `#D9AE1F`, menta `#74E0A6`, coral `#FF7F6B`. Solo para identificar a personas (caras, sillas), nunca para decorar.

Reglas:
- Texto claro sobre madera, texto tinta sobre papel. Nunca crema sobre papel ni tinta sobre madera.
- Contraste mínimo 4,5:1 para texto normal. Crema apagada sobre madera clara no llega: usarla solo sobre madera oscura.
- Oro es escaso: un título por pantalla y las cifras clave. Si todo es oro, nada destaca.

## 3. Tipografía

| Papel | Fuente | Dónde |
|---|---|---|
| Títulos | **Alfa Slab One** (`fuenteTitulos`, parámetro `titulo: true`) | Títulos de pantalla y de tarjeta, cifras grandes, botones |
| Textos | **Bitter** (`fuenteTextos`) | Todo lo demás |
| Cartel especial | Pirata One | Solo trailer y momentos muy puntuales (órdago), nunca en menús |

Escala de tamaños (en unidades del marco de 1880×1000), en `EscalaLetraMus` (`Assets/Scripts/EscalaLetraMus.cs`). **Solo estos cinco:**

| Rol | Tamaño | Fuente |
|---|---|---|
| Título de pantalla | 62 | Alfa Slab, Oro |
| Título de tarjeta / sección | 44 | Alfa Slab |
| Botón, chip y cifra pequeña | 28 | Alfa Slab (lo pone `Boton`) |
| Texto | 26 | Bitter |
| Texto pequeño / detalle | 22 | Bitter, color apagado |

Nada por debajo de 22 salvo créditos legales (`EscalaLetraMus.Legal`, 18). Las cifras grandes (monedas, estadísticas, código de amigo, puesto) van a 44. Ver el apartado 6 sobre lo que estos tamaños significan en un iPhone.

- Mayúsculas solo en botones, chips y sellos. Los títulos van en tipo frase ("Salas por Internet").
- **Siempre con tildes y eñes**: "Clasificación", "Código", "Añadir", "Últimas", "Mínimo", "mañana", "señas". Alfa Slab y Bitter las tienen.

## 4. Espaciado y rejilla

- Marco del menú: 1880×1000, barra lateral 300 y contenido 1560 (`contenidoMenu`).
- Contenido: columna principal de 1110 + hueco de 20 + columna lateral de 430.
- Espaciado en múltiplos de **8**: 8, 16, 24, 32, 48. El margen interior de los paneles es 24–28.
- Hueco entre tarjetas: 16–20. Entre secciones: 32 o más.
- Alinear al píxel con la rejilla: nada a 14, 22 o 46 "porque cabía".

## 5. Componentes

Todos se construyen con las piezas que ya existen; no crear sprites ni estilos paralelos.

- **Panel**: `Caja(..., "panel_madera" | "panel_madera_oscura" | "panel_pergamino")`. Como máximo dos niveles de panel anidados.
- **Botón**: `BotonEn(...)`, sprite `boton_<color>` con su `_pulsado`. Significado fijo de los colores:
  - `dorado`: **la** acción principal de la pantalla (una sola por pantalla).
  - `verde`: aceptar, entrar, unirse, reclamar.
  - `rojo`: rechazar, salir, peligro.
  - `morado`: social y personaje (invitar, taquilla, mi personaje).
  - `azul`: aprender, información, código.
  - `gris` (papel): secundario y pestañas sin elegir. `naranja`: pestaña o chip elegido (`PintarPestana`).
- **Naipe de modo**: `CrearTarjetaModo`, en pergamino, un poco girado y con la pinta del color de su botón.
- **Chip/filtro**: `Chips` y `PintarChips`; gris sin elegir, naranja elegido.
- **Cara**: `Circulo` con la inicial y el color del jugador.
- **Barra de progreso**: `Barra` y `Llenar` (`barra_nosotros` o `barra_ellos`).
- **Placa**: sprite `placa` teñido para etiquetas (rango, "AMIGO", resultado).
- **Icono**: `IconosMus.Sprite(IconoMus.X)`, de una sola tinta y dibujado por código (`Assets/Scripts/Online/IconosMus.cs`); se tiñe con el color del texto al que acompaña. Uno por pantalla: Inicio = naipe, Salas = puerta, Perfil = txapela, Amigos = dos vasos, Clasificación = copa, Misma WiFi = farol, Taquilla = percha. Las señas del móvil tienen los suyos (corona, moneda, naipes, ojo cerrado; ver «Señas en el móvil»). Un icono nuevo se añade ahí con el mismo grosor de trazo, no como sprite suelto.
- **Podio** (Clasificación): escalones de `panel_madera` con una medalla redonda de oro, plata o bronce (`PaletaMus.Oro`, `Plata`, `Bronce`) y el número; la cara lleva un aro del mismo color y tu nombre va en oro. Al entrar suben del 3.º al 1.º y el ganador se lleva un pop y unos destellos.
- **Carné de socio** (Perfil): pergamino con cabecera de madera ("Peña Mus TINKO · CARNÉ DE SOCIO · Nº …"), la cara en un marco de madera y el rango como **sello** de goma (`CrearSello` y `PintarSello`): dos aros y el nombre en mayúsculas, girado -14° y con la tinta del color del rango algo oscurecida. Sobre el carné todo va en tinta y sin contorno.
- **Insignia**: círculo rojo oscuro con número blanco, arriba a la derecha del botón.
- **Campo de texto**: `Campo` (pergamino con tinta).
- **Chapas de la mesa** (lo que dice cada jugador: "2 MÁS", "PASO", "QUIERO"…): ya no hay bocadillos flotando sobre las cabezas. Cada jugador tiene una **plaquita de `panel_madera_oscura` de pie en el borde de la mesa**, delante de él, vuelta hacia ti y echada unos 30° hacia atrás, con un punto del color del jugador y el texto en mayúsculas, Alfa Slab 44 y crema. Va un poco torcida (±1,2°), como un naipe. Al aparecer cae sobre la mesa con un pequeño rebote (con "Reducir movimiento", solo aparece). Está en `VistaMesaOnlineMus.Chapas.cs`. Si se desmarca `chapasEnLaMesa`, vuelven los bocadillos de antes.
- **Tira de lo dicho**: mientras miras tus cartas no se ven ni chapas ni bocadillos (taparían las cartas). Lo que dicen los demás sale en una fila de pastillas de madera oscura, centrada debajo de "LEVANTA LA CABEZA": nombre en el color del jugador y lo dicho en crema, Alfa Slab 28 (40 en el móvil). Lo tuyo no sale: ya lo sabes.
- **Minimapa** (`VistaMesaOnlineMus.Minimapa.cs`): arriba a la derecha, separado 20 del borde y debajo del ojo (móvil) o de ZOOM (ordenador), con 14 de hueco. Escala 0,6 en el móvil y 0,85 en el ordenador, para dejar ver la mesa.
- **Señas en el móvil** (`CrearFilaSenasMovil`): no hay botón SEÑAS ni panel que abrir. Es una fila de `panel_madera_oscura` centrada abajo, justo encima de la tarjeta del turno (y del selector de envite si está), o abajo del todo si no te toca. Sin título ni textos de ayuda: lleva **solo las señas que te dejan tus cartas**, como **chapas redondas** de 120 (44 pt en el iPhone) con el nombre debajo en Alfa Slab 28 crema:
  - La chapa es un disco con bisel y brillo (`IconosMus.Chapa()`, en grises y teñido) dentro de un aro de `Contorno`. Verde (`PaletaMus.Verde`) con el icono en crema y una sombra suave; **dorada** (`PaletaMus.Oros`) con el icono en tinta cuando es buen momento (os miráis y los rivales miran sus cartas). Si aún no puedes hacerla, se apaga hacia la madera oscura y el icono queda a medias.
  - Iconos (`IconosMus`): 31 = la cifra "31" (Alfa Slab 56, la única cifra fuera de la escala, porque hace de icono), DUPLES = dos naipes (`Naipes`), REYES = corona (`Corona`), ASES = el oro de la baraja (`Moneda`), CIEGO = ojo cerrado (`OjoCerrado`).
  - Dos o tres reyes o ases llevan un **numerito** abajo a la derecha: círculo de madera oscura con aro de contorno y la cifra en oro (Alfa Slab 28). Debajo pone solo "REYES" o "ASES".
  - Si no tienes ninguna o es mus corrido, la fila no sale.
- **Opciones de la sala** (panel "ELIGE TU SILLA"): interruptores de 300 × 58 que solo toca quien creó la sala; los demás los ven apagados para saber cómo se juega. "MODO: MUS NORMAL / MUS CON MAÑAS" va arriba a la derecha (ahora oculto: Mus con Mañas está desactivado; se activa con "Mañas Activadas" en el Inspector de `VistaMesaOnlineMus`, y entonces vuelven el botón y su naipe en Inicio); "CON SEÑAS / SIN SEÑAS" va en la esquina de arriba a la derecha del dibujo de la mesa (donde no hay etiquetas de sillas). Lo normal va en `gris` y el cambio elegido como chip elegido (`naranja`; Mañas, por ser un modo aparte, en `dorado`). Sin señas no sale la fila de señas en toda la partida.
- **Tanteo de la mano** (`VistaMesaOnlineMus.Tanteo.cs`, maqueta en `Docs/Maquetas/Tanteo/`): una hoja de `panel_madera_oscura` de 1720 × 920, como la pantalla final de una mano de póker. Las parejas no son "nosotros/ellos" sino **pareja azul** y **pareja roja** (los colores de las sillas). No hay titular de quién "gana la mano": en el mus se gana el juego, no la mano.
  - **Cabecera** (24-136): "A 40 TANTOS" (28, crema apagada) y "Tanteo de la mano" (44, oro); al acabar la partida, el resultado. A la derecha, un marcador por pareja (520 × 112): nombre en su color claro, chapita con lo sumado en esta mano, "TU PAREJA" en la tuya, el total a 44 y una barra donde lo de esta mano sale en el tono claro.
  - **Cartas** (168-598): una columna de 806 por pareja, un jugador por fila de 176: franja de la pareja, cara de 48, nombre (28, color del jugador) y debajo "tú · pareja · rival · bot · mano" (22), las cuatro cartas a 58 × 91 y hasta tres etiquetas de 284 × 40 (Alfa 22). **Dorada** = un lance que ha ganado ese jugador, con su jugada ("GRANDE · REYES"); **gris** = lo que llevaba ("PAR DE SIETES", "PUNTO 25"). Las cartas que le han hecho ganar suben 8 y llevan marco de oro.
  - **Lances** (612-860): cuatro naipes de pergamino de 319 × 248 con el lance (28), los tantos (44) en el color de la pareja que se los lleva y debajo cómo se cobraron, una cosa por línea, y quién lo gana (26). A la derecha, SIGUIENTE MANO (verde) y VER LA MESA (gris), uno encima de otro.
  - Todas las cajas tienen medida fija, comprobada con la letra de verdad para los textos más largos ("MOSTAZA", "GRANDE · CABALLOS"). Si aun así algo no cabe (un nombre de persona muy largo), se encoge hasta 22 y, como mucho, se corta con puntos suspensivos; nunca se sale.
- **Chat de voz** (`VistaMesaOnlineMus.Voz.cs`, servicio `VozMus` con Unity Vivox): solo se ve si estás sentado con otra persona y "VOZ" está encendido en el Perfil.
  - **Botón del micro**: redondo, de 118 × 118 (44 pt en el iPhone), abajo a la izquierda, en la esquina (20, 20). Va en **naranja con el micro** si está abierto y en **gris con el micro tachado** si está cerrado o no hay permiso, como un chip. Mientras conecta se ve medio transparente.
  - **Quién habla**: un **aro verde** (`PaletaMus.Verde`) que late alrededor de su cara en el minimapa y alrededor de tu botón del micro cuando hablas tú. Con "Reducir movimiento" no late: se queda fijo. El verde se usa porque significa "conectado" y no choca con el aro dorado del turno.
  - **Silenciar a alguien**: se toca su cara en el minimapa (zona invisible de 160 alrededor de la cara). Sale una chapita redonda de madera oscura con el micro tachado en crema, abajo a la derecha de la cara, y un aviso de una línea. Al tocar tu propia cara se abre o se cierra tu micro.
  - Iconos `IconoMus.Micro` y `IconoMus.MicroTachado` en `IconosMus`.

## 6. Móvil e iOS (lo más importante)

El marco de 1880×1000 se escala para caber en la zona segura (`ZonaSeguraMus`). En un iPhone en horizontal (unos 390 pt de alto), **1 unidad del marco ≈ 0,37 pt**. Por tanto:

| En el marco | En un iPhone |
|---|---|
| botón de 70 de alto | ≈ 26 pt (Apple pide 44 pt) |
| texto de 22 | ≈ 8 pt (ilegible) |
| texto de 26 | ≈ 10 pt |

Reglas para que funcione en el móvil:
- Zona táctil mínima: **118 unidades de alto** (≈ 44 pt). Si el botón se ve más pequeño, ampliar su zona invisible.
- Texto mínimo en móvil: 40 unidades (≈ 15 pt).
- Una pantalla de móvil **no** cabe en el diseño de escritorio de tres columnas. Hacer menos cosas por pantalla, no encogerlas.
- Nada importante en las esquinas (notch, gestos). La zona segura ya está aplicada en `raizUI`.

### HUD de la partida en el móvil
- Está en `VistaMesaOnlineMus.HudMovil.cs`. En el ordenador se sigue usando el HUD grande de siempre.
- Arriba va una tira fina: el marcador **sin palabras** (cada pareja con los colores de sus dos jugadores, los tuyos a la izquierda y el tuyo con aro dorado) y los lances en pastillas que muestran su detalle al tocarlas.
- Abajo va una sola tarjeta de papel con la pregunta, la explicación (se abre y cierra tocando la pregunta), el tiempo y los botones.
- En el editor se elige en el menú **Mus TINKO → Probar HUD de móvil**, que viene activado. Se cambia con el juego parado y luego se le da a Play. Para que se vea como en el teléfono, pon la vista Game en una resolución de iPhone (por ejemplo 2556×1179).

## 7. Respuesta al tocar ("que se sienta bien")

Cada toque tiene que contestar por tres vías a la vez: **lo que se ve, lo que se oye y lo que se nota en la mano**. Todo suena y se siente a taberna: madera, naipes y amarracos (las piedrecitas o alubias con las que se cuentan los tantos), no pitidos electrónicos.

### Principios
- **Responder al bajar el dedo**, no al soltarlo, y en menos de 100 ms.
- **Ninguna animación bloquea**: se puede tocar otra cosa mientras termina.
- **La intensidad va con la importancia.** Botón normal: toque suave. Acción principal: más cuerpo. Premio: celebración. Si todo celebra, nada celebra.
- Cortas: de 0,08 a 0,2 s en botones y de 0,15 a 0,25 s entre pantallas. Solo los premios llegan a 1 s.
- Con `Time.unscaledDeltaTime`, porque el menú funciona aunque el juego esté en pausa.

### Botones
| Momento | Se ve | Se oye | Se nota (iOS) |
|---|---|---|---|
| Bajar el dedo | Se hunde: escala 0,94 y sprite `_pulsado` | — | Impacto ligero |
| Soltar encima | Rebota 1,04 → 1 (0,12 s) | "Toc" de madera; en `dorado`, clac de amarracos | Impacto medio solo en `dorado` |
| Arrastrar fuera y soltar | Vuelve a su tamaño sin hacer nada | — | — |
| Desactivado | Meneo lateral corto, sin hundirse | Golpe sordo | Aviso de error |

Un botón desactivado **dice por qué**: "SIN MONEDAS" hace parpadear el contador de monedas, y "Ponte un nombre" lleva al campo del nombre.

### Naipes de modo
- Al pulsar, el naipe **se endereza** (giro → 0°), sube un poco y su sombra crece, como al coger una carta de la mesa. Suena a carta.
- Al entrar en Inicio se **reparten** desde fuera, escalonados 0,04 s, con un "fsst" de carta cada uno. Solo la primera vez por sesión.
- "JUGAR YA" (y "PROBAR" de Mañas) **voltea el naipe**: se ve el reverso de baraja que lleva equipado el jugador y de ahí se pasa a la mesa (`AnimUIMus.Voltear`).
- Cada naipe es un soporte con sombra, papel y dorso (`CrearTarjetaModo`). Solo el de "Contra bots" lleva botón dorado; "Mus con Mañas" va en verde para no tener dos acciones principales. Con Mañas desactivado, la fila de abajo queda en dos naipes de 545 (Con amigos y Tutorial), como la de arriba.

### Esperas, listas vacías y errores
- Una lista sin filas nunca se queda en blanco ni dice solo "Cargando...": usa `EstadoListaMus` (`Assets/Scripts/Online/EstadoListaMus.cs`) con `Poner(estado, frase)`.
  - **Cargando**: tres cartas boca abajo, con el reverso del jugador, que se barajan (la de abajo sale en arco y vuelve encima).
  - **Vacío**: el icono de la pantalla en crema apagada y una frase que dice **qué hacer** ("¡Crea la tuya!"), no solo qué pasa.
  - **Error**: el mismo icono en color de aviso y el mensaje.
- Un campo con un dato que no vale (`MarcarCampoError`): se menea, el borde se pone rojo 1,2 s y se apaga, suena el golpe sordo, vibra como error, dice por qué y se queda listo para corregir.

### Navegación
- La pestaña elegida tiene una marca que **se desliza** hasta la nueva al cambiar, en vez de cambiar de golpe. En la barra lateral las pestañas no llevan papel: icono y texto en crema apagada sobre la madera, y la elegida en crema sobre la marca naranja (`PintarNavegacion`).
- Cambio de pantalla: la que sale se funde y la que entra llega desplazándose unas 40 unidades. Llega desde la derecha si se baja en la barra lateral (o se va a Misma WiFi) y desde la izquierda si se sube. Lo hace `IrA` con `AnimUIMus.Entrar` y `AnimUIMus.Salir`; la que sale ya no recibe toques mientras se funde.

### Monedas y premios (el momento más satisfactorio)
- Al reclamar el regalo o el reto, las **monedas vuelan** del botón al contador en arco, en grupos de 5 a 10. Se hace con `CobrarConMonedas(botón, cantidad)` (que usa `ParticulasUIMus.Monedas`) justo después de sumar las monedas: el contador no enseña las que siguen en el aire.
- Cada moneda que llega suena "tlin" y **cada una un poco más aguda**. Cada moneda da una vibración muy suave.
- El contador **sube rodando**, no salta al número final, y hace un "pop" (escala 1,15 → 1) al terminar.
- Reto cumplido: la barra se llena con un brillo que la recorre y cae un **sello** "¡CONSEGUIDO!" con un golpe seco.
- Subida de rango: la medalla nueva gira y brilla. Es lo único que puede tardar unos 1,5 s.

### Partículas en los menús
- Se hacen con `ParticulasUIMus` (`Assets/Scripts/Online/ParticulasUIMus.cs`), que pinta encima de cualquier panel y no bloquea los toques. Los `ParticleSystem` (`EfectosMus`) son solo para el mundo 3D: la mesa, los personajes y la taquilla.
- Cuatro efectos, siempre con los colores de la taberna (oro, crema y las pintas), nunca de neón:

| Efecto | Cuándo |
|---|---|
| `Destellos` | Algo valioso o recién ganado: la moneda al cobrar, una medalla nueva |
| `Chispas` | Reclamar o comprar: salen del botón pulsado |
| `Polvo` | Algo que cae o golpea: un sello, un naipe sobre la mesa |
| `Confeti` | Solo los premios gordos: reto cumplido, subida de rango, partida ganada |

- La intensidad va con la importancia: un regalo diario lleva chispas; el confeti se reserva para lo que pasa pocas veces. Como mucho, dos efectos a la vez.
- Con "Reducir movimiento" no vuela nada: salen menos partículas y se funden en su sitio.

### Social y pequeños avisos
- Insignia nueva: aparece con un pop (0 → 1,2 → 1) y late una vez, no sin parar.
- Amigo conectado: punto verde que "respira" muy despacio.
- Copiar código: el botón cambia a "¡COPIADO! ✓" durante 1,5 s.
- Invitación recibida: el aviso de pergamino baja desde arriba con un "fsst" de papel y una vibración de aviso.

### Esperas y errores
- Buscando salas: en lugar del texto "BUSCANDO...", unas cartas pequeñas que se barajan.
- Campo con error: meneo, borde rojo oscuro y el motivo debajo.
- Nada se queda "muerto": si algo tarda más de 0,3 s, se ve que está trabajando.

### Guiar sin explicar
- Si el jugador lleva unos 4 s sin tocar en Inicio, el botón dorado da **un pulso suave** (escala 1 → 1,05 → 1) cada 3 s. Se apaga en cuanto toca algo.
- Es la forma de decir "empieza por aquí" sin escribir un tutorial.

### Ajustes y accesibilidad
- Interruptores de **chat de voz**, **música**, **sonido** y **vibración** en el perfil, guardados en `PlayerPrefs` (`VozMus.Activo`, `MusicaMus.Activo`, `SonidosUIMus.Activo` y `VibracionMus.Activo`). Son cuatro chips de 184 × 56, separados 16, arriba a la derecha junto al título "Perfil" (VOZ, MÚSICA, SONIDO y VIBRACIÓN, de x = 776 a 1560): naranja encendido y gris apagado, como cualquier chip. Al encender uno se oye o se nota al momento, para que se sepa que funciona. MÚSICA apaga la música, el ambiente y las sintonías; SONIDO, los efectos.
- Respetar el modo silencio del iPhone y "Reducir movimiento" de iOS: sin rebotes ni vuelos, solo fundidos.

### Cómo se monta (para mantenerlo uniforme)
- Un solo componente para todos los botones (por ejemplo `BotonVivoMus`, con `IPointerDownHandler`/`IPointerUpHandler`) que se añada dentro de `Boton()`. Así cualquier botón nuevo ya responde sin hacer nada más.
- Un servicio de sonidos de interfaz (`SonidosUIMus`) con pocos sonidos: madera, carta, moneda, amarracos, sordo y éxito. Volúmenes y variaciones de tono pequeñas (±5 %) para que no canse.
- Vibración en iOS con un plugin nativo pequeño (`UIImpactFeedbackGenerator` / `UINotificationFeedbackGenerator`). `Handheld.Vibrate` es demasiado brusco y no se usa.
- Animaciones siempre con `AnimUIMus` (`Assets/Scripts/Online/AnimUIMus.cs`), sin librerías ni corrutinas sueltas: `Escalar`, `Rebotar`, `Pop` (insignias y sellos), `Latido` (pulso guía), `Desplazar`, `Entrar` y `Salir` (cambio de pantalla), `Sacudir` (desactivado o error), `Girar` (enderezar naipes) y `Fundir`. Crecen desde el centro aunque el pivote esté en una esquina, usan `unscaledDeltaTime`, una nueva sustituye a la anterior en el mismo elemento y, con "Reducir movimiento", solo se ven los fundidos. Duraciones de la guía en `AnimUIMus.Toque`, `.Pantalla` y `.Premio`.
- Medidor de FPS (`MedidorFpsMus`): pastilla de madera oscura arriba a la izquierda, debajo del marcador, sin recoger toques. Número en crema si va fluido, oro si va justo y aviso si va mal. Se enciende y apaga con F3; de serie solo en el editor y en versiones de desarrollo.
- Ya hechos: `BotonVivoMus`, `SonidosUIMus`, `VibracionMus` y `Assets/Plugins/iOS/VibracionMus.mm`.
- **Audios**: cada sonido es una carpeta en `Assets/Resources/UI_Tinko/Sonidos/` (`madera`, `carta`, `moneda`, `amarracos`, `sordo`, `exito`, `turno` y `reloj`) con varias tomas. Suena una al azar y nunca la misma dos veces seguidas. Casi todos son de los packs CC0 de Kenney; `turno` y `reloj` son propios (apartado 8). Todo tiene su crédito en `CREDITOS_SONIDOS.txt`. `Tocar` acepta un volumen para bajar un sonido en un sitio concreto (las chapas suenan al 45 %). Para añadir una toma, se copia a su carpeta y se apunta en los créditos; si falta una carpeta, ese sonido no suena y no da error.

| Sonido | Qué es | Cuándo |
|---|---|---|
| `madera` | Toc de madera | Botón normal; golpe de la mano en la mesa |
| `carta` | Carta que se desliza | Repartir, tirar una carta, naipes del menú, rótulo de lance |
| `moneda` | Tintineo de metal | Cada moneda que llega al contador |
| `amarracos` | Clac de fichas | Botón dorado; tu pareja gana un lance |
| `sordo` | Golpe sordo | Botón desactivado o campo con error |
| `exito` | Puñado de fichas | Llega la última moneda de un cobro (premios) |
| `turno` | "Toc, toc" de madera y un punteo de guitarra | Pasa a ser tu turno (con vibración ligera) |
| `reloj` | Tic seco de claves | Cada uno de los últimos 5 s de tu turno, un poco más agudo cada vez |

Además, cada chapa que cae en la mesa suena a `madera` flojito (tono 1,15, volumen 45 %).

## 8. Música y ambiente

La música es **de la taberna**, no de un casino ni de un videojuego: acordeón diatónico (trikitixa) con su segunda voz en terceras, guitarra española, contrabajo, violín y pandero. Es **original de MusTinko**: se compone en código y se graba con un banco de sonidos libre, así que no hay licencias que pagar ni créditos obligatorios.

### Qué suena y cuándo

| Pista | Qué es | Cuándo | Volumen |
|---|---|---|---|
| `menu` | "Kaixo, taberna": Sol mayor, 4/4, 104 ppm, alegre. Bucle de 88 s | Menús, taquilla y sala esperando a empezar | 0,50 |
| `mesa` | "Envido": vals tranquilo en Re mayor a 84 ppm. Bucle de 103 s | Con la partida empezada (también revisando manos) | 0,30 |
| `ambiente` | Murmullo de gente, vasos, jarras y chimenea. Bucle de 64 s | Siempre por debajo: 0,14 en el menú (la taberna se ve al fondo) y 0,34 en la mesa (estás dentro) | — |
| `victoria` | Sintonía con el acordeón arriba y pandero sacudido (7 s) | Tu pareja gana la partida (con vibración de éxito) | 0,85 |
| `derrota` | Bajada con guasa, no un drama (7 s) | Tu pareja pierde la partida | 0,75 |
| `ordago` | Redoble de timbal y golpe en seco (5,6 s) | Alguien echa un órdago (con golpe de madera y vibración fuerte) | 0,80 |

### Reglas de mezcla
- **La partida manda.** En la mesa la música baja a 0,30: se tiene que oír cada carta, cada chapa y a los compañeros por el chat de voz.
- **Cambio de pista con fundido cruzado** de 1,6 s y curva de potencia igual (en el cruce no sube el volumen). Al volver a una pista sigue por donde iba.
- **Las sintonías bajan la música** al 18 % en 0,15 s y la devuelven en 1,5 s un poco antes de que acabe su cola. El ambiente baja menos (al 60 %), para que la taberna no desaparezca.
- **Cuando alguien habla** por el chat de voz (`VozMus.AlguienHabla`), la música baja a la mitad mientras dure.
- **Si el jugador ya escucha su música** en el iPhone (Spotify, un podcast…), la nuestra no suena; el ambiente y los efectos sí (`Assets/Plugins/iOS/MusicaMus.mm`, con `secondaryAudioShouldBeSilencedHint`, como pide Apple). Unity usa la categoría de audio "Ambient", que respeta el interruptor de silencio.
- Todo con tiempo sin escalar: suena igual aunque el juego esté en pausa.
- Sonoridad igualada al generar (LUFS): menú −17, mesa −19, ambiente −21, sintonías −14 a −17, `turno` −18 y `reloj` −22; nada pasa de −1 dB. Así los volúmenes de esta tabla significan lo mismo para todas las pistas: si algo se oye alto o bajo, se toca aquí, no en el archivo.

### Cómo se monta
- Servicio `MusicaMus` (`Assets/Scripts/Online/MusicaMus.cs`): `MusicaMus.Poner(Pista)` (se puede llamar cada fotograma; solo actúa si cambia) y `MusicaMus.Tocar(Sintonia)`. Lo mueve un objeto `MusicaMus` que no se destruye al cambiar de escena, con dos fuentes para el cruce, una para el ambiente y otra para las sintonías.
- Qué pista toca y los momentos de la partida que se oyen están en `VistaMesaOnlineMus.Audio.cs` (`ActualizarAudio`, `OirTurno`, `OirReloj` y `OirOrdago`).
- Los audios están en `Assets/Resources/UI_Tinko/Musica/`, con su explicación en `CREDITOS_MUSICA.txt`. Bucles y ambiente se importan en *Streaming* (no ocupan memoria), las sintonías comprimidas en memoria y los efectos descomprimidos al cargar.
- **Para cambiar la música** se edita `Herramientas/AudioMus/musica.py` (melodías, acordes e instrumentos están escritos a mano) o `ambiente.py`, y se ejecuta `Herramientas/AudioMus/generar.sh`: compone, graba con FluidR3 GM, deja los bucles sin corte (la cola de reverberación se suma al principio), iguala la sonoridad y copia los OGG a su sitio. Los `.meta` no cambian.
- Una pista nueva: se añade en `musica.py` y `postproceso.py`, se mete en `MusicaMus.Pista` o `MusicaMus.Sintonia` con su volumen y se apunta en esta tabla.

## 9. Textos

- Cortos. Un naipe de modo: título de 1–3 palabras y una frase de máximo unas 12 palabras.
- Los botones dicen la acción: "JUGAR YA", "VER SALAS", "UNIRSE". Nada de "ACEPTAR" ni "OK" sin contexto.
- Los estados vacíos explican qué hacer: "No hay salas abiertas. ¡Crea la tuya!".

## 10. Lista de comprobación antes de dar algo por bueno

1. ¿Hay **una** acción principal clara (dorada) y se ve en menos de un segundo?
2. ¿Todos los colores y tamaños de letra salen de esta guía?
3. ¿Texto claro sobre madera y tinta sobre papel, con buen contraste?
4. ¿Tildes y eñes correctas?
5. ¿Se ha probado en 16:9, en iPhone (≈ 2,16:1) y en iPad (4:3)? ¿Algún texto se encoge por el autoajuste?
6. ¿Zonas táctiles de 44 pt o más en el iPhone?
7. ¿Estados vacío, cargando y error diseñados, no solo el estado "lleno"?
8. ¿Responde todo lo pulsable?
9. ¿Se ve como la taberna o como una aplicación genérica?
10. ¿Suena a taberna? ¿Lo nuevo tiene su sonido de la tabla del apartado 7, sin pitidos electrónicos, y la música se aparta si hace falta?

## 11. Deudas conocidas (diciembre 2026)

- El menú principal (`MenuNuevo.cs`) ya usa solo los cinco tamaños y lleva tildes. Faltan la sala, el creador, la taquilla y el HUD de la partida (`Salas.cs`, `Creador.cs`, `Taquilla.cs`, `Interfaz.cs`, `HudMovil.cs`): siguen con tamaños sueltos y algunos textos sin tildes.
- El fondo de taberna (`FondoTabernaMus`) solo está en el menú principal: la sala de espera (`fondoSalaUI`) sigue con el color liso.
- Los sprites `boton_verde` y `boton_morado` están cambiados: `boton_verde.png` es casi negro y `boton_morado.png` es verde. Por eso lo que el código pide en "verde" (aceptar, PROBAR, RECLAMAR) sale oscuro y lo "morado" (TAQUILLA, AMIGOS) sale verde.
