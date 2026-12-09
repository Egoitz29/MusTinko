using TMPro;
using UnityEngine;
using UnityEngine.UI;

// PARA SEGUIR LA PARTIDA SIN HISTORIAL
//  - "Pensando": mientras le toca a otro (y la mesa ya ha ensenado lo anterior), su bocadillo muestra
//    unos puntos que se mueven. Asi sabes a quien se espera. Lo que tardan los bots en pensar lo pone
//    el servidor segun la jugada (PartidaOnlineMus.TiempoPensando).
//  - Rotulo de lance: al cerrarse cada lance sale unos segundos una franja con el lance, lo que ha pasado
//    y, si alguien se lleva tantos ya, los colores de esa pareja y "+N". Tambien queda en su pastilla.
public partial class VistaMesaOnlineMus
{
    private const float SegundosRotulo = 2.6f;
    private const float EntradaRotulo = 0.18f;

    private int pensandoEn = -1;

    private GameObject rotuloLance;
    private CanvasGroup grupoRotulo;
    private TextMeshProUGUI txtRotuloNombre, txtRotuloTexto, txtRotuloTantos;
    private readonly Image[] puntosRotulo = new Image[2];
    private GameObject huecoPuntosRotulo;
    private float inicioRotulo = -10f;
    private float yRotulo;

    // ------------------------------------------------------------------ pensando

    private void ActualizarPensando(bool enJuego)
    {
        if (!InterfazNuevaActiva)
            return;

        int turno = enJuego && Time.time >= proximoVisual ? TurnoVisible() : -1;

        if (turno == partida.PuestoLocal)
            turno = -1;

        int sitio = turno >= 0 ? Relativo(turno) : -1;

        // Al que ya no le toca se le quitan los puntos (si dijo algo, su bocadillo ya lo ha cambiado).
        if (pensandoEn >= 0 && pensandoEn != sitio)
        {
            BocadilloUI viejo = bocadillosUI[pensandoEn];

            if (viejo != null && EsPensando(viejo))
                viejo.Visible = false;

            pensandoEn = -1;
        }

        if (sitio < 0 || bocadillosUI[sitio] == null)
            return;

        string puntos = new('.', 1 + (int)(Time.time * 3f) % 3);
        BocadilloUI b = bocadillosUI[sitio];

        if (pensandoEn != sitio)
        {
            MostrarBocadilloUI(sitio, puntos, Tinta, true);
            pensandoEn = sitio;
        }
        else if (b.Visible && EsPensando(b))
        {
            b.Texto.text = puntos;
        }
    }

    private static bool EsPensando(BocadilloUI b) => b.Texto.text.Length > 0 && b.Texto.text[0] == '.';

    // ------------------------------------------------------------------ rotulo de lance

    private void CrearRotuloLance()
    {
        yRotulo = HudMovil ? -(14f + AltoFranja + 14f) : -350f;
        rotuloLance = Panel("RotuloLance", raizUI, "panel_madera_oscura", new Vector2(0.5f, 1f), new Vector2(0, yRotulo), new Vector2(900, 84));
        grupoRotulo = rotuloLance.AddComponent<CanvasGroup>();
        grupoRotulo.blocksRaycasts = false;
        HorizontalLayoutGroup h = rotuloLance.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(14, 26, 10, 10);
        h.spacing = 16;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        rotuloLance.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        // El lance en una placa dorada, como la pastilla de arriba.
        GameObject chip = new("Lance", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        chip.transform.SetParent(rotuloLance.transform, false);
        LayoutElement le = chip.GetComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = 190;
        le.preferredHeight = 62;
        Image img = chip.GetComponent<Image>();
        img.sprite = SpriteUI("boton_dorado", 22);
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        txtRotuloNombre = Texto(chip.transform, "", 34, Tinta, true, TextAlignmentOptions.Center, false);

        txtRotuloTexto = Texto(Hueco(rotuloLance.transform, "Texto", 470, 62), "", 32, Crema, false, TextAlignmentOptions.MidlineLeft);

        GameObject puntos = new("Pareja", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        puntos.transform.SetParent(rotuloLance.transform, false);
        HorizontalLayoutGroup hp = puntos.GetComponent<HorizontalLayoutGroup>();
        hp.spacing = 6;
        hp.childAlignment = TextAnchor.MiddleCenter;
        hp.childControlWidth = hp.childControlHeight = true;
        hp.childForceExpandWidth = hp.childForceExpandHeight = false;
        puntosRotulo[0] = PuntoPareja(puntos.transform, false);
        puntosRotulo[1] = PuntoPareja(puntos.transform, false);
        huecoPuntosRotulo = puntos;

        txtRotuloTantos = Texto(Hueco(rotuloLance.transform, "Tantos", 80, 62), "", 46, Oro, true);
        rotuloLance.SetActive(false);
    }

    private void MostrarRotuloLance(EventoMus e)
    {
        if (rotuloLance == null)
            return;

        txtRotuloNombre.text = e.Fase == FaseMus.JuegoPunto ? modoUltimoLance ?? "JUEGO" : NombreLanceMapa(e.Fase);
        int local = partida.PuestoLocal;
        bool ganaAlguien = false;

        switch ((MotorEnvitesMus.EstadoEnvite)e.Dato)
        {
            case MotorEnvitesMus.EstadoEnvite.Rechazado:
                int pareja = e.Jugador;
                ganaAlguien = pareja >= 0;
                txtRotuloTexto.text = local < 0 ? "No querido" : pareja == local % 2 ? "No quieren" : "No queremos";
                txtRotuloTantos.text = "+" + Mathf.Max(1, e.Accion.Valor);

                if (ganaAlguien)
                {
                    puntosRotulo[0].color = ColoresJugadoresMus.ColorDe(pareja);
                    puntosRotulo[1].color = ColoresJugadoresMus.ColorDe(pareja + 2);
                }
                break;

            case MotorEnvitesMus.EstadoEnvite.Aceptado:
                txtRotuloTexto.text = "Querido a " + e.Accion.Valor + " · se ve al final";
                break;

            case MotorEnvitesMus.EstadoEnvite.OrdagoAceptado:
                txtRotuloTexto.text = "¡Órdago querido! Se ven las cartas";
                break;

            default:
                txtRotuloTexto.text = "En paso · se ve al final";
                break;
        }

        huecoPuntosRotulo.SetActive(ganaAlguien);
        txtRotuloTantos.transform.parent.gameObject.SetActive(ganaAlguien);
        inicioRotulo = Time.unscaledTime;
        rotuloLance.SetActive(true);
        SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta);

        if (ganaAlguien && local >= 0 && e.Jugador == local % 2)
        {
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Amarracos);
            VibracionMus.Aviso(VibracionMus.TipoAviso.Exito);
        }
    }

    // Entra bajando un poco y apareciendo; al final se desvanece.
    private void ActualizarRotuloLance(bool ver)
    {
        if (rotuloLance == null)
            return;

        float t = Time.unscaledTime - inicioRotulo;
        bool activo = ver && t < SegundosRotulo;

        if (rotuloLance.activeSelf != activo)
            rotuloLance.SetActive(activo);

        if (!activo)
            return;

        float entrada = Mathf.Clamp01(t / EntradaRotulo);
        float salida = Mathf.Clamp01((SegundosRotulo - t) / 0.3f);
        grupoRotulo.alpha = Mathf.Min(entrada, salida);
        float bajada = VibracionMus.ReducirMovimiento ? 0f : (1f - entrada) * 24f;
        ((RectTransform)rotuloLance.transform).anchoredPosition = new Vector2(0f, yRotulo + bajada);
    }
}
