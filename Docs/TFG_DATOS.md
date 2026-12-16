# Datos de jugadores para el TFG

Qué se guarda de las personas que juegan, con qué permiso y cómo se identifica a cada una sin saber quién es.
Sirve para la memoria (apartado de ética y datos) y para quien trabaje con el registro.

## Permiso

- La primera vez que se abre el menú sale una tarjeta que explica el estudio y pregunta. Hay dos respuestas: "SÍ, CUENTA CONMIGO" y "NO, GRACIAS".
- La respuesta se guarda en el aparato (`PlayerPrefs`, `MusTinko.PermisoEstudio`). Se cambia cuando se quiera con el chip **DATOS** del Perfil.
- **Sin permiso no se guarda ninguna jugada de esa persona.** Hasta que contesta cuenta como "no".
- **Si alguna persona de la mesa no ha dado permiso, no se guarda nada de esa mesa**, tampoco lo de los demás.
  Cada línea lleva el historial de la mano y las señas, así que las jugadas de quien dijo "no" saldrían en las líneas de los otros.
- Si alguien da o quita el permiso a mitad de una mano, esa mano no se guarda. Lo nuevo vale desde la mano siguiente.
  Las manos que ya se habían guardado con permiso siguen guardadas, salvo que pida que se borren.
- Si un día cambia lo que se guarda o para qué, se sube `DatosEstudioMus.VersionAviso` y se vuelve a preguntar a todo el mundo.

## Id anónimo

- Al dar permiso por primera vez, el aparato se inventa un id al azar: `j` + 12 cifras hexadecimales (p. ej. `j3f09c2a1b7d4`). Se guarda en `MusTinko.IdEstudio`.
- **No sale del nombre, de la cuenta de Unity ni del código de amigo**, así que con el id no se puede saber quién es la persona.
- Es el mismo en todas las partidas de ese aparato. Por eso permite juntar todo lo que hace una persona aunque cambie de silla o de mesa.
- Límite: si alguien juega en dos aparatos, sale con dos ids. En la memoria se puede decir así, o unirlos a mano si la persona da los dos.
- Si se quita el permiso, el id se conserva por si se vuelve a dar, y se le enseña a la persona en un aviso. Con ese id puede pedir que se borre lo que ya se guardó.

## Qué viaja y dónde se guarda

1. Al sentarse, cada jugador manda su id al anfitrión (`PartidaOnlineMus.EnviarIdEstudio`). Si no hay permiso, manda un id vacío. Si cambia el permiso con la mesa abierta, se vuelve a mandar.
2. El anfitrión solo acepta ids con el formato correcto (`DatosEstudioMus.IdValido`).
3. Las jugadas se escriben en `decisiones_online.jsonl`, en la carpeta de datos del anfitrión (ver `Entrenamiento/LEEME.md`):
   - las de personas con permiso, con el campo `"idJugador"`;
   - las de los bots y las que se eligen solas al acabarse el tiempo, sin id: no son decisiones de nadie;
   - si en la mesa hay alguna persona sin permiso, no se escribe nada.
4. **Al acabar cada partida, el anfitrión la envía por internet al receptor del estudio** (`EnvioEstudioMus`, `Herramientas/ReceptorEstudio`),
   que la deja en una carpeta privada de Google Drive. Si no hay internet, espera en una cola del aparato y se reintenta.
   - Solo se envían partidas en las que ha jugado alguna persona, y siempre con el permiso de todas.
   - Cada envío lleva la versión del aviso y la de los bots, para no mezclar partidas contra bots distintos.
   - No se usa la cuenta de Unity: allí las jugadas quedarían unidas al nombre del jugador.
   - Si el anfitrión quita el permiso, se borra lo que tenía pendiente de enviar.
   - Mientras no se ponga la dirección del receptor en `EnvioEstudioMus.Direccion`, no se envía nada.
5. Cada línea guarda lo que veía el jugador al decidir: sus cartas, la fase, el marcador, los envites, las señas que le hicieron y el historial de la mano. También guarda las jugadas posibles y la que eligió. Nunca guarda nombres.

## Borrar a petición

Con el número de la persona se borran enteras todas las partidas en las que jugó, en Drive y en el ordenador
(pasos en `Herramientas/ReceptorEstudio/LEEME.md`). Se borran enteras porque sus jugadas también salen en el historial de los demás.
En el aparato de cada anfitrión queda su propio `decisiones_online.jsonl`, que se borra al desinstalar el juego.

## Pendiente, para hablar con el tutor antes de publicar el juego

- Si hace falta el visto bueno del comité de ética o de protección de datos, y quién figura como responsable.
- Dónde se guardan los datos: cuenta personal o de la universidad, y cuánto tiempo.
- Los menores. Ahora el aviso pide decir que no a los de menos de 14 años.
- Un contacto que se vea en el juego o en su página, para preguntar o pedir que se borren los datos.
