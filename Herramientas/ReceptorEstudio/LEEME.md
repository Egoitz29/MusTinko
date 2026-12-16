# Receptor de partidas del estudio

El buzón al que el juego manda las partidas de quien ha dado permiso. Es un script gratuito de Google que guarda cada partida
como un archivo en una carpeta de Drive. Solo recibe: desde fuera nadie puede leer los datos.

## Montarlo (una vez, unos 10 minutos)

1. Entra en https://script.google.com con la cuenta donde quieras guardar los datos y crea un **proyecto nuevo**.
2. Borra lo que sale, pega todo `Codigo.gs` y guarda.
3. Arriba, elige la función **preparar** y pulsa **Ejecutar**. Google pide permiso para usar tu Drive. Como el script es tuyo y no está
   revisado por Google, sale un aviso: "Configuración avanzada" y continuar. Se crea la carpeta **MusTinko - estudio**.
4. **Implementar → Nueva implementación → Aplicación web**. "Ejecutar como": **Yo**. "Quién tiene acceso": **Cualquier usuario**.
5. Copia la dirección que te da (acaba en `/exec`) y ábrela en el navegador. Tiene que decir "El receptor del estudio de Mus TINKO funciona."
6. Esa dirección va en `Direccion`, al principio de `Assets/Scripts/Online/EnvioEstudioMus.cs`. Mientras esté vacía, el juego no envía nada.

Si la cuenta de la universidad no deja elegir "Cualquier usuario", hay que pedírselo a la universidad o usar otra cuenta.
Si se cambia `Codigo.gs`, hay que publicarlo otra vez desde **Gestionar implementaciones → editar → nueva versión**, para que la dirección no cambie.

## Usar los datos

Descarga la carpeta de Drive (sale un .zip), descomprímela y conviértela:

```
cd Herramientas/ImitacionMus
.venv/Scripts/python adaptador_mus.py ../../Entrenamiento/Imitacion/personas.jsonl.gz carpeta_descargada
```

## Si alguien pide que se borren sus datos

Con su número (`j` y 12 cifras, sale al apagar DATOS en el Perfil):

1. En el script, ponlo en la función **borrarJugador**, ejecútala y vacía la papelera de Drive.
2. En tu ordenador: `.venv/Scripts/python borrar_jugador.py j3f09c2a1b7d4 ../../Entrenamiento/Imitacion carpeta_descargada`
3. Vuelve a entrenar los modelos.

## Probar cambios

Abre `pruebas.html` en el navegador. Usa un Drive de mentira, no toca nada de verdad.
