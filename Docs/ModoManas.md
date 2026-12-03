# Mus Tinko — Modo «Mañas» (mus con mejoras)

> Documento de diseño, versión 0.1. Todas las cifras son **valores de partida**: los ajustarán
> las simulaciones con bots (sección 7). «Maña» es el nombre provisional de cada mejora.

## 1. La idea en una frase

Mus normal de 8 reyes, pero **en cada reparto cada jugador elige 1 maña entre 3** que le cambia
las reglas a su favor: en esa mano o para el resto del juego. Las mañas son públicas: elegirlas
es información... y por eso también sirve para farolear.

## 2. Pilares (lo que no se negocia)

1. **Sigue siendo mus.** Los cuatro lances, el mus, el descarte, los envites y el órdago no
   cambian. Una maña modifica una regla concreta, nunca el esqueleto.
2. **Cada maña se explica en una línea.** Si necesita un párrafo, está mal diseñada.
3. **Decidir, no tener suerte.** Se eligen después de ver tus cartas: la gracia es elegir la
   que encaja con tu mano y con lo que vas a querer contar.
4. **Elegir habla.** La elección es pública. Si coges «Medias Caras», todos sospechan que
   llevas medias. O eso quieres que crean.
5. **Sin bola de nieve.** Límite de mañas acumuladas, reinicio en cada juego y ayuda a la
   pareja que va perdiendo.
6. **Todo determinista y medible.** Cada maña tiene un único número ajustable («dial») para
   que los bots la equilibren sin tocar su texto.

## 3. Cómo funciona una mano

```
Reparto → FERIA (elegir maña) → Mus/Descarte → Grande → Chica → Pares → Juego/Punto → Recuento
```

**La Feria** (después de repartir, antes del mus):

- Cada jugador ve **3 mañas** sacadas al azar según su rareza y **elige 1** o pasa.
- Se elige por turno empezando por la mano, pero **en secreto**: nadie ve lo que han cogido
  los demás hasta que eligen los cuatro (en online, con tiempo límite de 15 s; si se agota, pasa).
- Al terminar, se ve sobre la mesa la maña que ha cogido cada uno (salvo las marcadas como
  *oculta*). Las 2 que no elegiste no se enseñan.

**Rareza de lo que sale en la Feria:**

| Rareza | Probabilidad por opción | Fuerza objetivo |
|---|---|---|
| Común | 65 % | pequeña ventaja, casi siempre útil |
| Rara | 28 % | ventaja clara pero condicionada |
| Legendaria | 7 % | cambia la mano, **siempre con contrapartida** |

**Reglas concretas de las duraciones:**

- Si coges una permanente y ya tienes 2, se suelta la más antigua.
- Si coges una guardada y ya llevas una, la nueva sustituye a la vieja.
- No te ofrecen una permanente que ya tienes ni la guardada que ya llevas.

**Tipos de duración:**

| Tipo | Dura | Límite |
|---|---|---|
| ⚡ Mano | solo esta mano | sin límite |
| ♾ Permanente | hasta que acabe el juego (los tantos vuelven a 0-0) | **2 por jugador**; si coges una 3.ª, sueltas una |
| 🎯 Guardada | se guarda y la usas cuando quieras (una vez) | **1 por jugador** |

**Ayuda a quien pierde («Remontada»):** si tu pareja va **10 o más tantos por detrás**, en la
Feria ves 4 opciones en vez de 3, y pueden salir las mañas de la familia *Remontada*.

## 4. Reglas de estabilidad

Para que ninguna combinación rompa la partida:

1. **Orden de resolución.** Primero las mañas globales, después las de cada jugador empezando
   por la mano y en el orden de juego.
2. **Empates entre mañas.** Si dos mañas chocan (dos jugadores que «cuentan como mano»), gana la
   del jugador más cercano a la mano real.
3. **Tope de tantos.** Las mañas pueden dar como mucho **+4 tantos extra por pareja y mano**
   (sin contar los envites queridos). Lo que pase del tope se pierde.
4. **El órdago es sagrado.** Ninguna maña cambia lo que vale un órdago ni lo convierte en otra
   cosa, salvo *Salvavidas*, que lo dice expresamente. Las mañas que doblan un lance no doblan
   órdagos. Las que cambian el valor de tus cartas (Corona, Pitos, Mano Prestada…) sí cuentan
   al comparar un órdago: forman parte de tu mano.
5. **Recuento.** Los tantos extra de una maña se cuentan justo después del lance al que
   pertenecen. Las que no tienen lance se cuentan al final. Así el orden de «quién llega antes
   al límite» queda claro.
6. **Comparar cartas.** Cuando una maña dice «cuenta como», solo vale para el lance que dice:
   una carta que cuenta como Rey para la Grande sigue siendo lo que era para Pares y Juego.
7. **La información es privada.** Lo que ves con una maña (una carta rival, el mazo) solo lo
   ves tú. El juego deja constancia en el historial para revisar la partida.
8. **Señas.** Las mañas no permiten mentir con señas: la seña sigue diciendo la verdad.
9. **Partidas al mejor de 3.** Al empezar cada juego se pierden todas las mañas permanentes y
   guardadas.

## 5. Catálogo (53 mañas)

Leyenda: **C** común, **R** rara, **L** legendaria · ⚡ mano · ♾ permanente · 🎯 guardada ·
*Dial* = el número que ajustarán los bots.

### 5.1 Grande

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| G1 | **Corona** | C ⚡ | En la Grande, tu carta más baja cuenta como un Caballo. | figura asignada |
| G2 | **Pesos Pesados** | C ⚡ | Si tu pareja gana la Grande (en paso o querida), +1 tanto. | +1 |
| G3 | **Bastón de Mando** | R ♾ | Ganas los empates de Grande como si fueras mano. | — |
| G4 | **Rey de Reyes** | L ⚡ | En la Grande, tus Reyes ganan a los Reyes de los demás. *Contrapartida:* en la Chica solo puedes pasar o no querer. | — |

### 5.2 Chica

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| C1 | **Pitos** | C ⚡ | En la Chica, tus Cuatros cuentan como Ases. | carta afectada |
| C2 | **Poquita Cosa** | C ⚡ | Si tu pareja gana la Chica, +1 tanto. | +1 |
| C3 | **Gorrión** | R ♾ | Ganas los empates de Chica como si fueras mano. | — |
| C4 | **Hormiga Reina** | L ⚡ | En la Chica, tu carta más alta cuenta como un As. *Contrapartida:* en la Grande solo puedes pasar o no querer. | — |

### 5.3 Pares

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| P1 | **Medias Caras** | C ⚡ | Tus medias cobran 3 en vez de 2. | +1 |
| P2 | **Familia Numerosa** | C ⚡ | Si tú y tu compañero lleváis pares y tu pareja gana Pares, +1 tanto. | +1 |
| P3 | **Sota Loca** | R ⚡ | En Pares, tus Sotas son comodín: valen la carta que más te convenga. | carta comodín |
| P4 | **Rompeparejas** | R ⚡ | Eliges un rival: si lleva medias, para él cuentan como par. Si lleva duples, como medias. | — |
| P5 | **Par Fantasma** | L 🎯 *oculta* | Al declarar, dices «pares sí» aunque no los tengas. Si los rivales no quieren tu envite, cobras el deje normal. Si el lance se compara (querido o en paso) y no tenías pares, no cuentas y **pagas 2 tantos**. | multa 2 |

### 5.4 Juego y Punto

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| J1 | **La Bendita** | C ⚡ | Tu 31 cobra 4 en vez de 3. | +1 |
| J2 | **Remiendo** | C ⚡ | Si se juega al Punto, sumas +3 a tu punto (máximo 30). | +3 |
| J3 | **Punto Gordo** | C ⚡ | Si se juega al Punto y lo gana tu pareja, cobra 2 en vez de 1. | +1 |
| J4 | **Ascensor** | R ⚡ | Tu juego sube un puesto en el orden (33→34→…→37→40→32→31). El 31 no sube. | puestos |
| J5 | **Al Filo** | R ⚡ | Si sumas 30, tienes juego: cuenta como el peor juego (33). | umbral 30 |
| J6 | **Cuarenta Negro** | L ⚡ | Tu 40 cuenta como 31 (orden y cobro). *Contrapartida:* si llevas 31 de verdad, cuenta como 40. | — |

### 5.5 Mus y descarte

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| M1 | **Ojo de Halcón** | C ⚡ | En cada descarte, antes de elegir, ves la carta de arriba del mazo. | nº cartas |
| M2 | **Candado** | C 🎯 | Úsala tras un «mus»: en ese descarte, ningún rival puede cambiar más de 2 cartas. | máx. 2 |
| M3 | **Mus Forzado** | C 🎯 | Cuando un rival corta el mus, lo anulas: se da otra ronda de mus. | — |
| M4 | **Intercambio** | R ⚡ | Antes del mus, tú y tu compañero os pasáis una carta boca abajo (cada uno elige cuál). | nº cartas |
| M5 | **Mano Larga** | R ⚡ | Recibes una 5.ª carta. Antes del mus, la tiras boca abajo. | cartas extra |
| M6 | **Recambio** | R 🎯 | Cuando se corta el mus, antes de la Grande, cambias una carta por la de arriba del mazo. Todos ven que cambias, nadie ve cuál. | — |
| M7 | **Baraja Propia** | L 🎯 | Anuncias un valor (p. ej. «Rey»). En tu siguiente descarte, la primera carta de ese valor que quede en el mazo es para ti. *Contrapartida:* todos oyen el valor que pides. | — |

### 5.6 Información y señas

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| I1 | **Espía** | C ⚡ | Ves una carta al azar del rival que elijas. | nº cartas |
| I2 | **Cara de Póker** | C ♾ | Los rivales no pueden pillar tus señas. | — |
| I3 | **Lince** | C ♾ | Ves las señas de los rivales aunque no les estés mirando. | — |
| I4 | **Silencio** | C ⚡ global | Esta mano nadie puede hacer señas. | — |
| I5 | **Memoria** | R ⚡ | Ves las cartas que tiraron los rivales en el último descarte. | — |
| I6 | **Radiografía** | R ⚡ | Ves las 4 cartas del rival que elijas. *Contrapartida:* él ve una tuya al azar. | cartas que ve él |

### 5.7 Envites y tantos

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| E1 | **Deje Caro** | C ♾ | Cuando un rival no quiere un envite tuyo, cobras 1 tanto extra (una vez por mano). | +1 |
| E2 | **Sin Miedo** | C ⚡ | Cuando no quieres un envite rival, cobran 1 tanto menos (mínimo 0). | −1 |
| E3 | **Fiado** | C ⚡ | +3 tantos ahora. Al acabar la mano siguiente, los rivales suman 4. | 3 / 4 |
| E4 | **Apuesta Segura** | R 🎯 | Úsala al querer un envite: si lo pierdes, los rivales cobran la mitad (redondeando hacia arriba). | fracción |
| E5 | **Redoble** | R 🎯 | Úsala al decir «quiero» («quiero y redoblo»): ese envite vale el doble. No vale para órdagos. | ×2 |
| E6 | **Salvavidas** | L ♾ | La primera vez que tu pareja pierde un órdago, no pierde la partida: los rivales suman la mitad de lo que les falta para el límite, y la maña se gasta. *Contrapartida:* mientras la tengas, tu pareja no puede echar órdago. | fracción |

### 5.8 Mano y posición

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| H1 | **Postre Fuerte** | C ⚡ | Si eres postre, ganas los empates de Pares y Juego. | — |
| H2 | **Mano Prestada** | R ⚡ | Cuentas como mano en todos los empates de esta mano. | — |

### 5.9 Globales (afectan a toda la mesa)

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| X1 | **Chica Muerta** | C ⚡ | Esta mano no se juega la Chica. | — |
| X2 | **Tregua** | C ⚡ | Esta mano no se puede echar órdago. | — |
| X3 | **Lance Gordo** | R ⚡ | Eliges un lance: esta mano vale el doble (en paso, deje y querido). | ×2 |
| X4 | **Pares al Revés** | L ⚡ | Esta mano, en Pares gana lo más bajo dentro de cada categoría (duples > medias > par se mantiene). *Contrapartida:* tu pareja no cobra el extra de Pares de esta mano (sí lo que gane en el envite). | — |
| X5 | **Todo o Nada** | L ⚡ | Eliges un lance: esta mano solo se juega ese y vale el triple. *Contrapartida:* si lo pierde tu pareja, los rivales cobran además 2 tantos. | ×3 / 2 |

### 5.10 Defensa y control

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| D1 | **Escudo** | C 🎯 | Anula la próxima maña rival que te apunte (Espía, Radiografía, Rompeparejas…). Se gasta sola. | — |
| D2 | **Reciclaje** | C ⚡ | Sueltas una de tus mañas permanentes. En la siguiente Feria ves 5 opciones. | 5 |
| D3 | **Sabotaje** | R ⚡ | Desactivas una maña permanente de un rival durante las 2 manos siguientes. | 2 |
| D4 | **Ladrón** | L ⚡ | Robas una maña permanente de un rival. *Contrapartida:* en la siguiente Feria no eliges. | — |

### 5.11 Remontada (solo salen si tu pareja va 10+ tantos por detrás)

| Id | Nombre | Rareza | Efecto | Dial |
|---|---|---|---|---|
| R1 | **Orgullo** | C ♾ | Cada lance que tu pareja gane en paso cobra +1. Se pierde al ponerte a menos de 5 tantos. | +1 |
| R2 | **Segundo Aire** | C ⚡ | Esta mano, tu pareja gana los empates de todos los lances. | — |
| R3 | **Rabia** | R ⚡ | Si tu pareja gana un envite querido, cobra +2. | +2 |
| R4 | **Milagro** | L 🎯 | Úsala tras el reparto: tú y tu compañero cambiáis vuestras 8 cartas por 8 nuevas. *Contrapartida:* esa mano no podéis echar órdago. | — |

## 6. Combinaciones vigiladas

Combinaciones que a primera vista pueden romper el juego. Los bots las probarán aparte:

- **Mano Prestada + Bastón de Mando/Gorrión**: redundantes, no se suman. Correcto, no hay que cambiar nada.
- **Lance Gordo + La Bendita/Medias Caras**: el doble se aplica sobre el valor ya aumentado
  (31 → 4 → 8). El tope de +4 por mano lo limita. Hay que vigilarlo.
- **Radiografía + Intercambio**: ver la mano rival y luego reorganizar la tuya con tu compañero.
  Fuerte pero no rompe nada.
- **Ojo de Halcón + Baraja Propia**: saber qué viene y además elegirlo. Posible candidata a
  prohibir juntas.
- **Fiado en la última mano**: si la partida acaba antes, el «préstamo» no se paga. Regla: si
  el juego termina con un Fiado pendiente, se descuenta antes de cerrar el juego.
- **Salvavidas vs. bots que echan órdago**: hay que ver si convierte el órdago en una jugada
  sin riesgo para el rival.

## 7. Equilibrado con bots

El simulador ya juega miles de partidas (`Herramientas/SimuladorMus`). Haría falta un comando
`manas` con cuatro pruebas:

1. **Espejo.** Las 4 plazas eligen mañas al azar. La pareja A debe ganar ~50 % de las
   partidas: si no, hay una ventaja de asiento (mano/postre) que las mañas descompensan.
2. **Aislada.** La pareja A recibe la maña X en todas las manos y la B ninguna, con las
   **mismas semillas** que una partida sin mañas, para que solo cambie la maña. Medimos:
   - Δ % de victorias y Δ tantos por mano.
   - Objetivo: común **+2 a +5 %**, rara **+5 a +9 %**, legendaria **+8 a +13 %**.
3. **Feria.** Bots que eligen viendo sus cartas: cada opción se valora jugando la mano
   unas cuantas veces por Monte Carlo y se elige la que más tantos espera. Medimos:
   - % de veces elegida cuando sale. Si pasa del 60 %, está demasiado fuerte. Si baja del
     10 %, demasiado débil o mal pensada.
   - % de victorias de quien la elige.
4. **Salud de la partida.** Con la Feria activa: manos por juego, órdagos por partida y tantos
   por mano. Deben quedar a ±25 % del mus normal, si no el modo se vuelve una lotería.

**Ajuste automático:** cada maña tiene un dial. El simulador sube o baja el dial (búsqueda
binaria) hasta que la maña entra en su banda. Si ningún valor del dial la mete en la banda,
se marca para rediseñarla a mano. Resultado: una tabla `manas_equilibradas.txt` que carga el
juego, igual que hoy `bot_entrenado.txt`.

## 8. Cómo encaja en el código

Todas las mañas salen de **8 enganches** en el motor (`PartidaMus`). Si el motor tiene estos
puntos de enganche, cada maña nueva es una clase pequeña, sin tocar el motor:

| Enganche | Cuándo | Mañas que lo usan |
|---|---|---|
| `AlRepartir` | tras repartir | Mano Larga, Milagro, Espía, Radiografía |
| `AlDescartar` | en cada descarte | Ojo de Halcón, Candado, Baraja Propia, Memoria |
| `AlCortarMus` | al cortar el mus | Mus Forzado, Recambio |
| `ValorParaLance` | al comparar manos | Corona, Pitos, Sota Loca, Ascensor, Al Filo, Cuarenta Negro… |
| `Desempate` | al empatar | Bastón de Mando, Gorrión, Mano Prestada, Postre Fuerte |
| `AccionesLegales` | al pedir acciones | Rey de Reyes, Tregua, Salvavidas, Par Fantasma |
| `AlCobrar` | al pagar un lance | Medias Caras, La Bendita, Lance Gordo, Deje Caro, Redoble… |
| `Visibilidad` | al observar | Espía, Lince, Cara de Póker, Silencio |

Todas las mañas se definen en una tabla de datos (id, rareza, duración, dial, enganches). Así
añadir o quitar una es tocar datos, y el online solo tiene que enviar «jugador X eligió la maña
Y», igual que ahora envía las acciones.

## 9. Plan por fases

1. **Diseño cerrado** (este documento): revisarlo entre los dos y quitar o cambiar mañas.
2. **Motor + 12 mañas**: los 8 enganches y un primer lote que cubra todos los tipos (G1, C1,
   P1, J1, M1, M4, I1, E1, E5, H2, X3, D1). Con pruebas en `PruebasNucleoMus`.
3. **Simulador**: comando `manas` con las pruebas de la sección 7 y el ajuste de diales.
4. **Resto del catálogo**, metiendo mañas por lotes y pasándolas por los bots.
5. **Interfaz**: la Feria (3 cartas de maña sobre el tapete), los iconos de mañas de cada
   jugador y el historial.
6. **Online**: sincronizar la Feria y las mañas guardadas.

## 10. Decisiones tomadas

- Mañas **por jugador**.
- Feria **en todas las manos**.
- Una guardada nueva **sustituye** a la que llevaras.
- En la Feria se elige por turnos, pero en secreto hasta que eligen los cuatro.

## 11. Estado

**Fase 2 hecha (motor + 12 mañas):** G1 Corona, C1 Pitos, P1 Medias Caras, J1 La Bendita,
M1 Ojo de Halcón, M4 Intercambio, I1 Espía, E1 Deje Caro, E5 Redoble, H2 Mano Prestada,
X3 Lance Gordo y D1 Escudo.

- Código: `Assets/Scripts/Nucleo/ManasMus.cs` (catálogo y configuración),
  `PartidaMus.Manas.cs` (Feria y efectos), `BotManasMus.cs` (cómo eligen los bots).
- Se activa con `ReglasPartidaMus.Manas = new ConfigManasMus()`. Sin eso, el mus es el de siempre.
- Pruebas: `dotnet run -c Release -- pruebas` en `Herramientas/SimuladorMus` (sección «Mañas»).
- Salud con bots: `dotnet run -c Release -- manas 10000`. Con 10 000 partidas: 0 jugadas inválidas,
  ~10 % menos manos por partida, ~1,3 tantos más por mano y algo menos de órdagos que sin mañas.
- **Modo de juego aparte en Unity:**
  - En el menú, tarjeta **«Mus con Mañas» → PROBAR**: crea una mesa contra bots con mañas.
  - En la sala, el host tiene el botón **MODO: MUS NORMAL / MUS CON MAÑAS** (vale también para
    salas por Internet y con amigos).
  - **La Feria** sale en pantalla con las mañas como cartas de papel; las que apuntan a un rival o
    a un lance llevan un botón por objetivo. También está «NO COGER NADA».
  - **Intercambio**: botones con tus 4 cartas para elegir la que pasas.
  - **Quiero y redoblo** aparece en la barra de acciones cuando llevas el Redoble.
  - Panel a la derecha con las mañas de la mesa, lo que has espiado y lo que ves con Ojo de Halcón.
  - Online: cada jugador recibe solo sus mañas (`ManasPrivadasRpc`); las que están en la mesa son públicas.
  - Código: `Assets/Scripts/Online/VistaMesaOnlineMus.Manas.cs` y `PartidaOnlineMus.cs`.

## 12. Preguntas abiertas

- ¿Las mañas permanentes se pierden al acabar cada juego (propuesta actual) o duran toda la partida?
- ¿Las mañas permanentes se pierden al acabar cada juego (propuesta actual) o duran toda la partida?
- ¿Nombre del modo? Ideas: *Mus con Mañas*, *Mus Trucado*, *Mus de Feria*.
