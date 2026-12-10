# Chat de voz de la mesa

Los jugadores sentados en una misma mesa pueden hablar entre ellos. Se usa **Unity Vivox**, del paquete `com.unity.services.vivox`, que forma parte de Unity Gaming Services, igual que Lobby y Relay.

## Cómo funciona

- **Canal de la mesa**: lo inventa el anfitrión al abrir la mesa (`PartidaOnlineMus`, `canalVoz`) y se reparte con los ids de jugador (`CanalVozVisto`). Funciona en las salas por Internet y en las partidas por WiFi, siempre que haya internet.
- **Entrar y salir**: entras al sentarte en una silla si hay **otra persona** sentada; jugando solo contra bots no se gasta voz. Sales al levantarte, al salir de la sala o al apagar "VOZ" en el Perfil.
- **Bots**: no entran nunca.
- **Quién es quién**: Vivox inicia sesión con la misma cuenta de Unity (Authentication), así que cada voz lleva el mismo `PlayerId` que `PartidaOnlineMus.IdJugadorEnSitio(puesto)`.
- **Micro**: lo abre y cierra el botón redondo que hay junto al minimapa. Se recuerda en `PlayerPrefs` (`MusTinko.MicroVoz`).
- **Silenciar a alguien**: se toca su cara en el minimapa. El silencio es solo para ti y dura mientras el juego esté abierto.
- **Permiso de micrófono**: se pide la primera vez que entras en la voz.
  - En iOS sale con el texto de `NSMicrophoneUsageDescription`, que pone `Assets/Editor/IOSMus.cs`.
  - En el editor del Mac también se pide; en Windows no hace falta.
  - Si se deniega, entras **solo a escuchar** y el botón sale tachado. Al tocarlo se avisa de que hay que activarlo en Ajustes.
- **Sin internet**: si se compila con `MUS_TINKO_SIN_INTERNET`, `VozMus` responde siempre "no" y no hay voz, pero todo compila igual.
- **Interfaz**: ver `Docs/ESTILO_UI.md`, apartado "Chat de voz".

Código: `Assets/Scripts/Online/VozMus.cs` (el servicio) y `Assets/Scripts/Online/VistaMesaOnlineMus.Voz.cs` (la mesa).

## Lo que hay que hacer una vez en Unity Cloud (lo hace Egoitz)

1. Entra en <https://cloud.unity.com> con la cuenta del proyecto y abre el proyecto de Mus TINKO (el mismo que usa Lobby y Relay).
2. Ve a **Products** (o "Explore services"), busca **Vivox Voice and Text** y pulsa **Get started** o **Enable**. Acepta las condiciones. No hace falta crear un proyecto de Vivox aparte: va unido a este proyecto.
3. En Unity, abre **Edit → Project Settings → Services → Vivox**. Tienen que salir el servidor, el dominio y el emisor (Token Issuer). Si no salen, pulsa "Refresh" o comprueba en **Services → General** que el proyecto está enlazado.
4. **Test Mode**: déjalo **desmarcado**. Con Unity Authentication los tokens los da Unity y no hace falta. Con Test Mode marcado, la clave secreta viaja dentro de la app, así que nunca se publica con él puesto.
5. Opcional: en **Billing** de Unity Cloud, revisa los avisos de uso. Vivox es gratis hasta 5.000 PCU al mes, sumando todos los juegos de la organización (PCU = el pico de personas conectadas a la voz a la vez). Por encima cobra 2.000 $ por cada 5.000 PCU.

## Cómo probarlo

- **En el editor**, con Multiplayer Play Mode:
  - Abre dos jugadores y siéntalos en la misma mesa. Al hablar al micro, la cara del que habla lleva un aro verde.
  - Los dos jugadores comparten el mismo micro y altavoces, así que habrá eco.
- **En el iPhone**:
  - La primera vez sale la pregunta del micro.
  - Prueba a decir que no: tienes que seguir oyendo a los demás.
  - Mira si cambia el volumen o por dónde sale el sonido al entrar en la voz. Vivox pone el audio en modo llamada.
