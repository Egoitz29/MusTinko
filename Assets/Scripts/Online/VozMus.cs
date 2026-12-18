using System.Collections.Generic;
using UnityEngine;
#if !MUS_TINKO_SIN_INTERNET
using System;
using System.Threading.Tasks;
using Unity.Services.Vivox;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// CHAT DE VOZ DE LA MESA (Unity Vivox, paquete com.unity.services.vivox)
//
//  - Cada mesa tiene su canal: lo inventa el anfitrion y lo reparte con los ids (PartidaOnlineMus.CanalVozVisto).
//  - Entras al sentarte en una silla y sales al levantarte, al salir de la sala o al apagar "VOZ" en el Perfil.
//  - Los bots no entran. Cada persona se reconoce por su id de jugador de Unity (el mismo de IdJugadorEnSitio).
//  - Micro: se abre y cierra con el boton de la mesa. Si no das permiso de microfono, entras solo a escuchar.
//  - Silenciar a otro es solo para ti (los demas le siguen oyendo).
//  - Compilado con MUS_TINKO_SIN_INTERNET no hay voz: todo responde "no" y no hace nada.
//
// Para que funcione hay que tener Vivox activado en el proyecto de Unity Cloud (Docs/ChatVoz.md).
public static class VozMus
{
    private const string ClaveActivo = "MusTinko.ChatVoz";
    private const string ClaveMicro = "MusTinko.MicroVoz";

    // Interruptor "VOZ" del Perfil.
    public static bool Activo
    {
        get => PlayerPrefs.GetInt(ClaveActivo, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ClaveActivo, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Tu micro abierto o cerrado (se recuerda entre partidas).
    public static bool MicroAbierto
    {
        get => PlayerPrefs.GetInt(ClaveMicro, 1) == 1;
        private set
        {
            PlayerPrefs.SetInt(ClaveMicro, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Personas que has silenciado (id de jugador de Unity). Dura mientras el juego este abierto.
    private static readonly HashSet<string> silenciados = new();

    public static bool Silenciado(string idJugador) => !string.IsNullOrEmpty(idJugador) && silenciados.Contains(idJugador);

    // ------------------------------------------------------------------ permiso de microfono

    private static bool permisoPedido;

    public static bool PermisoMicro
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Permission.HasUserAuthorizedPermission(Permission.Microphone);
#else
            return Application.HasUserAuthorization(UserAuthorization.Microphone);
#endif
        }
    }

    // Ya se pregunto y se dijo que no: el boton del micro sale tachado y avisa.
    public static bool PermisoDenegado => permisoPedido && !PermisoMicro;

#if MUS_TINKO_SIN_INTERNET
    // ------------------------------------------------------------------ sin internet: sin voz

    public static bool Disponible => false;
    public static bool EnCanal => false;
    public static bool Conectando => false;
    public static string Error => "";
    public static void Mantener(string canal, bool quiero) { }
    public static void CambiarMicro() => MicroAbierto = !MicroAbierto;
    public static void CambiarSilencio(string idJugador) { }
    public static bool EnLaVoz(string idJugador) => false;
    public static bool Hablando(string idJugador) => false;
    public static bool YoHablando => false;
    public static bool AlguienHabla => false;
#else
    // ------------------------------------------------------------------ con Vivox

    private const float EsperaReintento = 15f;

    private static string canalActual = "";
    private static string canalPedido = "";
    private static bool ocupado;
    private static bool iniciado;
    private static bool enganchado;
    private static float siguienteIntento;

    public static bool Disponible => true;
    public static bool EnCanal => canalActual.Length > 0 && !ocupado;
    public static bool Conectando => ocupado;
    public static string Error { get; private set; } = "";

    // Se llama cada frame desde la mesa: entra o sale del canal segun haga falta.
    // quiero = estoy sentado en una silla de una mesa en red.
    public static void Mantener(string canal, bool quiero)
    {
        canal ??= "";
        bool debo = quiero && Activo && canal.Length > 0 && ServiciosUnityMus.Listo;
        string objetivo = debo ? canal : "";

        if (ocupado || objetivo == canalActual)
            return;

        // Tras un fallo no se reintenta enseguida (sin red, Vivox sin activar...).
        if (objetivo.Length > 0 && objetivo == canalPedido && Time.unscaledTime < siguienteIntento)
            return;

        canalPedido = objetivo;
        _ = Cambiar(objetivo);
    }

    private static async Task Cambiar(string objetivo)
    {
        ocupado = true;

        try
        {
            if (canalActual.Length > 0)
            {
                string viejo = canalActual;
                canalActual = "";
                await VivoxService.Instance.LeaveChannelAsync(viejo);
            }

            if (objetivo.Length > 0)
            {
                await PedirPermiso();

                if (!iniciado)
                {
                    await VivoxService.Instance.InitializeAsync();
                    iniciado = true;
                }

                Enganchar();

                if (!VivoxService.Instance.IsLoggedIn)
                    await VivoxService.Instance.LoginAsync(new LoginOptions { ParticipantUpdateFrequency = ParticipantPropertyUpdateFrequency.FivePerSecond });

                await VivoxService.Instance.JoinGroupChannelAsync(objetivo, ChatCapability.AudioOnly);
                canalActual = objetivo;
                AplicarMicro();
                AplicarSilencios();
                Debug.Log("[VOZ] Dentro del canal de la mesa" + (PermisoMicro ? "" : " (solo escuchas: sin permiso de micro)"));
            }

            Error = "";
        }
        catch (Exception e)
        {
            Error = e.Message;
            siguienteIntento = Time.unscaledTime + EsperaReintento;
            Debug.LogWarning("[VOZ] No se pudo " + (objetivo.Length > 0 ? "entrar en" : "salir de") + " la voz: " + e.Message);
        }
        finally
        {
            ocupado = false;
        }
    }

    private static void Enganchar()
    {
        if (enganchado)
            return;

        enganchado = true;
        VivoxService.Instance.ParticipantAddedToChannel += AlEntrarAlguien;
        Application.quitting += () =>
        {
            try
            {
                if (canalActual.Length > 0)
                    _ = VivoxService.Instance.LeaveAllChannelsAsync();
            }
            catch (Exception)
            {
            }
        };
    }

    // Si alguien que tenias silenciado vuelve a entrar, sigue silenciado.
    private static void AlEntrarAlguien(VivoxParticipant p)
    {
        if (p != null && !p.IsSelf && silenciados.Contains(p.PlayerId))
            p.MutePlayerLocally();
    }

    // iOS y el editor (Mac) preguntan con una ventana; Android con la suya. Si dices que no, se sigue sin micro.
    private static async Task PedirPermiso()
    {
        if (permisoPedido || PermisoMicro)
        {
            permisoPedido = true;
            return;
        }

        permisoPedido = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        TaskCompletionSource<bool> respuesta = new();
        PermissionCallbacks avisos = new();
        avisos.PermissionGranted += _ => respuesta.TrySetResult(true);
        avisos.PermissionDenied += _ => respuesta.TrySetResult(false);
        Permission.RequestUserPermission(Permission.Microphone, avisos);
        await Task.WhenAny(respuesta.Task, Task.Delay(60000));
#else
        AsyncOperation pregunta = Application.RequestUserAuthorization(UserAuthorization.Microphone);

        while (pregunta != null && !pregunta.isDone)
            await Task.Yield();
#endif
    }

    private static void AplicarMicro()
    {
        if (!iniciado)
            return;

        if (MicroAbierto && PermisoMicro)
            VivoxService.Instance.UnmuteInputDevice();
        else
            VivoxService.Instance.MuteInputDevice();
    }

    private static void AplicarSilencios()
    {
        foreach (VivoxParticipant p in Participantes())
            if (!p.IsSelf && silenciados.Contains(p.PlayerId))
                p.MutePlayerLocally();
    }

    public static void CambiarMicro()
    {
        // Sin permiso no se puede abrir: se vuelve a preguntar (en iOS solo pregunta la primera vez; luego, Ajustes).
        if (!PermisoMicro)
        {
            permisoPedido = false;
            _ = PedirPermisoYAplicar();
            return;
        }

        MicroAbierto = !MicroAbierto;
        AplicarMicro();
    }

    private static async Task PedirPermisoYAplicar()
    {
        await PedirPermiso();

        if (PermisoMicro)
            MicroAbierto = true;

        AplicarMicro();
    }

    public static void CambiarSilencio(string idJugador)
    {
        if (string.IsNullOrEmpty(idJugador))
            return;

        bool silenciar = !silenciados.Remove(idJugador);

        if (silenciar)
            silenciados.Add(idJugador);

        VivoxParticipant p = Participante(idJugador);

        if (p == null)
            return;

        if (silenciar)
            p.MutePlayerLocally();
        else
            p.UnmutePlayerLocally();
    }

    // Esta en el canal de voz de la mesa (si no, ni se le oye ni se le puede silenciar).
    public static bool EnLaVoz(string idJugador) => Participante(idJugador) != null;

    public static bool Hablando(string idJugador)
    {
        VivoxParticipant p = Participante(idJugador);
        return p != null && p.SpeechDetected && !silenciados.Contains(idJugador);
    }

    public static bool YoHablando
    {
        get
        {
            if (!EnCanal || !MicroAbierto)
                return false;

            foreach (VivoxParticipant p in Participantes())
                if (p.IsSelf)
                    return p.SpeechDetected;

            return false;
        }
    }

    // Alguien de la mesa (tu tambien) esta hablando ahora mismo: MusicaMus baja la musica para que se le entienda.
    public static bool AlguienHabla
    {
        get
        {
            foreach (VivoxParticipant p in Participantes())
                if (p.SpeechDetected && (p.IsSelf ? MicroAbierto : !silenciados.Contains(p.PlayerId)))
                    return true;

            return false;
        }
    }

    private static VivoxParticipant Participante(string idJugador)
    {
        if (string.IsNullOrEmpty(idJugador))
            return null;

        foreach (VivoxParticipant p in Participantes())
            if (p.PlayerId == idJugador)
                return p;

        return null;
    }

    private static IEnumerable<VivoxParticipant> Participantes()
    {
        if (!EnCanal || !iniciado)
            yield break;

        if (!VivoxService.Instance.ActiveChannels.TryGetValue(canalActual, out var lista) || lista == null)
            yield break;

        foreach (VivoxParticipant p in lista)
            if (p != null)
                yield return p;
    }
#endif
}
