using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

// CHAT DE VOZ EN LA MESA (VozMus, con Unity Vivox). Ver Docs/ESTILO_UI.md, "Chat de voz".
//  - Entras en la voz al sentarte si hay otra persona sentada (contra bots solos no hace falta).
//  - Boton redondo del micro junto al minimapa: naranja = abierto, gris y tachado = cerrado.
//    Mientras hablas late un aro verde a su alrededor.
//  - En el minimapa, la cara de quien habla lleva un aro verde que late. Tocando la cara de otro le silencias
//    (solo para ti): sale una marca con el micro tachado. Tocando la tuya abres o cierras tu micro.
public partial class VistaMesaOnlineMus
{
    private const float TamBotonMicro = 118f;   // 44 pt en el iPhone (Docs/ESTILO_UI.md, apartado 6)
    private const float TamZonaVozMapa = 160f;  // zona de toque de cada cara del minimapa (va escalado)

    private Button botonMicro;
    private Image iconoMicro, aroMicro;
    private bool microPintadoAbierto = true;
    private bool microPintado;

    private sealed class VozSitio
    {
        public Button Zona;
        public Image Aro, Marca, Icono;
    }

    private readonly VozSitio[] vozMapa = new VozSitio[4];

    // ------------------------------------------------------------------ cada frame

    private void ActualizarVoz(bool enMesa, bool revision)
    {
        bool quiero = enMesa && !DemoActiva && SentadoConOtraPersona();
        VozMus.Mantener(enMesa ? partida.CanalVozVisto : "", quiero);
        ActualizarBotonMicro(quiero && VozMus.Disponible && VozMus.Activo && !revision && !taquillaAbierta);
    }

    // Tu en una silla y al menos otra persona (no bot) en otra.
    private bool SentadoConOtraPersona()
    {
        NetworkManager red = NetworkManager.Singleton;

        if (red == null || !red.IsListening)
            return false;

        bool yo = false, otro = false;

        for (int p = 0; p < 4; p++)
        {
            ulong cliente = partida.ClienteEnSitio(p);

            if (cliente == PartidaOnlineMus.SinCliente)
                continue;

            if (cliente == red.LocalClientId)
                yo = true;
            else if (!partida.PartidaEmpezada || !partida.Estado.EsBot(p))
                otro = true;
        }

        return yo && otro;
    }

    // ------------------------------------------------------------------ boton del micro

    private void CrearBotonMicro()
    {
        botonMicro = Boton(raizUI, "gris", "", new Vector2(TamBotonMicro, TamBotonMicro), AlTocarMicro);
        // Junto al minimapa, por la derecha (el minimapa va escalado: 0,7 en el movil y 1,12 en el ordenador).
        float anchoMapa = TamMapa * (HudMovil ? EscalaMapaMovil : 1.12f);
        Rect(botonMicro.gameObject, raizUI, Vector2.zero, new Vector2(20 + anchoMapa + 16, 20), new Vector2(TamBotonMicro, TamBotonMicro));
        botonMicro.GetComponentInChildren<TMPro.TextMeshProUGUI>(true).gameObject.SetActive(false);

        // Aro verde que late mientras hablas (detras del boton).
        GameObject aro = new("AroVoz", typeof(RectTransform), typeof(Image));
        RectTransform ra = Rect(aro, botonMicro.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TamBotonMicro + 28, TamBotonMicro + 28));
        ra.pivot = new Vector2(0.5f, 0.5f);
        ra.SetAsFirstSibling();
        aroMicro = aro.GetComponent<Image>();
        aroMicro.sprite = SpriteUI("anillo", 0);
        aroMicro.raycastTarget = false;
        aroMicro.enabled = false;

        GameObject icono = new("Icono", typeof(RectTransform), typeof(Image));
        RectTransform ri = Rect(icono, botonMicro.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(64, 64));
        ri.pivot = new Vector2(0.5f, 0.5f);
        iconoMicro = icono.GetComponent<Image>();
        iconoMicro.raycastTarget = false;
        iconoMicro.color = Tinta;

        botonMicro.gameObject.SetActive(false);
    }

    private void AlTocarMicro()
    {
        if (VozMus.PermisoDenegado)
            AvisoVoz("Sin permiso de micrófono: actívalo en Ajustes. Mientras, solo escuchas.");

        VozMus.CambiarMicro();
    }

    // En partida, en el cartel de avisos de la mesa; antes de empezar, en el aviso de arriba.
    private void AvisoVoz(string texto)
    {
        if (partida.PartidaEmpezada)
            Avisar(texto, 3.5f);
        else
            MostrarAvisoMonedas(texto);
    }

    private void ActualizarBotonMicro(bool ver)
    {
        if (botonMicro == null)
            CrearBotonMicro();

        if (botonMicro.gameObject.activeSelf != ver)
            botonMicro.gameObject.SetActive(ver);

        if (!ver)
            return;

        bool abierto = VozMus.MicroAbierto && !VozMus.PermisoDenegado;

        if (!microPintado || abierto != microPintadoAbierto)
        {
            microPintado = true;
            microPintadoAbierto = abierto;
            PintarPestana(botonMicro, abierto);
            iconoMicro.sprite = IconosMus.Sprite(abierto ? IconoMus.Micro : IconoMus.MicroTachado);
            iconoMicro.color = abierto ? PaletaMus.Crema : Tinta;   // como el texto de un chip
        }

        // Conectando: algo apagado. Hablando: aro verde que late.
        botonMicro.GetComponent<Image>().color = VozMus.EnCanal ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        bool hablo = VozMus.YoHablando;
        aroMicro.enabled = hablo;

        if (hablo)
            aroMicro.color = ColorAroVoz();
    }

    private static Color ColorAroVoz()
    {
        float pulso = VibracionMus.ReducirMovimiento ? 1f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
        Color c = PaletaMus.Verde;
        c.a = 0.55f + 0.45f * pulso;
        return c;
    }

    // ------------------------------------------------------------------ caras del minimapa

    // Zona de toque y aro: se crean los primeros (detras de todo lo de la cara).
    private void CrearVozMapaFondo(int puesto, RectTransform raiz)
    {
        VozSitio v = vozMapa[puesto] = new VozSitio();

        GameObject zona = new("ZonaVoz", typeof(RectTransform), typeof(Image), typeof(Button));
        Rect(zona, raiz, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TamZonaVozMapa, TamZonaVozMapa)).pivot = new Vector2(0.5f, 0.5f);
        zona.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);   // invisible, solo recoge el toque
        v.Zona = zona.GetComponent<Button>();
        v.Zona.transition = Selectable.Transition.None;
        int p = puesto;
        v.Zona.onClick.AddListener(() => AlTocarCaraVoz(p));
        zona.AddComponent<BotonVivoMus>();
        v.Zona.enabled = false;

        v.Aro = Imagen("AroVoz", raiz, "anillo", TamCaraMapa + 40f, PaletaMus.Verde);
        v.Aro.enabled = false;
    }

    // Marca del micro tachado (a quien has silenciado): encima de todo, abajo a la derecha de la cara.
    private void CrearVozMapaMarca(int puesto, RectTransform raiz)
    {
        VozSitio v = vozMapa[puesto];
        v.Marca = Imagen("MarcaVoz", raiz, "circulo", 44f, PaletaMus.MaderaOscura);
        v.Marca.rectTransform.anchoredPosition = new Vector2(TamCaraMapa * 0.38f, -TamCaraMapa * 0.3f);
        v.Icono = Imagen("Icono", v.Marca.rectTransform, "circulo", 32f, PaletaMus.Crema);
        v.Icono.sprite = IconosMus.Sprite(IconoMus.MicroTachado);
        v.Marca.gameObject.SetActive(false);
    }

    private void AlTocarCaraVoz(int puesto)
    {
        if (puesto == partida.PuestoLocal)
        {
            AlTocarMicro();
            return;
        }

        string id = partida.IdJugadorEnSitio(puesto);
        VozMus.CambiarSilencio(id);
        AvisoVoz(VozMus.Silenciado(id)
            ? "Has silenciado a " + NombreCorto(puesto, 16) + ". Toca su cara para volver a oírle."
            : "Vuelves a oír a " + NombreCorto(puesto, 16) + ".");
    }

    private void ActualizarVozMapa(int puesto, int local)
    {
        VozSitio v = vozMapa[puesto];

        if (v == null)
            return;

        bool yo = puesto == local;
        string id = yo ? "" : partida.IdJugadorEnSitio(puesto);
        bool enVoz = VozMus.EnCanal && (yo || VozMus.EnLaVoz(id));
        bool habla = enVoz && (yo ? VozMus.YoHablando : VozMus.Hablando(id));
        bool silenciado = enVoz && !yo && VozMus.Silenciado(id);

        v.Zona.enabled = enVoz;
        v.Zona.GetComponent<Image>().raycastTarget = enVoz;
        v.Aro.enabled = habla;

        if (habla)
            v.Aro.color = ColorAroVoz();

        if (v.Marca.gameObject.activeSelf != silenciado)
            v.Marca.gameObject.SetActive(silenciado);
    }
}
