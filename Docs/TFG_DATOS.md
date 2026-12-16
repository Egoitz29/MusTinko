# Datos de jugadores para el TFG

Qué se guarda de las personas que juegan, con qué permiso y cómo se identifica a cada una sin saber quién es.
Sirve para la memoria (apartado de ética y datos) y para quien trabaje con el registro.

## Permiso

- La primera vez que se abre el menú sale una tarjeta que explica el estudio y pregunta. Hay dos respuestas: "SÍ, CUENTA CONMIGO" y "NO, GRACIAS".
- La respuesta se guarda en el aparato (`PlayerPrefs`, `MusTinko.PermisoEstudio`). Se cambia cuando se quiera con el chip **DATOS** del Perfil.
- **Sin permiso no se guarda ninguna jugada de esa persona.** Hasta que contesta cuenta como "no".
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
   - las de personas sin permiso no se escriben.
4. Cada línea guarda lo que veía el jugador al decidir: sus cartas, la fase, el marcador, los envites, las señas que le hicieron y el historial de la mano. También guarda las jugadas posibles y la que eligió. Nunca guarda nombres.

## Pendiente

- Juntar los archivos de varios anfitriones (exportar o subir `decisiones_online.jsonl`).
- Un procedimiento para borrar a petición: quitar las líneas con un `idJugador` dado.
