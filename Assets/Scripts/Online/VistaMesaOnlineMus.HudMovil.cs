using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD DE LA PARTIDA EN EL MOVIL (Docs/ESTILO_UI.md, apartado 6). En el ordenador sigue el de siempre.
//  - Arriba, una tira fina:
//      · marcador sin "NOSOTROS / ELLOS": cada pareja con los colores de sus dos jugadores
//        (los tuyos primero, y el tuyo con un aro dorado) y sus tantos;
//      · los cinco lances en pastillas: el que se juega en oro y los ya jugados con un punto verde.
//        Al tocar una pastilla sale su detalle (quien es mano, que se llevo cada pareja...).
//  - Abajo, una sola tarjeta de papel con la pregunta ("TE TOCA: MUS?"), el tiempo y los botones,
//    para que lo que lees este justo encima de lo que pulsas. La explicacion larga sale al tocar la pregunta.
//  - Botones de unos 44 pt de alto (lo que pide Apple para tocar con el dedo).
public partial class VistaMesaOnlineMus
{
    // En el editor se elige en el menu "Mus TINKO > Probar HUD de movil" (Assets/Editor/HudMovilMenuMus.cs).
    public const string ClaveProbarHudMovil = "MusTinko.ProbarHudMovil";

    public static bool ProbarHudMovilEnEditor
    {
        get
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(ClaveProbarHudMovil, true);
#else
            return false;
#endif
        }
    }

    private static bool HudMovil => Application.isMobilePlatform || ProbarHudMovilEnEditor;

    private const float AltoFranja = 76f;
    private const float MargenTarjeta = 16f;
    private const string ClaveAyudaMovil = "MusTinko.AyudaMovil";
    private static readonly Color TintaSuave = PaletaMus.TintaSuave;
    private static readonly string[] NombresLances = { "MUS", "GRANDE", "CHICA", "PARES", "JUEGO" };
    private static readonly float[] AnchosPastilla = { 130, 190, 170, 170, 175 };

    // Marcador: 0 y 1 tu pareja (0 = tu), 2 y 3 la otra.
    private readonly Image[] puntosPareja = new Image[4];
    private TextMeshProUGUI txtNuestrosMovil, txtSuyosMovil, txtLimiteMovil;

    private readonly Image[] pastillas = new Image[5];
    private readonly TextMeshProUGUI[] txtPastillas = new TextMeshProUGUI[5];
    private readonly GameObject[] hechoPastillas = new GameObject[5];
    private readonly string[] detallesLanceMovil = new string[5];
    private GameObject cajaDetalleLance;
    private TextMeshProUGUI txtDetalleLance;
    private float finDetalleLance;
    private int lanceDetalle = -1;

    private GameObject tarjetaTurno;
    private GameObject marcaAyuda;
    private TextMeshProUGUI txtSegundosMovil;

    private TextMeshProUGUI txtEtiquetaSenasMovil;

    private bool AyudaAbiertaMovil
    {
        get => PlayerPrefs.GetInt(ClaveAyudaMovil, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ClaveAyudaMovil, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // ------------------------------------------------------------------ crear

    private void CrearHudMovil()
    {
        grupoHud = new GameObject("HUD", typeof(RectTransform));
        RectTransform hud = grupoHud.GetComponent<RectTransform>();
        hud.SetParent(raizUI, false);
        hud.anchorMin = new Vector2(0f, 1f);
        hud.anchorMax = new Vector2(1f, 1f);
        hud.pivot = new Vector2(0.5f, 1f);
        hud.anchoredPosition = new Vector2(0f, -14f);
        hud.sizeDelta = new Vector2(0f, AltoFranja);

        CrearMarcadorMovil();
        CrearPastillasLances();

        // La pregunta y su explicacion: se meten en la tarjeta de abajo en MontarTarjetaTurno.
        cajaBanner = new GameObject("Pregunta", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        cajaBanner.transform.SetParent(raizUI, false);
        Image toque = cajaBanner.GetComponent<Image>();
        toque.color = new Color(1f, 1f, 1f, 0f);   // invisible, solo para poder tocarla
        Button abrirAyuda = cajaBanner.GetComponent<Button>();
        abrirAyuda.transition = Selectable.Transition.None;
        abrirAyuda.onClick.AddListener(() =>
        {
            AyudaAbiertaMovil = !AyudaAbiertaMovil;
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta);
            VibracionMus.Seleccion();
        });
        LayoutElement le = cajaBanner.GetComponent<LayoutElement>();
        le.preferredHeight = 60;
        le.minWidth = 600;
        txtBanner = Texto(cajaBanner.transform, "", 44, Tinta, true, TextAlignmentOptions.MidlineLeft, false);
        txtBanner.rectTransform.offsetMax = new Vector2(-150, txtBanner.rectTransform.offsetMax.y);

        // Los segundos que te quedan, en la misma linea que la pregunta (la barra de debajo es fina).
        GameObject seg = new("Segundos", typeof(RectTransform));
        Rect(seg, cajaBanner.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(96, 56));
        txtSegundosMovil = Texto(seg.transform, "", 36, Tinta, true, TextAlignmentOptions.MidlineRight, false);

        GameObject marca = new("MarcaAyuda", typeof(RectTransform));
        Rect(marca, cajaBanner.transform, new Vector2(1f, 0.5f), new Vector2(-100, 0), new Vector2(50, 50));
        Texto(marca.transform, "?", 38, TintaSuave, true, TextAlignmentOptions.Center, false);
        marcaAyuda = marca;

        cajaAyuda = new GameObject("Ayuda", typeof(RectTransform), typeof(LayoutElement));
        cajaAyuda.transform.SetParent(raizUI, false);
        cajaAyuda.GetComponent<LayoutElement>().preferredHeight = 48;
        txtAyuda = Texto(cajaAyuda.transform, "", 30, TintaSuave, false, TextAlignmentOptions.MidlineLeft, false);

        // Aviso de senas: corto y arriba, debajo de la tira.
        GameObject sena = new("AvisoSena", typeof(RectTransform));
        Rect(sena, raizUI, new Vector2(0.5f, 1f), new Vector2(0, -(14 + AltoFranja + 12)), new Vector2(1000, 48));
        txtAvisoSena = Texto(sena.transform, "", 32, new Color(1f, 0.85f, 0.45f));
    }

    private void CrearMarcadorMovil()
    {
        GameObject chip = Panel("Marcador", grupoHud.transform, "panel_madera_oscura", new Vector2(0f, 1f), new Vector2(20, 0), new Vector2(330, AltoFranja));
        HorizontalLayoutGroup h = chip.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(18, 18, 8, 8);
        h.spacing = 8;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        chip.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        puntosPareja[0] = PuntoPareja(chip.transform, true);
        puntosPareja[1] = PuntoPareja(chip.transform, false);
        txtNuestrosMovil = Texto(Hueco(chip.transform, "Nuestros", 66, 60), "0", 50, Oro, true);
        txtLimiteMovil = Texto(Hueco(chip.transform, "Limite", 62, 60), "", 24, CremaApagada);
        txtSuyosMovil = Texto(Hueco(chip.transform, "Suyos", 66, 60), "0", 50, Oro, true);
        puntosPareja[2] = PuntoPareja(chip.transform, false);
        puntosPareja[3] = PuntoPareja(chip.transform, false);
    }

    // Un circulo del color de un jugador; el tuyo lleva un aro dorado.
    private Image PuntoPareja(Transform padre, bool tuyo)
    {
        Transform hueco = Hueco(padre, "Punto", 32, 32);
        GameObject go = new("Color", typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(hueco, false);
        Estirar(rt, 0);
        Image img = go.GetComponent<Image>();
        img.sprite = SpriteUI("circulo", 0);
        img.raycastTarget = false;

        if (tuyo)
        {
            GameObject aro = new("Aro", typeof(RectTransform), typeof(Image));
            RectTransform ra = aro.GetComponent<RectTransform>();
            ra.SetParent(hueco, false);
            Estirar(ra, -5);
            Image a = aro.GetComponent<Image>();
            a.sprite = SpriteUI("anillo", 0);
            a.color = Oro;
            a.raycastTarget = false;
        }

        return img;
    }

    private void CrearPastillasLances()
    {
        GameObject fila = new("Lances", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        Rect(fila, grupoHud.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900, AltoFranja));
        HorizontalLayoutGroup h = fila.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 10;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        fila.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        for (int i = 0; i < 5; i++)
        {
            int indice = i;
            GameObject p = new("Lance_" + NombresLances[i], typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            p.transform.SetParent(fila.transform, false);
            LayoutElement le = p.GetComponent<LayoutElement>();
            le.preferredWidth = AnchosPastilla[i];
            le.preferredHeight = AltoFranja;
            pastillas[i] = p.GetComponent<Image>();
            pastillas[i].sprite = SpriteUI("panel_madera", 30);
            pastillas[i].type = Image.Type.Sliced;
            Button b = p.GetComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => MostrarDetalleLance(indice));
            p.AddComponent<BotonVivoMus>();
            txtPastillas[i] = Texto(p.transform, NombresLances[i], 34, Crema, true);

            // Lance ya jugado: un punto verde en la esquina.
            GameObject hecho = new("Hecho", typeof(RectTransform), typeof(Image));
            Rect(hecho, p.transform, new Vector2(1f, 1f), new Vector2(-6, -6), new Vector2(20, 20));
            Image ih = hecho.GetComponent<Image>();
            ih.sprite = SpriteUI("circulo", 0);
            ih.color = Verde;
            ih.raycastTarget = false;
            hechoPastillas[i] = hecho;
            hecho.SetActive(false);
        }

        cajaDetalleLance = Panel("DetalleLance", grupoHud.transform, "panel_pergamino", new Vector2(0.5f, 1f), new Vector2(0, -(AltoFranja + 10)), new Vector2(620, 110));
        txtDetalleLance = Texto(cajaDetalleLance.transform, "", 32, Tinta, false, TextAlignmentOptions.Center, false);
        txtDetalleLance.rectTransform.offsetMin = new Vector2(20, 10);
        txtDetalleLance.rectTransform.offsetMax = new Vector2(-20, -10);
        cajaDetalleLance.SetActive(false);
    }

    private void MostrarDetalleLance(int i)
    {
        bool cerrar = lanceDetalle == i && Time.unscaledTime < finDetalleLance;
        lanceDetalle = cerrar ? -1 : i;
        finDetalleLance = cerrar ? 0f : Time.unscaledTime + 3.5f;
    }

    // SENAS en el movil: una fila de madera oscura justo encima de la tarjeta del turno (o abajo del todo si
    // no te toca), con SOLO las senas que te dejan tus cartas: si tienes dos reyes, sale la chapa de la corona
    // con un 2 y la haces de un toque, sin abrir ningun panel. Si con tus cartas no hay ninguna, la fila no sale.
    // Cada sena es una chapa redonda (verde, dorada en el buen momento) con su icono y el nombre debajo.
    private const float LadoChapaSena = 120f;
    private const float AltoChapaSena = 166f;

    private sealed class ChapaSena
    {
        public Image Cuerpo;
        public Graphic Icono;
        public Image Sombra;
    }

    private readonly Dictionary<TipoSenalMus, ChapaSena> chapasSena = new();

    private void CrearFilaSenasMovil()
    {
        panelSenasUI = Panel("Senas", raizUI, "panel_madera_oscura", new Vector2(0.5f, 0f), new Vector2(0, MargenTarjeta), new Vector2(400, AltoChapaSena + 24));
        HorizontalLayoutGroup h = panelSenasUI.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(20, 16, 10, 10);
        h.spacing = 14;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        ContentSizeFitter f = panelSenasUI.AddComponent<ContentSizeFitter>();
        f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        txtEtiquetaSenasMovil = Texto(Hueco(panelSenasUI.transform, "Etiqueta", 230, AltoChapaSena), "SEÑA AL COMPAÑERO", 30, Oro, true);
        txtEtiquetaSenasMovil.enableWordWrapping = true;

        foreach (TipoSenalMus tipo in (TipoSenalMus[])System.Enum.GetValues(typeof(TipoSenalMus)))
        {
            TipoSenalMus t = tipo;
            botonesSenaUI[t] = CrearChapaSena(panelSenasUI.transform, t, () => HacerSenaLocal(t));
        }

        panelSenasUI.SetActive(false);
    }

    private Button CrearChapaSena(Transform padre, TipoSenalMus tipo, UnityEngine.Events.UnityAction alPulsar)
    {
        // Toda la chapa y su nombre son la zona de toque; el Image transparente solo recoge el dedo.
        GameObject go = new("Sena_" + tipo, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(padre, false);
        ((RectTransform)go.transform).sizeDelta = new Vector2(LadoChapaSena + 12, AltoChapaSena);
        LayoutElement le = go.GetComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = LadoChapaSena + 12;
        le.preferredHeight = AltoChapaSena;
        go.GetComponent<Image>().color = Color.clear;
        Button b = go.GetComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(alPulsar);
        go.AddComponent<BotonVivoMus>();

        ChapaSena c = new();
        Vector2 centro = new(0f, (AltoChapaSena - LadoChapaSena) / 2f);

        Image borde = CapaChapa(go.transform, "Borde", SpriteUI("circulo", 0), centro, LadoChapaSena, PaletaMus.Contorno);
        c.Cuerpo = CapaChapa(go.transform, "Cuerpo", IconosMus.Chapa(), centro, LadoChapaSena - 12, Verde);

        IconoMus? icono = tipo switch
        {
            TipoSenalMus.Duples => IconoMus.Naipes,
            TipoSenalMus.DosReyes or TipoSenalMus.TresReyes => IconoMus.Corona,
            TipoSenalMus.DosAses or TipoSenalMus.TresAses => IconoMus.Moneda,
            TipoSenalMus.Ciego => IconoMus.OjoCerrado,
            _ => null
        };

        if (icono.HasValue)
        {
            c.Sombra = CapaChapa(go.transform, "Sombra", IconosMus.Sprite(icono.Value), centro + new Vector2(0, -3), 64, new Color(PaletaMus.Contorno.r, PaletaMus.Contorno.g, PaletaMus.Contorno.b, 0.45f));
            c.Icono = CapaChapa(go.transform, "Icono", IconosMus.Sprite(icono.Value), centro, 64, Crema);
        }
        else
        {
            // 31: la cifra es el icono (por eso va mas grande que la escala de letra).
            GameObject cifra = new("Cifra", typeof(RectTransform));
            Rect(cifra, go.transform, new Vector2(0.5f, 0.5f), centro, new Vector2(LadoChapaSena, LadoChapaSena)).pivot = new Vector2(0.5f, 0.5f);
            c.Icono = Texto(cifra.transform, SenalesMus.Nombre(tipo), 56, Crema, true);
        }

        int cuantos = tipo is TipoSenalMus.DosReyes or TipoSenalMus.DosAses ? 2 : tipo is TipoSenalMus.TresReyes or TipoSenalMus.TresAses ? 3 : 0;

        if (cuantos > 0)
        {
            // Numerito en la esquina, como una insignia: madera oscura con el numero en oro.
            Vector2 esquina = centro + new Vector2(LadoChapaSena * 0.33f, -LadoChapaSena * 0.33f);
            CapaChapa(go.transform, "BordeNumero", SpriteUI("circulo", 0), esquina, 50, PaletaMus.Contorno);
            Image fondo = CapaChapa(go.transform, "Numero", SpriteUI("circulo", 0), esquina, 44, PaletaMus.MaderaOscura);
            TextMeshProUGUI numero = Texto(fondo.transform, cuantos.ToString(), EscalaLetraMus.Boton, Oro, true, TextAlignmentOptions.Center, false);
            numero.rectTransform.offsetMin = numero.rectTransform.offsetMax = Vector2.zero;
        }

        GameObject nombre = new("Nombre", typeof(RectTransform));
        Rect(nombre, go.transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(LadoChapaSena + 12, 44));
        Texto(nombre.transform, NombreChapaSena(tipo), EscalaLetraMus.Boton, Crema, true);

        borde.raycastTarget = false;
        chapasSena[tipo] = c;
        return b;
    }

    private static Image CapaChapa(Transform padre, string nombre, Sprite sprite, Vector2 pos, float lado, Color color)
    {
        GameObject go = new(nombre, typeof(RectTransform), typeof(Image));
        Rect(go, padre, new Vector2(0.5f, 0.5f), pos, new Vector2(lado, lado)).pivot = new Vector2(0.5f, 0.5f);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Debajo de la chapa basta con la carta: el 2 o el 3 ya lo dice el numerito.
    private static string NombreChapaSena(TipoSenalMus tipo) => tipo switch
    {
        TipoSenalMus.DosReyes or TipoSenalMus.TresReyes => "REYES",
        TipoSenalMus.DosAses or TipoSenalMus.TresAses => "ASES",
        TipoSenalMus.Ciego => "CIEGO",
        _ => SenalesMus.Nombre(tipo)
    };

    private void ActualizarFilaSenasMovil(EstadoPublicoMus e, bool puedeSenas)
    {
        EvaluadorManoMus.Resultado r = CartasMus.Evaluar(cartasLocalesMostradas);
        int posibles = 0;
        bool listo = partida.SenasConMirada ? SenaPosibleLocal() && Time.time - ultimaSena > 1.5f : true;

        foreach (KeyValuePair<TipoSenalMus, Button> par in botonesSenaUI)
        {
            bool puede = puedeSenas && !e.MusCorrido && PartidaMus.CumpleSenal(cartasLocalesMostradas, r, par.Key)
                         && (partida.SenasConMirada || !senasHechas.Contains(par.Key));
            par.Value.gameObject.SetActive(puede);
            par.Value.interactable = listo;
            posibles += puede ? 1 : 0;
        }

        bool ver = posibles > 0;
        panelSenasUI.SetActive(ver);

        if (!ver)
            return;

        // Os mirais y los rivales miran sus cartas: las chapas se ponen doradas para avisarte.
        // Sobre el dorado el icono va en tinta (el crema no se leeria); si aun no puedes, se apagan.
        bool dorado = MomentoPerfectoSena();
        Color cuerpo = dorado ? PaletaMus.Oros : Verde;
        Color icono = dorado ? Tinta : Crema;

        if (!listo)
        {
            cuerpo = Color.Lerp(cuerpo, PaletaMus.MaderaOscura, 0.55f);
            icono.a = 0.5f;
        }

        foreach (ChapaSena c in chapasSena.Values)
        {
            c.Cuerpo.color = cuerpo;
            c.Icono.color = icono;

            if (c.Icono is TextMeshProUGUI cifra)
                cifra.outlineWidth = dorado ? 0f : 0.18f;

            if (c.Sombra != null)
                c.Sombra.enabled = !dorado && listo;
        }

        string mirada = QuienMeMira();
        txtEtiquetaSenasMovil.text = !listo && mirada.Length > 0 ? mirada : "SEÑA AL COMPAÑERO";

        // Encima de la tarjeta del turno y del selector de envite, si estan.
        float y = MargenTarjeta;

        if (tarjetaTurno != null && tarjetaTurno.activeSelf)
            y += ((RectTransform)tarjetaTurno.transform).rect.height + 12f;

        if (panelEnviteUI != null && panelEnviteUI.activeSelf)
            y = ((RectTransform)panelEnviteUI.transform).anchoredPosition.y + ((RectTransform)panelEnviteUI.transform).rect.height + 12f;

        RectTransform rs = (RectTransform)panelSenasUI.transform;
        rs.anchoredPosition = new Vector2(0f, y);
    }

    // ZOOM en el movil: un boton con el ojo (naranja cuando esta puesto), en vez de "ZOOM: NO".
    private void AjustarBotonZoomMovil(Button zoom)
    {
        RectTransform rt = (RectTransform)zoom.transform;
        rt.sizeDelta = new Vector2(110, 90);
        rt.anchoredPosition = new Vector2(-20, -14);
        TextMeshProUGUI t = zoom.GetComponentInChildren<TextMeshProUGUI>(true);
        t.gameObject.SetActive(false);

        GameObject ojo = new("Ojo", typeof(RectTransform), typeof(Image));
        Rect(ojo, zoom.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(60, 60)).pivot = new Vector2(0.5f, 0.5f);
        Image img = ojo.GetComponent<Image>();
        img.sprite = SpriteUI("ojo", 0);
        img.preserveAspect = true;
        img.color = Tinta;
        img.raycastTarget = false;
    }

    private static Transform Hueco(Transform padre, string nombre, float ancho, float alto)
    {
        GameObject go = new(nombre, typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(padre, false);
        LayoutElement le = go.GetComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = ancho;
        le.preferredHeight = alto;
        return go.transform;
    }

    // La tarjeta de abajo junta pregunta, explicacion, tiempo y botones (se llama cuando ya existen todos).
    private void MontarTarjetaTurno()
    {
        tarjetaTurno = Panel("TarjetaTurno", raizUI, "panel_pergamino", new Vector2(0.5f, 0f), new Vector2(0, MargenTarjeta), new Vector2(700, 200));
        VerticalLayoutGroup v = tarjetaTurno.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(22, 22, 8, 14);
        v.spacing = 6;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        ContentSizeFitter f = tarjetaTurno.AddComponent<ContentSizeFitter>();
        f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        cajaBanner.transform.SetParent(tarjetaTurno.transform, false);
        cajaAyuda.transform.SetParent(tarjetaTurno.transform, false);

        // El reloj queda en una barra fina: los segundos se leen en la linea de la pregunta.
        relojPropio.transform.SetParent(tarjetaTurno.transform, false);
        relojPropio.AddComponent<LayoutElement>().preferredHeight = 14;
        Image fondoReloj = relojPropio.GetComponent<Image>();
        fondoReloj.sprite = SpriteUI("barra_fondo", 6);
        RectTransform barraReloj = (RectTransform)relojPropio.transform.Find("Barra");
        barraReloj.offsetMin = new Vector2(3, 3);
        barraReloj.offsetMax = new Vector2(-3, -3);
        relojPropio.transform.Find("Segundos").gameObject.SetActive(false);

        // Los botones van sobre el papel de la tarjeta: la barra pierde su propio fondo.
        barraAcciones.transform.SetParent(tarjetaTurno.transform, false);
        barraAcciones.GetComponent<Image>().enabled = false;
        DestroyImmediate(barraAcciones.GetComponent<ContentSizeFitter>());
        HorizontalLayoutGroup h = barraAcciones.GetComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(0, 0, 6, 0);
        h.childForceExpandWidth = false;

        tarjetaTurno.SetActive(false);
    }

    // ------------------------------------------------------------------ actualizar

    private void ActualizarFranjaMovil(EstadoPublicoMus e, FaseMus fase, int local, int nuestros, int suyos, int limite, int activa, bool corrido)
    {
        int yo = local >= 0 ? local : 0;
        int[] sillas = { yo, (yo + 2) % 4, (yo + 1) % 4, (yo + 3) % 4 };

        for (int k = 0; k < 4; k++)
            puntosPareja[k].color = ColoresJugadoresMus.ColorDe(sillas[k]);

        txtNuestrosMovil.text = nuestros.ToString();
        txtSuyosMovil.text = suyos.ToString();
        txtLimiteMovil.text = "a " + limite;
        txtPastillas[4].text = modoUltimoLance ?? "JUEGO";

        for (int i = 0; i < 5; i++)
        {
            bool esActiva = i == activa && e.EnCurso && fase != FaseMus.FinMano;
            pastillas[i].sprite = SpriteUI(esActiva ? "boton_dorado" : "panel_madera", esActiva ? 22 : 30);
            txtPastillas[i].color = esActiva ? Tinta : Crema;
            txtPastillas[i].outlineWidth = esActiva ? 0f : 0.18f;
            string resultado = i > 0 ? resultadosLance[i - 1] : null;
            hechoPastillas[i].SetActive(!esActiva && !string.IsNullOrEmpty(resultado));

            detallesLanceMovil[i] = i == 0
                ? (corrido ? "Mus corrido: el que corte será mano" : "Ronda " + e.RondaMus + " · Mano: " + Nombre(e.Mano))
                : string.IsNullOrEmpty(resultado) ? "Aún no se ha jugado" : resultado.Replace("\n", " ");
        }

        bool verDetalle = lanceDetalle >= 0 && Time.unscaledTime < finDetalleLance;
        cajaDetalleLance.SetActive(verDetalle);

        if (verDetalle)
            txtDetalleLance.text = "<b>" + NombresLances[lanceDetalle] + "</b>  " + detallesLanceMovil[lanceDetalle];
    }

    private void PonerPreguntaMovil(EstadoPublicoMus e, int local, string banner, string ayuda)
    {
        // Cuando te toca en un lance, en grande lo que pasa ("Te envidan 2 a GRANDE") en vez de
        // "TE TOCA RESPONDER" con lo importante en letra pequena debajo.
        bool temporal = avisoTemporal != null && Time.time < finAvisoTemporal;
        bool miTurno = local >= 0 && e.JugadorActual == local && cola.Count == 0;

        if (!temporal && miTurno && e.EnCurso && PartidaMus.EsLance(e.FaseActual))
        {
            string lance = e.FaseActual == FaseMus.JuegoPunto ? modoUltimoLance ?? "JUEGO" : NombreLanceMapa(e.FaseActual);

            if (e.EstadoEnvite == (int)MotorEnvitesMus.EstadoEnvite.OrdagoPendiente)
            {
                banner = "¡Órdago a " + lance + "!";
                ayuda = "Si lo quieres, se acaba la partida";
            }
            else if (e.EstadoEnvite == (int)MotorEnvitesMus.EstadoEnvite.PendienteRespuesta)
            {
                banner = "Te envidan " + e.TantosApostados + " a " + lance;
                ayuda = null;
            }
            else
            {
                banner = "Te toca hablar: " + lance;
                ayuda = "Paso, envido u órdago";
            }
        }

        bool hayAyuda = !string.IsNullOrEmpty(ayuda);
        cajaBanner.SetActive(!string.IsNullOrEmpty(banner));
        txtBanner.text = banner ?? "";
        marcaAyuda.SetActive(hayAyuda && !AyudaAbiertaMovil);
        cajaAyuda.SetActive(hayAyuda && AyudaAbiertaMovil);
        txtAyuda.text = ayuda ?? "";
    }

    // La tarjeta se ve si tiene algo dentro; y el selector de envite se pone encima de ella.
    private void ActualizarTarjetaTurno()
    {
        if (tarjetaTurno == null)
            return;

        bool ver = grupoHud.activeSelf && (cajaBanner.activeSelf || barraAcciones.activeSelf || relojPropio.activeSelf);

        if (tarjetaTurno.activeSelf != ver)
            tarjetaTurno.SetActive(ver);

        txtSegundosMovil.text = relojPropio.activeSelf ? txtRelojPropio.text : "";

        if (panelEnviteUI != null && panelEnviteUI.activeSelf)
        {
            float alto = ver ? ((RectTransform)tarjetaTurno.transform).rect.height : 0f;
            RectTransform re = (RectTransform)panelEnviteUI.transform;
            re.anchoredPosition = new Vector2(re.anchoredPosition.x, MargenTarjeta + alto + 12f);
        }
    }
}
