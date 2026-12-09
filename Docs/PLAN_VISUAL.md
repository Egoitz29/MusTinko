# Plan visual de MusTinko (diciembre 2026)

Objetivo: que el juego **se vea y se sienta como una taberna vasca viva** en todas sus pantallas: menús con más carácter, más assets propios y partículas que acompañen los momentos del mus.

Reglas de este plan:
- Todo sigue `Docs/ESTILO_UI.md` (paleta, cinco tamaños de letra, colores de botón, móvil primero). Si una tarea necesita algo nuevo, primero se cambia la guía.
- **Una tarea = un commit** en `main`, con mensaje corto en español como los anteriores. Se prueba en el editor (16:9, iPhone 2556×1179 e iPad 4:3) antes de commitear.
- Assets nuevos: hechos en código (texturas generadas, como `EfectosMus`) o con licencia libre (CC0/OFL) y su crédito, igual que la baraja y las fuentes.
- Rendimiento de móvil: partículas con pocos `maxParticles`, materiales compartidos y nada que corra en `Update` si no se ve.

## Punto de partida

| Hay | Falta |
|---|---|
| Sprites de UI (`UI_Tinko`): madera, pergamino, botones, placa, moneda, barra | Fondo de menú con taberna (hoy es color liso `#170F0A`) |
| `BotonVivoMus`, `SonidosUIMus`, `VibracionMus` | Los audios de `UI_Tinko/Sonidos/` |
| `EfectosMus`: destellos, polvo y chispas (solo taquilla y complementos) | Partículas en la partida: lances, órdago, fin de partida, monedas |
| `HumoPuroMus` | Ambiente de la taberna (polvo en la luz, chimenea, velas) |
| Pantalla de carga y de victoria básicas | Transiciones entre pantallas, estados vacío/cargando con estilo |
| Low Poly Tavern Pack en el proyecto | Usarlo de fondo en menús y mesa |

Deudas de la guía (apartado 10) que se arreglan por el camino: colores duplicados, "morado" que devuelve verde, demasiados tamaños de letra y textos sin tildes.

## Fase 0 · Cimientos (que lo demás sea fácil)

1. ✅ **Paleta y letras únicas** — Un `PaletaMus` estático con los colores de la guía; `Interfaz.cs`, `ColoresJugadoresMus.cs` y `PantallaCargaMus.cs` lo usan. Arreglar `ColorPinta("morado")`. *Commit: "Paleta única de colores para toda la interfaz"*.
2. ✅ **Cinco tamaños de letra** — Constantes `TamTitulo/TamTarjeta/TamBoton/TamTexto/TamDetalle` y repaso del menú para quitar los otros tamaños; tildes y eñes de paso. *Commit: "Solo cinco tamaños de letra y textos con tildes"*.
3. ✅ **Animador de UI** — Una utilidad pequeña de corrutinas (`AnimUIMus`: fundir, desplazar, escalar con rebote, sacudir) con `unscaledDeltaTime` y respeto a "Reducir movimiento". *Commit: "Animaciones de interfaz comunes"*.
4. ✅ **Efectos para la UI** — Ampliar `EfectosMus` para que funcione también en el canvas (partículas en una cámara de UI o `UIParticle` propio con `Image`), con una piscina de efectos para no crear y destruir. *Commit: "Partículas que se ven encima de los menús"*.

## Fase 1 · Menús con alma de taberna

5. ✅ **Fondo vivo del menú** — Detrás del marco, la taberna: render de la escena con el Tavern Pack (o la mesa misma) desenfocada y oscurecida con viñeta, en vez del color liso. Polvo flotando en un haz de luz. *Commit: "Fondo de taberna en el menú"*.
6. ✅ **Barra lateral de madera tallada** — Iconos propios para cada pantalla (Inicio = naipe, Salas = puerta, Perfil = txapela, Amigos = dos vasos, Clasificación = copa, Wifi = farol) dibujados como sprites de una tinta; la marca de pestaña elegida se desliza. *Commit: "Iconos y marca deslizante en la barra lateral"*.
7. ✅ **Inicio repartido** — Los naipes de modo se reparten desde un mazo al entrar (primera vez por sesión), se enderezan al tocar y "JUGAR YA" voltea el naipe. Pulso guía del botón dorado tras 4 s. *Commit: "Naipes de Inicio que se reparten y se voltean"*.
8. ✅ **Transiciones entre pantallas** — Sale fundiéndose, entra desplazándose 40 unidades (0,2 s). *Commit: "Transición suave entre pantallas del menú"*.
9. ✅ **Estados vacío, cargando y error** — Cartas que se barajan en vez de "BUSCANDO...", ilustración pequeña y frase para listas vacías (salas, amigos, clasificación), campos con meneo y borde rojo. *Commit: "Estados de espera y vacío con estilo de taberna"*.
10. ✅ **Clasificación con podio** — Los tres primeros en una tarima de madera con medalla de oro/plata/bronce (placa teñida) y su cara; el resto en lista. *Commit: "Podio en la clasificación"*.
11. ✅ **Perfil como ficha de socio** — El perfil como carné de socio de la peña en pergamino: cara, rango con sello, estadísticas en cifras grandes. *Commit: "Perfil como carné de socio"*.

## Fase 2 · Monedas y premios (lo más satisfactorio)

12. ✅ **Monedas que vuelan** — Al reclamar regalo o reto: monedas en arco hacia el contador, "tlin" cada vez más agudo, contador rodando y pop final, chispas de oro al llegar. *Commit: "Monedas que vuelan al contador"*.
13. **Sello de reto cumplido** — Barra que se llena con brillo y cae un sello "¡CONSEGUIDO!" con polvo al golpear. *Commit: "Sello de reto conseguido"*.
14. **Subida de rango** — Medalla que gira y brilla con rayos detrás y confeti de papel en los colores de las pintas. *Commit: "Celebración al subir de rango"*.

## Fase 3 · Partículas en la partida

Todo en el mundo 3D, con el mismo estilo cálido (oro, papel, humo), nada de neón.

15. **Ambiente de la taberna** — Motas de polvo en la luz sobre la mesa, chispas de la chimenea/velas si están en escena y un ligero humo de puros al fondo. Muy pocas partículas, siempre activas. *Commit: "Ambiente de taberna: polvo en la luz y velas"*.
16. **Cartas con rastro** — Al repartir y descartar, un rastro suave de aire/polvo detrás de cada carta y un "pof" de polvo al caer sobre el tapete. *Commit: "Rastro y polvo al repartir y descartar"*.
17. **Amarracos que se mueven** — Al ganar un lance, los tantos (alubias/piedrecitas) saltan del centro al montón de la pareja ganadora con un rebote y chasquido. *Commit: "Amarracos que van a la pareja que gana el lance"*.
18. **Envites con peso** — Envido: pequeño destello en la mano de quien envida. Quiero/No quiero: chispa verde o nube gris. Cada envite más alto, un poco más de intensidad. *Commit: "Partículas en los envites"*.
19. **El órdago** — El gran momento: la cámara se acerca, cartel en Pirata One, golpe en la mesa que levanta polvo y hace saltar los amarracos, brasa del puro que se aviva y viñeta roja oscura. Al ver las cartas, explosión de chispas para el ganador. *Commit: "El órdago como gran momento"*.
20. **Fin de partida** — Ganadores: confeti de papel en colores de pintas y txapelas al aire (si se puede con los complementos); perdedores: nubecita de humo y cabeza gacha. Pantalla de resultado como pizarra de la taberna con tiza. *Commit: "Celebración y pizarra de fin de partida"*.

## Fase 4 · Pulido

21. ✅ **Audios de UI** — Conseguir los seis sonidos CC0 (`madera`, `carta`, `moneda`, `amarracos`, `sordo`, `exito`) con su crédito. *Commit: "Sonidos de interfaz con licencia libre"*.
22. **Ajustes de sonido, vibración y movimiento** — Interruptores en el perfil y modo "Reducir movimiento" que apaga rebotes, vuelos y partículas grandes. *Commit: "Ajustes de sonido, vibración y movimiento"*. Hechos los interruptores de sonido y vibración; falta un interruptor propio de "Reducir movimiento" (hoy solo se sigue el ajuste de iOS).
23. **Pantalla de carga renovada** — Logo con naipes que se abren en abanico, barra como fila de amarracos y consejos en pergamino. *Commit: "Pantalla de carga con naipes en abanico"*.
24. **Repaso de rendimiento en iPhone** — Contar partículas y draw calls, bajar calidad automática en móviles viejos. *Commit: "Partículas ajustadas para móvil"*.
25. **Actualizar la guía** — Añadir a `ESTILO_UI.md` las partículas, iconos, fondos y animaciones nuevas, y borrar las deudas resueltas. *Commit: "Guía de estilo al día con efectos y partículas"*.

## Orden recomendado

Fase 0 entera primero (1 → 4), porque todo lo demás se apoya en ella. Después lo que más se nota al abrir el juego: **5, 7, 12 y 19**. El resto, en el orden de la lista.

## Prompt para cada tarea

Para arrancar una tarea en una sesión nueva:

> Lee `CLAUDE.md`, `Docs/ESTILO_UI.md` y `Docs/PLAN_VISUAL.md`. Haz la tarea **N** del plan. Sigue la guía de estilo (paleta, cinco tamaños, colores de botón, móvil primero), reutiliza `EfectosMus`, `AnimUIMus` y las piezas de interfaz que ya existen, y no añadas assets sin licencia libre. Pruébala en el editor en 16:9 e iPhone. Cuando funcione, marca la tarea como hecha en el plan y haz un commit en `main` con el mensaje propuesto, a nombre de egoitz29 y sin líneas de coautoría, y haz push.
