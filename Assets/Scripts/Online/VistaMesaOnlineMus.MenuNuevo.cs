using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// MENU PRINCIPAL (como la maqueta): barra a la izquierda y una pantalla por apartado.
//   INICIO        saludo con tu rango y copas, los 4 modos de juego, amigos conectados y reto de la semana
//   SALAS         salas por Internet (filtros, entrar, crear sala con opciones, entrar con codigo)
//   PERFIL        tu jugador: codigo de amigo, titulo, rango y copas, estadisticas, rangos y ultimas partidas
//   AMIGOS        lista con su estado, solicitudes, anadir por codigo, jugasteis hace poco
//   CLASIFICACION esta semana / global / amigos
//   TAQUILLA      (la de siempre)
//   MISMA WIFI    (desde Inicio) crear partida en la WiFi, IP, buscar y modo demo
// Todo se coloca en un marco de 1880x1000 que se escala para caber en cualquier pantalla.
public partial class VistaMesaOnlineMus
{
    private enum PantallaMenu { Inicio, Salas, Perfil, Amigos, Clasificacion, Wifi }

    private const float AnchoMarco = 1880f, AltoMarco = 1000f;
    private RectTransform marcoMenu, contenidoMenu;
    private PantallaMenu pantallaMenu = PantallaMenu.Inicio;
    private readonly Dictionary<PantallaMenu, GameObject> pantallasMenu = new();
    private readonly Dictionary<PantallaMenu, Button> botonesNav = new();
    private readonly Dictionary<PantallaMenu, Image> iconosNav = new();
    private RectTransform marcaNav;
    private bool marcaNavColocada;
    private float siguienteRefrescoMenu;
    private GameObject insigniaAmigos;
    private TextMeshProUGUI txtInsigniaAmigos;

    private static readonly Color CremaApagada = PaletaMus.CremaApagada;
    private static readonly Color Verde = PaletaMus.Verde;
    private static readonly Color RojoOscuro = PaletaMus.RojoOscuro;

    // Los cinco tamaños de letra de la guía (EscalaLetraMus); en el menú no se usa ningún otro.
    private const float TamTitulo = EscalaLetraMus.Titulo;
    private const float TamTarjeta = EscalaLetraMus.Tarjeta;
    private const float TamBoton = EscalaLetraMus.Boton;
    private const float TamTexto = EscalaLetraMus.Texto;
    private const float TamDetalle = EscalaLetraMus.Detalle;

    // ------------------------------------------------------------------ piezas

    private RectTransform Caja(string nombre, Transform padre, float x, float y, float w, float h, string sprite = null, Color? color = null)
    {
        GameObject go = sprite == null ? new GameObject(nombre, typeof(RectTransform)) : new GameObject(nombre, typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);

        if (sprite != null)
        {
            Image img = go.GetComponent<Image>();
            img.sprite = SpriteUI(sprite, sprite.StartsWith("panel") ? 30 : 12);
            img.type = Image.Type.Sliced;
            img.color = color ?? Color.white;
            img.raycastTarget = false;
        }

        return rt;
    }

    private TextMeshProUGUI Letra(Transform padre, float x, float y, float w, float h, string texto, float tam, Color color,
        bool titulo = false, TextAlignmentOptions alineacion = TextAlignmentOptions.TopLeft, bool contorno = true)
    {
        RectTransform rt = Caja("Texto", padre, x, y, w, h);
        TextMeshProUGUI t = Texto(rt, texto, tam, color, titulo, alineacion, contorno);
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        return t;
    }

    private Button BotonEn(Transform padre, float x, float y, float w, float h, string color, string texto, UnityAction accion, float tam = TamBoton)
    {
        Button b = Boton(padre, color, texto, new Vector2(w, h), accion, tam);
        RectTransform rt = b.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return b;
    }

    // Circulo con borde oscuro y una letra (la cara del jugador en las listas).
    private sealed class Cara
    {
        public RectTransform Raiz;
        public Image Fondo;
        public TextMeshProUGUI Letra;
    }

    private Cara Circulo(Transform padre, float x, float y, float tam)
    {
        Cara c = new();
        c.Raiz = Caja("Cara", padre, x, y, tam, tam);
        Image borde = Imagen("Borde", c.Raiz, "circulo", tam, new Color(0.07f, 0.04f, 0.02f, 1f));
        borde.rectTransform.anchorMin = borde.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        c.Fondo = Imagen("Fondo", c.Raiz, "circulo", tam - Mathf.Max(6f, tam * 0.08f), Color.white);
        c.Fondo.rectTransform.anchorMin = c.Fondo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        c.Letra = Texto(c.Raiz, "", tam * 0.55f, Tinta, true, TextAlignmentOptions.Center, false);
        c.Letra.rectTransform.offsetMin = c.Letra.rectTransform.offsetMax = Vector2.zero;
        return c;
    }

    private static Color ColorDeNombre(string nombre)
    {
        if (string.IsNullOrEmpty(nombre))
            return new Color(0.55f, 0.48f, 0.4f);

        int h = 0;
        foreach (char ch in nombre) h = h * 31 + ch;
        return ColoresJugadoresMus.Colores[Mathf.Abs(h) % ColoresJugadoresMus.Colores.Length];
    }

    private static string Inicial(string nombre) => string.IsNullOrEmpty(nombre) ? "?" : nombre.Substring(0, 1).ToUpperInvariant();

    // Barra de progreso (fondo oscuro y relleno).
    private Image Barra(Transform padre, float x, float y, float w, float h, string relleno = "barra_nosotros")
    {
        RectTransform fondo = Caja("Barra", padre, x, y, w, h, "barra_fondo");
        GameObject lleno = new("Relleno", typeof(RectTransform), typeof(Image));
        RectTransform rt = lleno.GetComponent<RectTransform>();
        rt.SetParent(fondo, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(0f, 0f);
        Image img = lleno.GetComponent<Image>();
        img.sprite = SpriteUI(relleno, 8);
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    private static void Llenar(Image relleno, float fraccion)
    {
        RectTransform fondo = (RectTransform)relleno.transform.parent;
        relleno.rectTransform.sizeDelta = new Vector2(fondo.sizeDelta.x * Mathf.Clamp01(fraccion), 0f);
    }

    private Button[] Chips(Transform padre, float x, float y, float ancho, float alto, float hueco, string[] textos, Action<int> alElegir, float tam = TamBoton)
    {
        Button[] b = new Button[textos.Length];

        for (int i = 0; i < textos.Length; i++)
        {
            int indice = i;
            b[i] = BotonEn(padre, x + i * (ancho + hueco), y, ancho, alto, "gris", textos[i], () => alElegir(indice), tam);
        }

        return b;
    }

    private void PintarChips(Button[] chips, int elegido)
    {
        for (int i = 0; i < chips.Length; i++)
            PintarPestana(chips[i], i == elegido);
    }

    // ------------------------------------------------------------------ crear

    private void CrearMenuNuevo()
    {
        marcoMenu = new GameObject("MarcoMenu", typeof(RectTransform)).GetComponent<RectTransform>();
        marcoMenu.SetParent(panelMenuUI.transform, false);
        marcoMenu.anchorMin = marcoMenu.anchorMax = marcoMenu.pivot = new Vector2(0.5f, 0.5f);
        marcoMenu.sizeDelta = new Vector2(AnchoMarco, AltoMarco);

        CrearNavegacion();
        contenidoMenu = Caja("Contenido", marcoMenu, 320, 0, 1560, 1000);

        pantallasMenu[PantallaMenu.Inicio] = CrearPantallaInicio();
        pantallasMenu[PantallaMenu.Salas] = CrearPantallaSalas();
        pantallasMenu[PantallaMenu.Perfil] = CrearPantallaPerfil();
        pantallasMenu[PantallaMenu.Amigos] = CrearPantallaAmigos();
        pantallasMenu[PantallaMenu.Clasificacion] = CrearPantallaClasificacion();
        pantallasMenu[PantallaMenu.Wifi] = CrearPantallaWifi();
        CrearAvisoMenu();
        IrA(PantallaMenu.Inicio);
    }

    private void IrA(PantallaMenu p)
    {
        PantallaMenu antes = pantallaMenu;
        pantallaMenu = p;
        siguienteRefrescoMenu = 0f;

        // La que sale se funde y la que entra llega desplazándose 40 unidades: desde la derecha si va
        // más abajo en la barra (o a Misma WiFi) y desde la izquierda si vuelve hacia arriba.
        bool animar = antes != p && pantallasMenu.TryGetValue(antes, out GameObject vieja) && vieja.activeInHierarchy;

        foreach (KeyValuePair<PantallaMenu, GameObject> par in pantallasMenu)
        {
            RectTransform rt = (RectTransform)par.Value.transform;

            if (par.Key == p)
            {
                par.Value.SetActive(true);

                if (animar)
                    AnimUIMus.Entrar(rt, new Vector2((int)p > (int)antes ? 40f : -40f, 0f));
            }
            else if (animar && par.Key == antes)
            {
                AnimUIMus.Salir(rt);
            }
            else
            {
                par.Value.SetActive(false);
            }
        }

        PintarNavegacion(p == PantallaMenu.Wifi ? PantallaMenu.Inicio : p);

#if !MUS_TINKO_SIN_INTERNET
        if (p == PantallaMenu.Salas)
            siguienteBusquedaSalas = 0f;

        // Los servicios de Unity no se arrancan desde Awake (el menu se crea ahi): se espera al primer fotograma.
        if (!menuEnMarcha)
            return;

        if (p == PantallaMenu.Inicio || p == PantallaMenu.Amigos)
            _ = SocialMus.Instancia.PrepararAmigos();

        if (p == PantallaMenu.Clasificacion)
        {
            podioAnimado = null;          // el podio vuelve a subir cada vez que se entra
            versionClasifPintada = -1;
            SocialMus.Instancia.CargarClasificacion(TipoClasificacion);
        }
#endif
    }

    private void CrearNavegacion()
    {
        RectTransform nav = Caja("Navegacion", marcoMenu, 0, 0, 300, 1000, "panel_madera_oscura");
        // Logo en dos lineas: con la letra de cartel "Mus TINKO" no cabe en una y pisaba el boton INICIO.
        TextMeshProUGUI logo = Letra(nav, 14, 10, 272, 120, "<size=70%>Mus</size>\nTINKO", TamTitulo, Oro, true, TextAlignmentOptions.Center);
        logo.lineSpacing = -28f;

        (PantallaMenu, string, IconoMus)[] items =
        {
            (PantallaMenu.Inicio, "INICIO", IconoMus.Naipe), (PantallaMenu.Salas, "SALAS", IconoMus.Puerta),
            (PantallaMenu.Perfil, "PERFIL", IconoMus.Txapela), (PantallaMenu.Amigos, "AMIGOS", IconoMus.Vasos),
            (PantallaMenu.Clasificacion, "CLASIFICACIÓN", IconoMus.Copa)
        };

        // La marca de la pestaña elegida va por debajo de las pestañas y se desliza de una a otra.
        marcaNav = Caja("MarcaPestana", nav, 16, 140, 268, 74, "boton_naranja");
        marcaNav.GetComponent<Image>().sprite = SpriteUI("boton_naranja", 22);

        for (int i = 0; i < items.Length; i++)
        {
            PantallaMenu destino = items[i].Item1;
            Button b = BotonEn(nav, 16, 140 + i * 88, 268, 74, "gris", items[i].Item2, () => IrA(destino));
            b.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f); // sin papel: texto sobre la madera
            iconosNav[destino] = PonerIcono(b, items[i].Item3);
            botonesNav[destino] = b;
        }

        PonerIcono(BotonEn(nav, 16, 140 + items.Length * 88, 268, 74, "morado", "TAQUILLA", AbrirTaquilla), IconoMus.Percha);

        // Aviso de solicitudes de amistad sobre el boton AMIGOS.
        RectTransform insignia = Caja("Insignia", botonesNav[PantallaMenu.Amigos].transform, 214, -8, 46, 46);
        Imagen("Fondo", insignia, "circulo", 46, new Color(0.75f, 0.2f, 0.16f)).rectTransform.anchorMin = Vector2.one * 0.5f;
        txtInsigniaAmigos = Texto(insignia, "", 24, Color.white, true, TextAlignmentOptions.Center, false);
        txtInsigniaAmigos.rectTransform.offsetMin = txtInsigniaAmigos.rectTransform.offsetMax = Vector2.zero;
        insigniaAmigos = insignia.gameObject;
        insigniaAmigos.SetActive(false);

        // Monedas y regalo diario.
        RectTransform caja = Caja("Monedas", nav, 18, 742, 264, 236, "panel_madera");
        Image moneda = Imagen("Moneda", caja, "moneda", 70, Color.white);
        Rect(moneda.gameObject, caja, new Vector2(0f, 1f), new Vector2(18, -18), new Vector2(70, 70));
        iconoMonedaMenu = moneda.rectTransform;
        txtSaldoMenu = Letra(caja, 98, 18, 154, 70, "", TamTarjeta, Oro, true, TextAlignmentOptions.MidlineLeft);
        txtEstadisticasMenu = Letra(caja, 12, 96, 240, 36, "", TamDetalle, Crema, false, TextAlignmentOptions.Center);
        txtEstadisticasMenu.enableWordWrapping = false;
        botonRegaloMenu = BotonEn(caja, 16, 140, 232, 76, "dorado", "REGALO +" + MonederoMus.RegaloDiario, () =>
        {
            if (MonederoMus.ReclamarRegalo())
            {
                MostrarAvisoMonedas("+" + MonederoMus.RegaloDiario + " monedas de regalo. ¡Vuelve mañana!");
                ParticulasUIMus.Chispas((RectTransform)botonRegaloMenu.transform);
                CobrarConMonedas((RectTransform)botonRegaloMenu.transform, MonederoMus.RegaloDiario);
            }
        });
    }

    // Icono a la izquierda del botón y el texto alineado detrás (barra lateral).
    private Image PonerIcono(Button b, IconoMus icono)
    {
        GameObject go = new("Icono", typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(b.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(12f, 0f);
        rt.sizeDelta = new Vector2(40f, 40f);
        Image img = go.GetComponent<Image>();
        img.sprite = IconosMus.Sprite(icono);
        img.raycastTarget = false;

        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        t.rectTransform.offsetMin = new Vector2(60f, t.rectTransform.offsetMin.y);
        t.rectTransform.offsetMax = new Vector2(-6f, t.rectTransform.offsetMax.y);
        t.enableWordWrapping = false;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.fontSizeMin = TamDetalle;
        img.color = t.color;
        return img;
    }

    // Pestaña elegida en crema sobre la marca naranja; las demás, en crema apagada sobre la madera.
    // La marca se desliza a la nueva pestaña (la primera vez se coloca sin animar).
    private void PintarNavegacion(PantallaMenu elegida)
    {
        foreach (KeyValuePair<PantallaMenu, Button> par in botonesNav)
        {
            bool activa = par.Key == elegida;
            TextMeshProUGUI t = par.Value.GetComponentInChildren<TextMeshProUGUI>(true);
            t.color = activa ? Crema : CremaApagada;
            t.outlineWidth = 0.18f;
            iconosNav[par.Key].color = t.color;
        }

        if (!botonesNav.TryGetValue(elegida, out Button destino))
            return;

        Vector2 sitio = ((RectTransform)destino.transform).anchoredPosition;

        if (!marcaNavColocada)
        {
            marcaNav.anchoredPosition = sitio;
            AnimUIMus.Desplazar(marcaNav, sitio, 0f);
            marcaNavColocada = true;
            return;
        }

        AnimUIMus.Desplazar(marcaNav, sitio, AnimUIMus.Pantalla, AnimUIMus.Curva.Rebote);
    }

    // ------------------------------------------------------------------ aviso / invitaciones

    private GameObject avisoMenu;
    private TextMeshProUGUI txtAvisoMenu;
    private Button botonAvisoSi, botonAvisoNo;

    private void CrearAvisoMenu()
    {
        RectTransform caja = Caja("AvisoMenu", contenidoMenu, 300, 0, 960, 112, "panel_pergamino");
        txtAvisoMenu = Letra(caja, 28, 14, 560, 84, "", TamTexto, Tinta, false, TextAlignmentOptions.MidlineLeft, false);
        botonAvisoSi = BotonEn(caja, 610, 20, 190, 72, "verde", "UNIRSE", AceptarInvitacion);
        botonAvisoNo = BotonEn(caja, 814, 20, 120, 72, "rojo", "NO", RechazarInvitacion);
        avisoMenu = caja.gameObject;
        avisoMenu.SetActive(false);
    }

    private void AceptarInvitacion()
    {
#if !MUS_TINKO_SIN_INTERNET
        SocialMus.Invitacion inv = SocialMus.Instancia.InvitacionPendiente;
        SocialMus.Instancia.InvitacionPendiente = null;

        if (inv != null)
        {
            GuardarNombre(campoNombreUI.text);
            SalaInternet()?.Unirse(inv.SalaId, NombreLocal);
        }
#endif
    }

    private void RechazarInvitacion()
    {
#if !MUS_TINKO_SIN_INTERNET
        SocialMus.Instancia.InvitacionPendiente = null;
#endif
    }

    private void ActualizarAvisoMenu()
    {
#if !MUS_TINKO_SIN_INTERNET
        SocialMus s = SocialMus.Instancia;

        if (s.InvitacionPendiente != null)
        {
            avisoMenu.SetActive(true);
            avisoMenu.transform.SetAsLastSibling();
            txtAvisoMenu.text = "<b>" + s.InvitacionPendiente.De + "</b> te invita a su mesa\n<size=80%>" + s.InvitacionPendiente.SalaNombre + "</size>";
            botonAvisoSi.gameObject.SetActive(true);
            botonAvisoNo.gameObject.SetActive(true);
            return;
        }

        if (s.AvisoAmigos.Length > 0)
        {
            avisoMenu.SetActive(true);
            avisoMenu.transform.SetAsLastSibling();
            txtAvisoMenu.text = s.AvisoAmigos;
            botonAvisoSi.gameObject.SetActive(false);
            botonAvisoNo.gameObject.SetActive(false);
            return;
        }
#endif
        avisoMenu.SetActive(false);
    }

    // ------------------------------------------------------------------ INICIO

    private Cara caraInicio;
    private TextMeshProUGUI txtSaludo, txtNivelInicio, txtXpInicio, txtSalasAbiertas, txtReto, txtNombreFalta, txtAmigosConectados, txtInfoAmigosInicio;
    private Image barraXpInicio, barraReto, chipRangoInicio;
    private Button botonReto;
    private FilaAmigo[] filasAmigosInicio;

    private sealed class FilaAmigo
    {
        public GameObject Raiz;
        public Cara Cara;
        public TextMeshProUGUI Nombre, Estado, TxtAccion, TxtAccion2;
        public Button Accion, Accion2;
        public Action AlPulsar, AlPulsar2;
    }

    private GameObject CrearPantallaInicio()
    {
        RectTransform p = Caja("Inicio", contenidoMenu, 0, 0, 1560, 1000);

        caraInicio = Circulo(p, 0, 0, 112);
        txtSaludo = Letra(p, 134, 0, 980, 74, "", TamTitulo, Crema, true, TextAlignmentOptions.MidlineLeft);
        chipRangoInicio = Caja("Rango", p, 134, 78, 150, 42, "placa", Oro).GetComponent<Image>();
        txtNivelInicio = Letra(chipRangoInicio.transform, 0, 0, 150, 42, "", TamTexto, Tinta, false, TextAlignmentOptions.Center, false);
        txtNivelInicio.fontStyle = FontStyles.Bold;
        barraXpInicio = Barra(p, 300, 89, 300, 20);
        txtXpInicio = Letra(p, 616, 80, 500, 38, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.MidlineLeft);

        Letra(p, 0, 132, 400, 60, "Jugar", TamTarjeta, Oro, true);

        naipesInicio.Clear();
        NaipeModo bots = CrearTarjetaModo(p, 0, 196, "Contra bots", "Practica sin esperar a nadie. Los bots han aprendido con millones de partidas.",
            "dorado", "JUGAR YA", () =>
            {
                GuardarNombre(campoNombreUI.text);
                PedirModoManas(false);
                conexion?.CrearPartida();
            }, out _, voltear: true);
        botonPrincipalInicio = bots.Boton;
        CrearTarjetaModo(p, 565, 196, "Salas por Internet", "Entra en una mesa abierta o crea la tuya. Mínimo 2 personas; el resto, bots.",
            "rojo", "VER SALAS", () => IrA(PantallaMenu.Salas), out txtSalasAbiertas);
        // "Misma WiFi" fuera del menu por ahora: se juega por salas de Internet (la pantalla sigue en el codigo).
        // Con Mus con Mañas desactivado quedan dos tarjetas abajo, del mismo ancho que las de arriba.
        float anchoAbajo = mañasActivadas ? 360 : 545;
        CrearTarjetaModo(p, 0, 466, "Con amigos", "Invita a tus amigos a tu mesa o únete a la suya.",
            "morado", "AMIGOS", () => IrA(PantallaMenu.Amigos), out _, anchoAbajo);
        // Modo aparte: mus con mejoras que se eligen en cada reparto (Docs/ModoManas.md).
        if (mañasActivadas)
            CrearTarjetaModo(p, 375, 466, "Mus con Mañas", "En cada reparto eliges una maña que cambia las reglas.",
                "verde", "PROBAR", () =>
                {
                    GuardarNombre(campoNombreUI.text);
                    PedirModoManas(true);
                    conexion?.CrearPartida();
                }, out _, 360, true);
        CrearTarjetaModo(p, mañasActivadas ? 750 : 565, 466, "Tutorial", "Partida guiada: mirar, las señas y los botones.",
            "azul", "APRENDER", EmpezarTutorial, out _, anchoAbajo);

        RectTransform reto = Caja("Reto", p, 0, 736, 1110, 112, "panel_pergamino");
        Letra(reto, 28, 14, 760, 40, "Reto de la semana: gana " + PerfilMus.RetoVictorias + " partidas", TamTexto, Tinta, false, TextAlignmentOptions.MidlineLeft, false)
            .fontStyle = FontStyles.Bold;
        barraReto = Barra(reto, 28, 64, 700, 22, "barra_ellos");
        txtReto = Letra(reto, 744, 52, 340, 44, "", TamTexto, Tinta, false, TextAlignmentOptions.MidlineRight, false);
        botonReto = BotonEn(reto, 864, 20, 220, 72, "verde", "RECLAMAR", () =>
        {
            if (PerfilMus.ReclamarReto())
            {
                MostrarAvisoMonedas("¡Reto cumplido! +" + PerfilMus.PremioReto + " monedas");
                ParticulasUIMus.Confeti(reto);
                ParticulasUIMus.Chispas((RectTransform)botonReto.transform);
                CobrarConMonedas((RectTransform)botonReto.transform, PerfilMus.PremioReto);
            }
        });

        txtNombreFalta = Letra(p, 0, 870, 1110, 44, "<color=" + PaletaMus.HexOro + ">Ponte un nombre en tu PERFIL para que te reconozcan.</color>", TamTexto, Crema);
        // Credito obligatorio de la baraja (CC BY-SA 3.0): ver Assets/Resources/Baraja/LICENCIA_BARAJA.txt
        Letra(p, 0, 946, 1560, 34, "Cartas basadas en la baraja libre de Basquetteur y Germarquezm (Wikimedia Commons), CC BY-SA 3.0",
            EscalaLetraMus.Legal, CremaApagada, false, TextAlignmentOptions.MidlineLeft);

        RectTransform col = Caja("Amigos", p, 1130, 132, 430, 716, "panel_madera_oscura");
        Letra(col, 26, 18, 380, 54, "Amigos", TamTarjeta, Oro, true);
        txtAmigosConectados = Letra(col, 200, 28, 206, 40, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.MidlineRight);
        filasAmigosInicio = new FilaAmigo[5];

        for (int i = 0; i < filasAmigosInicio.Length; i++)
            filasAmigosInicio[i] = CrearFilaAmigo(col, 22, 86 + i * 104, 386, 66, 120);

        txtInfoAmigosInicio = Letra(col, 26, 100, 380, 400, "", TamTexto, CremaApagada, false, TextAlignmentOptions.Top);
        estadoAmigosInicio = EstadoListaMus.Crear(txtInfoAmigosInicio, IconoMus.Vasos, SpriteReversoEquipado());
        BotonEn(col, 26, 716 - 92, 378, 70, "gris", "VER TODOS", () => IrA(PantallaMenu.Amigos));
        return p.gameObject;
    }

    // ------------------------------------------------------------------ naipes de modo (Docs/ESTILO_UI.md, apartado 7)
    //  - Al entrar en Inicio por primera vez en la sesión se reparten desde un mazo, de uno en uno.
    //  - Al pulsar su botón, el naipe se endereza, sube un poco y su sombra se aleja, como al cogerlo de la mesa.
    //  - Los que empiezan partida (JUGAR YA, PROBAR) se voltean antes de pasar a la mesa.
    //  - Si nadie toca nada en 4 s, el botón dorado late para indicar por dónde empezar.

    private sealed class NaipeModo
    {
        public RectTransform Raiz, Papel, Sombra;
        public GameObject Dorso;
        public Button Boton;
        public Vector2 Sitio;
        public float BocaAbajoHasta;   // tras voltearse, cuándo vuelve a enseñar la cara
        public float Giro;
    }

    private EstadoListaMus estadoAmigosInicio, estadoSalas, estadoAmigos, estadoClasif;

    private readonly List<NaipeModo> naipesInicio = new();
    private static bool naipesRepartidosEnSesion;
    private Button botonPrincipalInicio;
    private float ultimoToqueInicio, siguienteLatidoInicio;

    private static readonly Vector2 SombraReposo = new(8f, -10f), SombraCogido = new(16f, -24f);
    private const float SegundosParaGuiar = 4f;

    private NaipeModo CrearTarjetaModo(Transform padre, float x, float y, string titulo, string texto, string color, string boton, UnityAction accion,
        out TextMeshProUGUI extra, float ancho = 545, bool voltear = false)
    {
        const float alto = 250f;
        NaipeModo n = new();

        // Soporte sin imagen, con el pivote en el centro para girar y voltear sobre sí mismo.
        n.Raiz = Caja("Modo_" + titulo, padre, x, y, ancho, alto);
        n.Raiz.pivot = new Vector2(0.5f, 0.5f);
        n.Sitio = n.Raiz.anchoredPosition = new Vector2(x + ancho * 0.5f, -(y + alto * 0.5f));
        // Cada modo es un naipe de papel, un poco girado, como una mano de cartas.
        n.Giro = ancho > 600f ? -0.6f : (x < 100f ? -1.2f : 1.2f) * (y < 300f ? 1f : -1f);
        n.Raiz.localRotation = Quaternion.Euler(0f, 0f, n.Giro);

        n.Sombra = Caja("Sombra", n.Raiz, SombraReposo.x, -SombraReposo.y, ancho, alto, "panel_pergamino", new Color(0f, 0f, 0f, 0.3f));
        n.Papel = Caja("Papel", n.Raiz, 0, 0, ancho, alto, "panel_pergamino");
        n.Papel.pivot = new Vector2(0.5f, 0.5f);
        n.Papel.anchoredPosition = new Vector2(ancho * 0.5f, -alto * 0.5f);
        RectTransform c = n.Papel;

        Color tintaSuave = PaletaMus.TintaSuave;
        Letra(c, 28, 20, ancho - 100, 60, titulo, TamTarjeta, Tinta, true, TextAlignmentOptions.TopLeft, false);
        Letra(c, 28, 80, ancho - 56, 72, texto, TamTexto, tintaSuave, false, TextAlignmentOptions.TopLeft, false);
        UnityAction pulsar = voltear ? () => VoltearNaipe(n, accion) : accion;
        n.Boton = BotonEn(c, 28, 158, 290, 70, color, boton, pulsar);
        extra = Letra(c, 330, 168, 190, 50, "", TamDetalle, Tinta, false, TextAlignmentOptions.MidlineLeft, false);

        // Esquina del naipe: la pinta del palo que va con su botón (oros, copas, espadas o bastos).
        Image pinta = Imagen("Pinta", c, "circulo", 34, PaletaMus.PintaDeBoton(color));
        Rect(pinta.gameObject, c, new Vector2(1f, 1f), new Vector2(-24, -24), new Vector2(34, 34));

        AlTocarMus toque = n.Boton.gameObject.AddComponent<AlTocarMus>();
        toque.AlBajar = () => CogerNaipe(n, true);
        toque.AlSoltar = () => CogerNaipe(n, false);

        if (voltear)
            n.Dorso = CrearDorso(n.Raiz, ancho, alto);

        naipesInicio.Add(n);
        return n;
    }

    // Campo con un dato que no vale: se menea, se le marca el borde en rojo un momento, suena sordo,
    // vibra como error y dice por qué (Docs/ESTILO_UI.md, apartado 7). Se queda listo para corregir.
    private void MarcarCampoError(TMP_InputField campo, string porQue)
    {
        AnimUIMus.Sacudir((RectTransform)campo.transform);
        SonidosUIMus.Tocar(SonidosUIMus.Sonido.Sordo);
        VibracionMus.Aviso(VibracionMus.TipoAviso.Error);
        MostrarAvisoMonedas(porQue);

        Outline borde = campo.TryGetComponent(out Outline hay) ? hay : campo.gameObject.AddComponent<Outline>();
        borde.effectDistance = new Vector2(4f, -4f);
        borde.useGraphicAlpha = true;
        StartCoroutine(ApagarBorde(borde));
        campo.ActivateInputField();
    }

    private System.Collections.IEnumerator ApagarBorde(Outline borde)
    {
        Color rojo = PaletaMus.RojoOscuro;
        borde.effectColor = rojo;
        borde.enabled = true;
        yield return new WaitForSecondsRealtime(1.2f);

        for (float t = 0f; t < 0.4f && borde != null; t += Time.unscaledDeltaTime)
        {
            borde.effectColor = new Color(rojo.r, rojo.g, rojo.b, 1f - t / 0.4f);
            yield return null;
        }

        if (borde != null)
            borde.enabled = false;
    }

    private Sprite SpriteReversoEquipado() => SpriteReverso(Mathf.Max(0, Array.IndexOf(TaquillaMus.Reversos, TaquillaMus.RutaReverso)));

    // La otra cara del naipe: madera con el reverso de baraja que lleva equipado el jugador.
    private GameObject CrearDorso(RectTransform raiz, float ancho, float alto)
    {
        RectTransform dorso = Caja("Dorso", raiz, 0, 0, ancho, alto, "panel_madera");
        Sprite s = SpriteReversoEquipado();

        if (s != null)
        {
            Image img = Caja("Reverso", dorso, ancho * 0.5f - 80f, 24f, 160f, alto - 48f).gameObject.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        dorso.gameObject.SetActive(false);
        return dorso.gameObject;
    }

    private static void CogerNaipe(NaipeModo n, bool cogido)
    {
        AnimUIMus.Girar(n.Papel, cogido ? -n.Giro : 0f);   // el soporte va girado: así el papel queda recto
        AnimUIMus.Escalar(n.Papel, cogido ? 1.03f : 1f);
        AnimUIMus.Desplazar(n.Sombra, cogido ? SombraCogido : SombraReposo, AnimUIMus.Toque);

        if (cogido)
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta);
    }

    private void VoltearNaipe(NaipeModo n, UnityAction accion)
    {
        SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta, 0.9f);
        n.BocaAbajoHasta = Time.unscaledTime + 2f;
        AnimUIMus.Voltear(n.Raiz, () => n.Dorso.SetActive(true), alAcabar: () => accion());
    }

    // Cada fotograma con el menú a la vista.
    private void ActualizarNaipesInicio()
    {
        float ahora = Time.unscaledTime;

        // Al volver al menú, los naipes que se voltearon para empezar partida vuelven a estar boca arriba.
        foreach (NaipeModo n in naipesInicio)
            if (n.Dorso != null && n.Dorso.activeSelf && ahora > n.BocaAbajoHasta)
                n.Dorso.SetActive(false);

        if (pantallaMenu != PantallaMenu.Inicio)
        {
            ultimoToqueInicio = ahora;
            return;
        }

        if (!naipesRepartidosEnSesion)
        {
            naipesRepartidosEnSesion = true;
            ultimoToqueInicio = ahora;
            StartCoroutine(RepartirNaipes());
        }

        bool toca = (UnityEngine.InputSystem.Pointer.current?.press.isPressed ?? false)
            || (UnityEngine.InputSystem.Keyboard.current?.anyKey.isPressed ?? false);

        if (toca)
            ultimoToqueInicio = ahora;

        if (botonPrincipalInicio != null && ahora - ultimoToqueInicio > SegundosParaGuiar && ahora >= siguienteLatidoInicio)
        {
            siguienteLatidoInicio = ahora + 3f;
            AnimUIMus.Latido((RectTransform)botonPrincipalInicio.transform);
        }
    }

    // Salen de un mazo bajo la pantalla, girados, y caen en su sitio de uno en uno (0,04 s entre naipes).
    private System.Collections.IEnumerator RepartirNaipes()
    {
        Vector2 mazo = new(555f, -1250f);

        foreach (NaipeModo n in naipesInicio)
        {
            CanvasGroup g = n.Raiz.TryGetComponent(out CanvasGroup hay) ? hay : n.Raiz.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            n.Raiz.anchoredPosition = mazo;
            n.Raiz.localRotation = Quaternion.Euler(0f, 0f, n.Giro - 18f);
        }

        for (int i = 0; i < naipesInicio.Count; i++)
        {
            NaipeModo n = naipesInicio[i];
            AnimUIMus.Fundir(n.Raiz, 1f, 0.12f, 0f);
            AnimUIMus.Desplazar(n.Raiz, n.Sitio, 0.28f);
            AnimUIMus.Girar(n.Raiz, n.Giro, 0.28f);
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta, 1f + i * 0.04f);
            yield return new WaitForSecondsRealtime(0.04f);
        }
    }

    private FilaAmigo CrearFilaAmigo(Transform padre, float x, float y, float ancho, float tamCara, float anchoBoton)
    {
        FilaAmigo f = new();
        RectTransform raiz = Caja("Fila", padre, x, y, ancho, tamCara + 20);
        f.Raiz = raiz.gameObject;
        f.Cara = Circulo(raiz, 0, 0, tamCara);
        float xt = tamCara + 14;
        float ancho1 = ancho - xt - anchoBoton - 10;
        f.Nombre = Letra(raiz, xt, 0, ancho1, tamCara * 0.52f, "", TamTexto, Crema, false, TextAlignmentOptions.MidlineLeft);
        f.Nombre.fontStyle = FontStyles.Bold;
        f.Nombre.enableWordWrapping = false;
        f.Estado = Letra(raiz, xt, tamCara * 0.52f, ancho1, tamCara * 0.48f, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.MidlineLeft);
        f.Estado.enableWordWrapping = false;
        f.Accion = BotonEn(raiz, ancho - anchoBoton, (tamCara - 54) * 0.5f, anchoBoton, 54, "verde", "", () => f.AlPulsar?.Invoke());
        f.TxtAccion = f.Accion.GetComponentInChildren<TextMeshProUGUI>();
        return f;
    }

    private void PintarCara(Cara c, string nombre, bool apagada)
    {
        Color col = ColorDeNombre(nombre);
        c.Fondo.color = apagada ? new Color(0.5f, 0.45f, 0.38f) : col;
        c.Letra.text = Inicial(nombre);
    }

    private void ActualizarInicio()
    {
        string nombre = string.IsNullOrWhiteSpace(NombreLocal) ? "jugador" : NombreLocal;
        txtSaludo.text = "¡Kaixo, " + nombre + "!";
        caraInicio.Fondo.color = TaquillaMus.ColorRopaMio;
        caraInicio.Letra.text = Inicial(nombre);
        PerfilMus.Rango rango = PerfilMus.RangoActual;
        txtNivelInicio.text = rango.Nombre.ToUpperInvariant();
        chipRangoInicio.color = rango.Color;
        Llenar(barraXpInicio, PerfilMus.ProgresoRango);
        txtXpInicio.text = PerfilMus.TextoRango;
        txtNombreFalta.gameObject.SetActive(string.IsNullOrWhiteSpace(NombreLocal));

        int ganadas = PerfilMus.GanadasSemana;
        Llenar(barraReto, (float)ganadas / PerfilMus.RetoVictorias);
        bool reclamable = PerfilMus.RetoCumplido && !PerfilMus.RetoReclamado;
        botonReto.gameObject.SetActive(reclamable);
        txtReto.gameObject.SetActive(!reclamable);
        txtReto.text = PerfilMus.RetoReclamado ? "¡Conseguido!" : Mathf.Min(ganadas, PerfilMus.RetoVictorias) + " / " + PerfilMus.RetoVictorias +
                                                                  "  ·  premio " + PerfilMus.PremioReto;

#if !MUS_TINKO_SIN_INTERNET
        SalaInternetMus sala = SalaInternet();
        int abiertas = sala != null ? sala.Salas.Count : 0;
        txtSalasAbiertas.text = sala == null || sala.Busquedas == 0 ? "" : abiertas == 1 ? "1 sala abierta" : abiertas + " salas abiertas";

        // De paso, la lista de salas se refresca de vez en cuando para el contador.
        if (sala != null && !sala.Buscando && !sala.Ocupado && Time.unscaledTime >= siguienteBusquedaSalas)
        {
            siguienteBusquedaSalas = Time.unscaledTime + 15f;
            sala.BuscarSalas();
        }

        PintarListaAmigos(filasAmigosInicio, estadoAmigosInicio, "Aún no tienes amigos.\n<size=85%>Añádelos en AMIGOS con su código.</size>");
        int conectados = 0;
        foreach (SocialMus.Amigo a in SocialMus.Instancia.Amigos) if (a.Conectado) conectados++;
        txtAmigosConectados.text = SocialMus.Instancia.AmigosListos ? conectados + " conectados" : "";
#else
        txtSalasAbiertas.text = "";
        foreach (FilaAmigo f in filasAmigosInicio) f.Raiz.SetActive(false);
        estadoAmigosInicio.Poner(EstadoLista.Vacio, "Amigos no disponible en esta versión.");
        txtAmigosConectados.text = "";
#endif
    }

#if !MUS_TINKO_SIN_INTERNET
    // Rellena filas de amigos (Inicio: solo conectados primero; Amigos: todos).
    private void PintarListaAmigos(FilaAmigo[] filas, EstadoListaMus info, string fraseVacia)
    {
        SocialMus s = SocialMus.Instancia;
        List<SocialMus.Amigo> lista = s.Amigos;
        int n = s.AmigosListos ? Mathf.Min(filas.Length, lista.Count) : 0;

        for (int i = 0; i < filas.Length; i++)
        {
            FilaAmigo f = filas[i];
            f.Raiz.SetActive(i < n);

            if (i >= n)
                continue;

            SocialMus.Amigo a = lista[i];
            PintarCara(f.Cara, a.Nombre, !a.Conectado);
            f.Nombre.text = a.Nombre;
            f.Estado.text = s.TextoEstado(a);
            ConfigurarAccionAmigo(f, a);
        }

        if (!s.AmigosListos && string.IsNullOrEmpty(s.ErrorAmigos))
            info.Poner(EstadoLista.Cargando, "Cargando amigos...");
        else if (!s.AmigosListos)
            info.Poner(EstadoLista.Error, "<size=85%>" + s.ErrorAmigos + "</size>");
        else if (lista.Count == 0)
            info.Poner(EstadoLista.Vacio, fraseVacia);
        else
            info.Poner(EstadoLista.Nada, "");
    }

    private void ConfigurarAccionAmigo(FilaAmigo f, SocialMus.Amigo a)
    {
        SalaInternetMus sala = SalaInternet();

        if (a.PuedeUnirse)
        {
            MostrarAccion(f.Accion, f.TxtAccion, "verde", "UNIRSE");
            f.AlPulsar = () =>
            {
                GuardarNombre(campoNombreUI.text);
                sala?.Unirse(a.Actividad.SalaId, NombreLocal);
            };
        }
        else if (a.Conectado)
        {
            MostrarAccion(f.Accion, f.TxtAccion, "morado", "INVITAR");
            f.AlPulsar = () =>
            {
                // Desde el menu: se crea una sala con codigo y se le invita en cuanto exista.
                GuardarNombre(campoNombreUI.text);
                SocialMus.Instancia.InvitarCuandoHayaSala(a.Id);
                sala?.CrearSala(NombreLocal, new SalaInternetMus.Opciones { Privada = true, Apuesta = 0, Tantos = 40, Segundos = 25f });
            };
        }
        else
        {
            f.Accion.gameObject.SetActive(false);
            f.AlPulsar = null;
        }
    }
#endif

    private void MostrarAccion(Button b, TextMeshProUGUI t, string color, string texto)
    {
        b.gameObject.SetActive(true);
        Image img = b.GetComponent<Image>();
        img.sprite = SpriteUI("boton_" + color, 22);
        b.spriteState = new SpriteState { pressedSprite = SpriteUI("boton_" + color + "_pulsado", 22) };
        AjustarTextoBoton(b, color);
        t.text = texto;
    }

    // ------------------------------------------------------------------ SALAS

    private TextMeshProUGUI txtInfoSalasMenu, txtMasSalas, txtActualizarSalasMenu;
    private Button botonActualizarSalasMenu, botonCrearSalaMenu;
    private Button[] chipsFiltroSalas, chipsTipoSala, chipsEntradaSala, chipsTantosSala, chipsTiempoSala;
    private int filtroSalas, tipoSala, entradaSala, tantosSala = 1, tiempoSala = 1;
    private TMP_InputField campoNombreSala, campoCodigoSala;
    private TarjetaSala[] tarjetasSalas;
    private float siguienteBusquedaSalas;

    private static readonly int[] EntradasSala = { 0, 50, 200, 1000 };
    private static readonly int[] TantosSala = { 30, 40 };
    private static readonly float[] TiemposSala = { 15f, 25f, 40f };

    private sealed class TarjetaSala
    {
        public GameObject Raiz;
        public TextMeshProUGUI Nombre, Info, TxtBoton;
        public Image[] Sillas;
        public GameObject Amigo;
        public Button Boton;
        public string Id;
    }

    private GameObject CrearPantallaSalas()
    {
        RectTransform p = Caja("Salas", contenidoMenu, 0, 0, 1560, 1000);
        Letra(p, 0, 0, 700, 74, "Salas por Internet", TamTitulo, Oro, true);
        botonActualizarSalasMenu = BotonEn(p, 860, 8, 250, 62, "gris", "ACTUALIZAR", () => siguienteBusquedaSalas = 0f);
        txtActualizarSalasMenu = botonActualizarSalasMenu.GetComponentInChildren<TextMeshProUGUI>();
        chipsFiltroSalas = Chips(p, 0, 88, 200, 56, 14, new[] { "TODAS", "SIN APUESTA", "DE AMIGOS" }, i => { filtroSalas = i; siguienteRefrescoMenu = 0f; });

        tarjetasSalas = new TarjetaSala[6];

        for (int i = 0; i < tarjetasSalas.Length; i++)
            tarjetasSalas[i] = CrearTarjetaSala(p, (i % 3) * 377, 162 + (i / 3) * 322);

        txtInfoSalasMenu = Letra(p, 0, 200, 1110, 300, "", TamTexto, Crema, false, TextAlignmentOptions.Top);
        estadoSalas = EstadoListaMus.Crear(txtInfoSalasMenu, IconoMus.Puerta, SpriteReversoEquipado());
        txtMasSalas = Letra(p, 0, 812, 1110, 40, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.Center);

        // Crear sala
        RectTransform f = Caja("CrearSala", p, 1130, 0, 430, 740, "panel_pergamino");
        Letra(f, 28, 18, 374, 58, "Crear sala", TamTarjeta, Tinta, true, TextAlignmentOptions.TopLeft, false);
        Letra(f, 28, 84, 374, 30, "Nombre", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false).fontStyle = FontStyles.Bold;
        campoNombreSala = Campo(f, new Vector2(0, -116), new Vector2(374, 64), "Mesa de...", "");
        Letra(f, 28, 192, 374, 30, "Quién puede entrar", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false).fontStyle = FontStyles.Bold;
        chipsTipoSala = Chips(f, 28, 224, 182, 54, 10, new[] { "PÚBLICA", "CON CÓDIGO" }, i => { tipoSala = i; siguienteRefrescoMenu = 0f; });
        Letra(f, 28, 292, 374, 30, "Entrada (monedas)", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false).fontStyle = FontStyles.Bold;
        chipsEntradaSala = Chips(f, 28, 324, 86, 54, 10, new[] { "0", "50", "200", "1000" }, i => { entradaSala = i; siguienteRefrescoMenu = 0f; });
        Letra(f, 28, 392, 374, 30, "Partida a", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false).fontStyle = FontStyles.Bold;
        chipsTantosSala = Chips(f, 28, 424, 182, 54, 10, new[] { "30 TANTOS", "40 TANTOS" }, i => { tantosSala = i; siguienteRefrescoMenu = 0f; });
        Letra(f, 28, 492, 374, 30, "Tiempo por turno", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false).fontStyle = FontStyles.Bold;
        chipsTiempoSala = Chips(f, 28, 524, 118, 54, 10, new[] { "15 S", "25 S", "40 S" }, i => { tiempoSala = i; siguienteRefrescoMenu = 0f; });
        Letra(f, 28, 590, 374, 50, "Mínimo 2 personas para empezar. Las sillas libres las ocupan bots.", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false);
        botonCrearSalaMenu = BotonEn(f, 28, 650, 374, 70, "verde", "CREAR SALA", CrearSalaDesdeMenu);

        // Entrar con codigo
        RectTransform c = Caja("Código", p, 1130, 756, 430, 244, "panel_madera");
        Letra(c, 28, 16, 374, 50, "¿Tienes un código?", TamTarjeta, Crema, true);
        campoCodigoSala = Campo(c, new Vector2(0, -76), new Vector2(374, 64), "Código de la sala", "");
        BotonEn(c, 28, 158, 374, 64, "azul", "ENTRAR CON CÓDIGO", () =>
        {
            if (string.IsNullOrWhiteSpace(campoCodigoSala.text))
            {
                MarcarCampoError(campoCodigoSala, "Escribe el código de la sala.");
                return;
            }

            GuardarNombre(campoNombreUI.text);
#if !MUS_TINKO_SIN_INTERNET
            SalaInternet()?.UnirseConCodigo(campoCodigoSala.text, NombreLocal);
#endif
        });

        return p.gameObject;
    }

    private TarjetaSala CrearTarjetaSala(Transform padre, float x, float y)
    {
        TarjetaSala t = new();
        RectTransform c = Caja("Sala", padre, x, y, 357, 302, "panel_madera");
        t.Raiz = c.gameObject;
        t.Nombre = Letra(c, 20, 14, 317, 50, "", TamTarjeta, Crema, true);
        t.Nombre.enableAutoSizing = true;
        t.Nombre.fontSizeMin = 20;
        t.Nombre.fontSizeMax = TamTarjeta;
        t.Nombre.enableWordWrapping = false;

        // Mini mesa con las 4 sillas.
        RectTransform mapa = Caja("Mapa", c, 20, 74, 112, 112);
        Imagen("Mesa", mapa, "circulo", 58, new Color(0.6f, 0.38f, 0.21f)).rectTransform.anchoredPosition = Vector2.zero;
        t.Sillas = new Image[4];
        Vector2[] sitios = { new(0, -38), new(38, 0), new(0, 38), new(-38, 0) };

        for (int i = 0; i < 4; i++)
        {
            t.Sillas[i] = Imagen("Silla", mapa, "circulo", 32, Color.white);
            t.Sillas[i].rectTransform.anchoredPosition = sitios[i];
        }

        foreach (Transform hijo in mapa)
            ((RectTransform)hijo).anchorMin = ((RectTransform)hijo).anchorMax = new Vector2(0.5f, 0.5f);

        t.Info = Letra(c, 146, 78, 196, 110, "", TamTexto, CremaApagada);
        RectTransform amigo = Caja("Amigo", c, 236, 196, 102, 34, "placa", new Color(0.5f, 0.3f, 0.78f));
        Letra(amigo, 0, 0, 102, 34, "AMIGO", TamDetalle, Color.white, false, TextAlignmentOptions.Center, false).fontStyle = FontStyles.Bold;
        t.Amigo = amigo.gameObject;
        t.Boton = BotonEn(c, 20, 214, 317, 70, "verde", "ENTRAR", () =>
        {
            GuardarNombre(campoNombreUI.text);
#if !MUS_TINKO_SIN_INTERNET
            SalaInternet()?.Unirse(t.Id, NombreLocal);
#endif
        }, 28);
        t.TxtBoton = t.Boton.GetComponentInChildren<TextMeshProUGUI>();
        // La etiqueta AMIGO va encima del boton.
        amigo.SetAsLastSibling();
        amigo.anchoredPosition = new Vector2(236, -40);
        return t;
    }

    private void CrearSalaDesdeMenu()
    {
        GuardarNombre(campoNombreUI.text);
#if !MUS_TINKO_SIN_INTERNET
        SalaInternet()?.CrearSala(NombreLocal, new SalaInternetMus.Opciones
        {
            Nombre = campoNombreSala.text,
            Privada = tipoSala == 1,
            Apuesta = EntradasSala[entradaSala],
            Tantos = TantosSala[tantosSala],
            Segundos = TiemposSala[tiempoSala]
        });
#endif
    }

    private void ActualizarSalasMenu()
    {
        PintarChips(chipsFiltroSalas, filtroSalas);
        PintarChips(chipsTipoSala, tipoSala);
        PintarChips(chipsEntradaSala, entradaSala);
        PintarChips(chipsTantosSala, tantosSala);
        PintarChips(chipsTiempoSala, tiempoSala);

        if (string.IsNullOrEmpty(campoNombreSala.text) && !campoNombreSala.isFocused)
            campoNombreSala.text = "Mesa de " + (string.IsNullOrWhiteSpace(NombreLocal) ? "Mus" : NombreLocal);

#if !MUS_TINKO_SIN_INTERNET
        SalaInternetMus s = SalaInternet();

        if (s == null)
            return;

        bool ocupado = s.Ocupado;
        botonCrearSalaMenu.interactable = !ocupado && !s.EnSala && MonederoMus.PuedePagar(EntradasSala[entradaSala]);
        botonActualizarSalasMenu.interactable = !ocupado && !s.Buscando;
        txtActualizarSalasMenu.text = s.Buscando ? "BUSCANDO..." : "ACTUALIZAR";

        if (!ocupado && !s.EnSala && !s.Buscando && Time.unscaledTime >= siguienteBusquedaSalas)
        {
            siguienteBusquedaSalas = Time.unscaledTime + 6f;
            s.BuscarSalas();
        }

        // Salas de amigos: las que salen en su estado.
        HashSet<string> deAmigos = new();
        foreach (SocialMus.Amigo a in SocialMus.Instancia.Amigos)
            if (a.PuedeUnirse)
                deAmigos.Add(a.Actividad.SalaId);

        List<SalaInternetMus.SalaPublica> lista = new();

        foreach (SalaInternetMus.SalaPublica sala in s.Salas)
        {
            if (filtroSalas == 1 && sala.Apuesta > 0) continue;
            if (filtroSalas == 2 && !deAmigos.Contains(sala.Id)) continue;
            lista.Add(sala);
        }

        int n = ocupado || s.Busquedas == 0 ? 0 : Mathf.Min(tarjetasSalas.Length, lista.Count);
        Color[] colores = ColoresJugadoresMus.Colores;

        for (int i = 0; i < tarjetasSalas.Length; i++)
        {
            TarjetaSala t = tarjetasSalas[i];
            t.Raiz.SetActive(i < n);

            if (i >= n)
                continue;

            SalaInternetMus.SalaPublica sala = lista[i];
            t.Id = sala.Id;
            t.Nombre.text = sala.Nombre;
            t.Info.text = sala.Jugadores + "/" + SalaInternetMus.MaxJugadores + " jugadores\n" +
                          (sala.Apuesta > 0 ? "Entrada " + MonederoMus.Formato(sala.Apuesta) : "Sin apuesta") + "\nA " + sala.Tantos + " tantos";
            t.Amigo.SetActive(deAmigos.Contains(sala.Id));

            for (int k = 0; k < 4; k++)
                t.Sillas[k].color = k < sala.Jugadores ? colores[k % colores.Length] : new Color(1f, 1f, 1f, 0.18f);

            bool puede = MonederoMus.PuedePagar(sala.Apuesta);
            t.Boton.interactable = puede;
            t.TxtBoton.text = puede ? "ENTRAR" : "SIN MONEDAS";
        }

        txtMasSalas.text = lista.Count > tarjetasSalas.Length ? "y " + (lista.Count - tarjetasSalas.Length) + " salas más" : "";

        if (ocupado)
            estadoSalas.Poner(EstadoLista.Cargando, s.Estado);
        else if (n > 0)
            estadoSalas.Poner(EstadoLista.Nada, "");
        else if (!string.IsNullOrEmpty(s.Estado))
            estadoSalas.Poner(EstadoLista.Error, "<color=" + PaletaMus.HexAviso + ">" + s.Estado + "</color>");
        else if (s.Busquedas == 0 || s.Buscando)
            estadoSalas.Poner(EstadoLista.Cargando, "Buscando salas...");
        else if (filtroSalas != 0 && s.Salas.Count > 0)
            estadoSalas.Poner(EstadoLista.Vacio, "Ninguna sala con este filtro.");
        else
            estadoSalas.Poner(EstadoLista.Vacio, "No hay salas abiertas ahora mismo.\n<size=80%>¡Crea la tuya! Saldrá aquí para que entren los demás.</size>");
#else
        foreach (TarjetaSala t in tarjetasSalas) t.Raiz.SetActive(false);
        estadoSalas.Poner(EstadoLista.Vacio, "Las salas por Internet están desactivadas.");
#endif
    }

    // ------------------------------------------------------------------ PERFIL

    private Cara caraPerfil;
    private TextMeshProUGUI txtNombrePerfil, txtCodigoPerfil, txtTituloPerfil, txtNivelPerfil, txtXpPerfil, txtParejaPerfil, txtCopasRangos, txtSinPartidas;
    private Image barraXpPerfil;
    private TextMeshProUGUI txtBotonNombre;
    private TextMeshProUGUI[] valoresStats, textosStats;
    private (Image Medalla, Image Fondo, TextMeshProUGUI Nombre, TextMeshProUGUI Detalle)[] filasRangos;
    private (GameObject Raiz, Image Chip, TextMeshProUGUI Resultado, TextMeshProUGUI Con, TextMeshProUGUI Contra, TextMeshProUGUI Marcador, TextMeshProUGUI Cuando)[] filasPartidas;
    private int versionPerfilPintada = -1;
    private TextMeshProUGUI txtSocioPerfil;
    private Sello selloPerfil;
    private int versionPerfil;

    // Sello de goma con el rango: dos aros y el nombre, un poco torcido y con la tinta algo transparente.
    private sealed class Sello
    {
        public RectTransform Raiz;
        public Image Aro, AroFino;
        public TextMeshProUGUI Arriba, Nombre;
    }

    private Sello CrearSello(Transform padre, float x, float y, float tam)
    {
        Sello s = new() { Raiz = Caja("Sello", padre, x, y, tam, tam) };
        s.Raiz.pivot = new Vector2(0.5f, 0.5f);
        s.Raiz.anchoredPosition = new Vector2(x + tam * 0.5f, -(y + tam * 0.5f));
        s.Raiz.localRotation = Quaternion.Euler(0f, 0f, -14f);
        s.Aro = Imagen("Aro", s.Raiz, "anillo", tam, Color.white);
        s.AroFino = Imagen("AroFino", s.Raiz, "anillo", tam * 0.8f, Color.white);
        s.Arriba = Letra(s.Raiz, 0, tam * 0.26f, tam, tam * 0.18f, "RANGO", TamDetalle, Color.white, false, TextAlignmentOptions.Center, false);
        s.Nombre = Letra(s.Raiz, tam * 0.14f, tam * 0.42f, tam * 0.72f, tam * 0.3f, "", TamTexto, Color.white, true, TextAlignmentOptions.Center, false);
        s.Nombre.enableAutoSizing = true;
        s.Nombre.fontSizeMin = TamDetalle;
        s.Nombre.fontSizeMax = TamTexto;
        s.Nombre.enableWordWrapping = false;
        return s;
    }

    private static void PintarSello(Sello s, PerfilMus.Rango rango)
    {
        // Tinta del color del rango, oscurecida para que se lea sobre el pergamino.
        Color c = Color.Lerp(rango.Color, PaletaMus.Tinta, 0.3f);
        c.a = 0.88f;
        s.Aro.color = s.AroFino.color = s.Arriba.color = s.Nombre.color = c;
        s.Nombre.text = rango.Nombre.ToUpperInvariant();
    }

    private GameObject CrearPantallaPerfil()
    {
        PerfilMus.Cambio += () => versionPerfil++;
        RectTransform p = Caja("Perfil", contenidoMenu, 0, 0, 1560, 1000);

        // Carné de socio de la peña: pergamino con cabecera de madera, foto enmarcada y el rango como un sello de tinta.
        Color tintaSuave = PaletaMus.TintaSuave;
        RectTransform card = Caja("Carne", p, 0, 0, 430, 1000, "panel_pergamino");
        RectTransform cabecera = Caja("Cabecera", card, 16, 16, 398, 80, "panel_madera_oscura");
        Letra(cabecera, 0, 6, 398, 38, "Peña Mus TINKO", TamBoton, Oro, true, TextAlignmentOptions.Center);
        txtSocioPerfil = Letra(cabecera, 0, 42, 398, 32, "CARNÉ DE SOCIO", TamDetalle, CremaApagada, false, TextAlignmentOptions.Center);

        Caja("Marco", card, 113, 112, 204, 204, "panel_madera_oscura");
        caraPerfil = Circulo(card, 125, 124, 180);
        selloPerfil = CrearSello(card, 262, 192, 140);

        txtNombrePerfil = Letra(card, 20, 324, 390, 62, "", TamTarjeta, Tinta, true, TextAlignmentOptions.Center, false);
        txtNombrePerfil.enableAutoSizing = true;
        txtNombrePerfil.fontSizeMin = 30;
        txtNombrePerfil.fontSizeMax = TamTarjeta;
        txtCodigoPerfil = Letra(card, 20, 386, 390, 34, "", TamDetalle, tintaSuave, false, TextAlignmentOptions.Center, false);
        BotonEn(card, 125, 424, 180, 48, "gris", "COPIAR", () =>
        {
#if !MUS_TINKO_SIN_INTERNET
            if (ServiciosUnityMus.CodigoAmigo.Length > 0)
                GUIUtility.systemCopyBuffer = ServiciosUnityMus.CodigoAmigo;
#endif
        });
        RectTransform chip = Caja("Titulo", card, 55, 484, 320, 44, "placa", Tinta);
        txtTituloPerfil = Letra(chip, 0, 0, 320, 44, "", TamDetalle, Crema, false, TextAlignmentOptions.Center, false);
        txtTituloPerfil.fontStyle = FontStyles.Bold;
        txtNivelPerfil = Letra(card, 28, 536, 200, 36, "", TamBoton, Tinta, true, TextAlignmentOptions.MidlineLeft, false);
        txtNivelPerfil.fontStyle = FontStyles.Bold;
        txtXpPerfil = Letra(card, 200, 536, 202, 36, "", TamDetalle, tintaSuave, false, TextAlignmentOptions.MidlineRight, false);
        barraXpPerfil = Barra(card, 28, 576, 374, 22);
        txtParejaPerfil = Letra(card, 28, 606, 374, 64, "", TamDetalle, tintaSuave, false, TextAlignmentOptions.TopLeft, false);
        BotonEn(card, 28, 674, 374, 64, "morado", "MI PERSONAJE", () => AbrirCreador(false));
        Letra(card, 28, 748, 374, 32, "Tu nombre", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false).fontStyle = FontStyles.Bold;
        campoNombreUI = Campo(card, new Vector2(0, -784), new Vector2(374, 64), "Escribe tu apodo", NombreLocal);
        campoNombreUI.characterLimit = PartidaOnlineMus.LargoMaximoNombre;
        campoNombreUI.GetComponent<Image>().color = new Color(0.9f, 0.84f, 0.72f);   // algo más oscuro que el carné, para que se vea el campo
        Button cambiar = BotonEn(card, 28, 864, 374, 64, "verde", "CAMBIAR NOMBRE", () =>
        {
            string antes = NombreLocal;
            int precio = PrecioSiguienteNombre;

            if (!GuardarNombre(campoNombreUI.text, true))
                MarcarCampoError(campoNombreUI, errorNombre.Length > 0 ? errorNombre : "Escribe el nombre nuevo.");
            else if (NombreLocal == antes && PrecioSiguienteNombre == precio)
                MostrarAvisoMonedas("Ese ya es tu nombre.");
            else
                MostrarAvisoMonedas("Nombre guardado: " + NombreLocal + (precio > 0 ? "  (-" + MonederoMus.Formato(precio) + " monedas)" : ""));
        });
        txtBotonNombre = cambiar.GetComponentInChildren<TextMeshProUGUI>(true);

        Letra(p, 450, 0, 310, 74, "Perfil", TamTitulo, Oro, true);

        // Interruptores de chat de voz, música, sonido y vibración: chips junto al título, naranja encendido y gris apagado.
        Button chipVoz = null, chipMusica = null, chipSonido = null, chipVibracion = null;
        chipVoz = BotonEn(p, 776, 9, 184, 56, "gris", "VOZ", () =>
        {
            VozMus.Activo = !VozMus.Activo;
            PintarPestana(chipVoz, VozMus.Activo);
        });
        chipMusica = BotonEn(p, 976, 9, 184, 56, "gris", "MÚSICA", () =>
        {
            MusicaMus.Activo = !MusicaMus.Activo;   // al encenderla vuelve con un fundido, se oye al momento
            PintarPestana(chipMusica, MusicaMus.Activo);
        });
        chipSonido = BotonEn(p, 1176, 9, 184, 56, "gris", "SONIDO", () =>
        {
            SonidosUIMus.Activo = !SonidosUIMus.Activo;
            PintarPestana(chipSonido, SonidosUIMus.Activo);
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Madera);   // al encenderlo, se oye al momento
        });
        chipVibracion = BotonEn(p, 1376, 9, 184, 56, "gris", "VIBRACIÓN", () =>
        {
            VibracionMus.Activo = !VibracionMus.Activo;
            PintarPestana(chipVibracion, VibracionMus.Activo);
            VibracionMus.Impacto(VibracionMus.Fuerza.Media);   // al encenderla, se nota al momento
        });
        PintarPestana(chipVoz, VozMus.Activo);
        PintarPestana(chipMusica, MusicaMus.Activo);
        PintarPestana(chipSonido, SonidosUIMus.Activo);
        PintarPestana(chipVibracion, VibracionMus.Activo);

        valoresStats = new TextMeshProUGUI[6];
        textosStats = new TextMeshProUGUI[6];

        for (int i = 0; i < 6; i++)
        {
            RectTransform t = Caja("Dato", p, 450 + (i % 3) * 375, 84 + (i / 3) * 136, 355, 122, "panel_madera_oscura");
            valoresStats[i] = Letra(t, 22, 10, 311, 62, "", TamTarjeta, Oro, true);
            textosStats[i] = Letra(t, 22, 72, 311, 36, "", TamDetalle, CremaApagada);
        }

        // Los rangos (antes, logros): de Bronce a Diamante, con las copas que pide cada uno.
        RectTransform rangos = Caja("Rangos", p, 450, 362, 650, 638, "panel_madera");
        Letra(rangos, 24, 16, 400, 56, "Rangos", TamTarjeta, Crema, true);
        txtCopasRangos = Letra(rangos, 300, 24, 324, 40, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.MidlineRight);
        int n = PerfilMus.Rangos.Length;
        filasRangos = new (Image, Image, TextMeshProUGUI, TextMeshProUGUI)[n];

        for (int i = 0; i < n; i++)
        {
            // El mas alto arriba, como una escalera.
            int k = n - 1 - i;
            RectTransform t = Caja("Rango", rangos, 24, 84 + i * 106, 602, 96, "placa", Color.white);
            Image fondo = t.GetComponent<Image>();
            Image medalla = Imagen("Medalla", t, "circulo", 70, PerfilMus.Rangos[k].Color);
            Rect(medalla.gameObject, t, new Vector2(0f, 0.5f), new Vector2(54, 0), new Vector2(70, 70));
            Image anillo = Imagen("Anillo", medalla.transform, "anillo", 70, new Color(0.25f, 0.17f, 0.08f));
            anillo.rectTransform.anchorMin = anillo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            TextMeshProUGUI nombre = Letra(t, 108, 0, 260, 96, PerfilMus.Rangos[k].Nombre, TamTarjeta, Tinta, true, TextAlignmentOptions.MidlineLeft, false);
            TextMeshProUGUI detalle = Letra(t, 340, 0, 240, 96, "", TamDetalle, Tinta, false, TextAlignmentOptions.MidlineRight, false);
            filasRangos[k] = (medalla, fondo, nombre, detalle);
        }

        RectTransform ultimas = Caja("Últimas", p, 1120, 362, 440, 638, "panel_madera_oscura");
        Letra(ultimas, 24, 16, 392, 56, "Últimas partidas", TamTarjeta, Crema, true);
        txtSinPartidas = Letra(ultimas, 24, 90, 392, 100, "Aún no has jugado partidas.", TamTexto, CremaApagada, false, TextAlignmentOptions.Top);
        filasPartidas = new (GameObject, Image, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI)[6];

        for (int i = 0; i < filasPartidas.Length; i++)
        {
            RectTransform f = Caja("Partida", ultimas, 20, 80 + i * 92, 400, 84);
            RectTransform chipR = Caja("Resultado", f, 0, 18, 112, 44, "placa", Verde);
            TextMeshProUGUI res = Letra(chipR, 0, 0, 112, 44, "", TamDetalle, Color.white, false, TextAlignmentOptions.Center, false);
            res.fontStyle = FontStyles.Bold;
            res.enableAutoSizing = true;
            res.fontSizeMin = 10;
            res.fontSizeMax = TamDetalle;
            res.lineSpacing = -20;
            TextMeshProUGUI con = Letra(f, 124, 4, 190, 38, "", TamDetalle, Crema, false, TextAlignmentOptions.MidlineLeft);
            con.fontStyle = FontStyles.Bold;
            con.enableWordWrapping = false;
            TextMeshProUGUI contra = Letra(f, 124, 42, 190, 34, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.MidlineLeft);
            contra.enableWordWrapping = false;
            TextMeshProUGUI marcador = Letra(f, 300, 2, 100, 42, "", TamBoton, Crema, true, TextAlignmentOptions.MidlineRight);
            TextMeshProUGUI cuando = Letra(f, 280, 44, 120, 32, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.MidlineRight);
            filasPartidas[i] = (f.gameObject, chipR.GetComponent<Image>(), res, con, contra, marcador, cuando);
        }

        return p.gameObject;
    }

    private void ActualizarPerfil()
    {
        string nombre = string.IsNullOrWhiteSpace(NombreLocal) ? "Sin nombre" : NombreLocal;
        caraPerfil.Fondo.color = TaquillaMus.ColorRopaMio;
        caraPerfil.Letra.text = Inicial(nombre);
        txtNombrePerfil.text = nombre;
        int precioNombre = PrecioSiguienteNombre;
        txtBotonNombre.text = precioNombre == 0 ? "CAMBIAR NOMBRE (GRATIS)" : "CAMBIAR NOMBRE · " + MonederoMus.Formato(precioNombre);
#if !MUS_TINKO_SIN_INTERNET
        string codigo = ServiciosUnityMus.CodigoAmigo;
        txtCodigoPerfil.text = codigo.Length > 0 ? "Código de amigo: <b>" + codigo + "</b>" : "Código de amigo: (conectando...)";
        if (codigo.Length == 0) _ = ServiciosUnityMus.Preparar();
        int almohadilla = codigo.IndexOf('#');
        txtSocioPerfil.text = almohadilla >= 0 ? "CARNÉ DE SOCIO · Nº " + codigo.Substring(almohadilla + 1) : "CARNÉ DE SOCIO";
#else
        txtCodigoPerfil.text = "";
#endif

        if (versionPerfilPintada == versionPerfil)
            return;

        versionPerfilPintada = versionPerfil;
        txtTituloPerfil.text = PerfilMus.Titulo;
        PerfilMus.Rango rango = PerfilMus.RangoActual;
        txtNivelPerfil.text = rango.Nombre;
        PintarSello(selloPerfil, rango);
        txtXpPerfil.text = MonederoMus.Formato(PerfilMus.Copas) + " copas";
        Llenar(barraXpPerfil, PerfilMus.ProgresoRango);
        PerfilMus.Pareja pareja = PerfilMus.ParejaFavorita;
        txtParejaPerfil.text = pareja == null ? "Pareja favorita: aún ninguna" :
            "Pareja favorita: <b>" + pareja.Nombre + "</b> · " + pareja.Partidas + " partidas juntos, " + pareja.Ganadas + " ganadas";

        string[] valores =
        {
            PerfilMus.Partidas.ToString(), PerfilMus.PorcentajeVictorias + " %", PerfilMus.OrdagosGanados.ToString(),
            PerfilMus.MejorRacha.ToString(), PerfilMus.LanceFavorito, MonederoMus.Formato(PerfilMus.MonedasGanadas)
        };
        string[] textos =
        {
            "partidas jugadas", "victorias (" + PerfilMus.Ganadas + ")", "ordagos ganados",
            "mejor racha", "el lance que más ganas", "monedas ganadas"
        };

        for (int i = 0; i < 6; i++)
        {
            valoresStats[i].text = valores[i];
            textosStats[i].text = textos[i];
        }

        int actual = PerfilMus.IndiceRango(PerfilMus.Copas);
        txtCopasRangos.text = PerfilMus.TextoRango.Replace("  ·  ", "\n");

        for (int i = 0; i < filasRangos.Length; i++)
        {
            PerfilMus.Rango rg = PerfilMus.Rangos[i];
            bool conseguido = i <= actual;
            bool esActual = i == actual;
            filasRangos[i].Fondo.color = esActual ? new Color(0.99f, 0.93f, 0.74f) : conseguido ? new Color(0.9f, 0.84f, 0.7f) : new Color(0.42f, 0.32f, 0.24f);
            filasRangos[i].Medalla.color = conseguido ? rg.Color : new Color(rg.Color.r * 0.4f, rg.Color.g * 0.4f, rg.Color.b * 0.4f);
            filasRangos[i].Nombre.color = conseguido ? Tinta : CremaApagada;
            filasRangos[i].Detalle.color = conseguido ? Tinta : CremaApagada;
            filasRangos[i].Detalle.text = (esActual ? "<b>TU RANGO</b>\n" : "") + "desde " + MonederoMus.Formato(rg.Desde) + " copas";
        }

        IReadOnlyList<PerfilMus.PartidaGuardada> ultimas = PerfilMus.Ultimas;
        txtSinPartidas.gameObject.SetActive(ultimas.Count == 0);

        for (int i = 0; i < filasPartidas.Length; i++)
        {
            bool hay = i < ultimas.Count;
            filasPartidas[i].Raiz.SetActive(hay);

            if (!hay)
                continue;

            PerfilMus.PartidaGuardada g = ultimas[i];
            filasPartidas[i].Chip.color = g.Ganada ? Verde : RojoOscuro;
            filasPartidas[i].Resultado.text = (g.Ganada ? "GANADA" : "PERDIDA") +
                (g.CopasCambio != 0 ? "\n<size=85%>" + (g.CopasCambio > 0 ? "+" : "") + g.CopasCambio + " copas</size>" : "");
            filasPartidas[i].Con.text = g.Con;
            filasPartidas[i].Contra.text = g.Contra;
            filasPartidas[i].Marcador.text = g.Ordago ? "Órdago" : g.Nos + "-" + g.Ellos;
            filasPartidas[i].Cuando.text = PerfilMus.Hace(g.Fecha);
        }
    }

    // ------------------------------------------------------------------ AMIGOS

    private bool pestanaSolicitudes;
    private Button botonPestanaAmigosLista, botonPestanaSolicitudes;
    private TextMeshProUGUI txtPestanaAmigosLista, txtPestanaSolicitudes, txtInfoAmigos, txtCodigoAmigoGrande;
    private FilaAmigo[] filasAmigos;
    private TMP_InputField campoCodigoAmigo;
    private (GameObject Raiz, Cara Cara, TextMeshProUGUI Nombre, Button Boton)[] filasRecientes;
    private int versionAmigosPintada = -1;

    private GameObject CrearPantallaAmigos()
    {
        RectTransform p = Caja("Amigos", contenidoMenu, 0, 0, 1560, 1000);
        Letra(p, 0, 0, 400, 74, "Amigos", TamTitulo, Oro, true);
        botonPestanaAmigosLista = BotonEn(p, 330, 8, 300, 62, "gris", "AMIGOS", () => { pestanaSolicitudes = false; versionAmigosPintada = -1; });
        botonPestanaSolicitudes = BotonEn(p, 646, 8, 330, 62, "gris", "SOLICITUDES", () => { pestanaSolicitudes = true; versionAmigosPintada = -1; });
        txtPestanaAmigosLista = botonPestanaAmigosLista.GetComponentInChildren<TextMeshProUGUI>();
        txtPestanaSolicitudes = botonPestanaSolicitudes.GetComponentInChildren<TextMeshProUGUI>();

        RectTransform lista = Caja("Lista", p, 0, 90, 1110, 910, "panel_madera_oscura");
        filasAmigos = new FilaAmigo[8];

        for (int i = 0; i < filasAmigos.Length; i++)
        {
            FilaAmigo f = CrearFilaAmigo(lista, 26, 22 + i * 108, 1058, 78, 170);
            // Segunda accion (rechazar) a la izquierda de la primera.
            f.Accion2 = BotonEn(f.Raiz.transform, 1058 - 170 - 180, 12, 170, 54, "rojo", "RECHAZAR", () => f.AlPulsar2?.Invoke());
            f.TxtAccion2 = f.Accion2.GetComponentInChildren<TextMeshProUGUI>();
            filasAmigos[i] = f;
        }

        txtInfoAmigos = Letra(lista, 40, 40, 1030, 400, "", TamTexto, CremaApagada, false, TextAlignmentOptions.Top);
        estadoAmigos = EstadoListaMus.Crear(txtInfoAmigos, IconoMus.Vasos, SpriteReversoEquipado());

        RectTransform codigo = Caja("TuCodigo", p, 1130, 0, 430, 294, "panel_pergamino");
        Letra(codigo, 28, 18, 374, 50, "Tu código de amigo", TamTarjeta, Tinta, true, TextAlignmentOptions.TopLeft, false);
        txtCodigoAmigoGrande = Letra(codigo, 20, 78, 390, 76, "", TamTarjeta, Tinta, true, TextAlignmentOptions.Center, false);
        txtCodigoAmigoGrande.enableAutoSizing = true;
        txtCodigoAmigoGrande.fontSizeMin = 26;
        txtCodigoAmigoGrande.fontSizeMax = TamTarjeta;
        BotonEn(codigo, 28, 168, 374, 64, "gris", "COPIAR CÓDIGO", () =>
        {
#if !MUS_TINKO_SIN_INTERNET
            if (ServiciosUnityMus.CodigoAmigo.Length > 0)
                GUIUtility.systemCopyBuffer = ServiciosUnityMus.CodigoAmigo;
#endif
        });
        Letra(codigo, 28, 240, 374, 44, "Pásaselo a tus amigos para que te añadan.", TamDetalle, Tinta, false, TextAlignmentOptions.TopLeft, false);

        RectTransform anadir = Caja("Añadir", p, 1130, 312, 430, 300, "panel_madera");
        Letra(anadir, 28, 16, 374, 50, "Añadir amigo", TamTarjeta, Crema, true);
        Letra(anadir, 28, 70, 374, 32, "Su código (Nombre#1234)", TamDetalle, CremaApagada);
        campoCodigoAmigo = Campo(anadir, new Vector2(0, -106), new Vector2(374, 66), "Nombre#1234", "");
        BotonEn(anadir, 28, 196, 374, 66, "verde", "ENVIAR SOLICITUD", () =>
        {
            if (MonederoMus.EsCodigoDesarrollador(campoCodigoAmigo.text))
            {
                campoCodigoAmigo.text = "";
                MostrarAvisoMonedas(MonederoMus.CanjearCodigoDesarrollador()
                    ? "+" + MonederoMus.Formato(MonederoMus.PremioDesarrollador) + " monedas. ¡A disfrutar!"
                    : "Ese código ya lo has usado.");
                return;
            }

            if (!campoCodigoAmigo.text.Contains("#"))
            {
                MarcarCampoError(campoCodigoAmigo, "El código es tipo Nombre#1234, con la almohadilla.");
                return;
            }

#if !MUS_TINKO_SIN_INTERNET
            SocialMus.Instancia.AnadirPorCodigo(campoCodigoAmigo.text);
            campoCodigoAmigo.text = "";
#endif
        });

        RectTransform recientes = Caja("Recientes", p, 1130, 630, 430, 370, "panel_madera_oscura");
        Letra(recientes, 28, 16, 374, 48, "Jugasteis hace poco", TamTarjeta, Crema, true);
        filasRecientes = new (GameObject, Cara, TextMeshProUGUI, Button)[3];

        for (int i = 0; i < filasRecientes.Length; i++)
        {
            int indice = i;
            RectTransform f = Caja("Reciente", recientes, 24, 80 + i * 92, 382, 76);
            Cara cara = Circulo(f, 0, 6, 62);
            TextMeshProUGUI nombre = Letra(f, 76, 6, 170, 62, "", TamTexto, Crema, false, TextAlignmentOptions.MidlineLeft);
            nombre.enableWordWrapping = false;
            Button b = BotonEn(f, 256, 10, 126, 54, "morado", "AÑADIR", () => AnadirReciente(indice));
            filasRecientes[i] = (f.gameObject, cara, nombre, b);
        }

        return p.gameObject;
    }

    private void AnadirReciente(int indice)
    {
#if !MUS_TINKO_SIN_INTERNET
        if (indice < SalaInternetMus.Recientes.Count)
            SocialMus.Instancia.AnadirPorId(SalaInternetMus.Recientes[indice].Id, SalaInternetMus.Recientes[indice].Nombre);
#endif
    }

    private void ActualizarAmigosMenu()
    {
        PintarPestana(botonPestanaAmigosLista, !pestanaSolicitudes);
        PintarPestana(botonPestanaSolicitudes, pestanaSolicitudes);

#if !MUS_TINKO_SIN_INTERNET
        SocialMus s = SocialMus.Instancia;
        txtCodigoAmigoGrande.text = ServiciosUnityMus.CodigoAmigo.Length > 0 ? ServiciosUnityMus.CodigoAmigo : "...";
        txtPestanaAmigosLista.text = "AMIGOS · " + s.Amigos.Count;
        txtPestanaSolicitudes.text = "SOLICITUDES · " + s.Solicitudes.Count;

        for (int i = 0; i < filasRecientes.Length; i++)
        {
            bool hay = i < SalaInternetMus.Recientes.Count;
            filasRecientes[i].Raiz.SetActive(hay);

            if (!hay)
                continue;

            SalaInternetMus.JugadorReciente r = SalaInternetMus.Recientes[i];
            PintarCara(filasRecientes[i].Cara, r.Nombre, false);
            filasRecientes[i].Nombre.text = r.Nombre;
            bool yaAmigo = s.Amigos.Exists(a => a.Id == r.Id) || s.Enviadas.Exists(a => a.Id == r.Id);
            filasRecientes[i].Boton.gameObject.SetActive(!yaAmigo);
        }

        if (!pestanaSolicitudes)
        {
            foreach (FilaAmigo f in filasAmigos)
                f.Accion2.gameObject.SetActive(false);

            PintarListaAmigos(filasAmigos, estadoAmigos,
                "Aún no tienes amigos.\n<size=80%>Pasa tu código o añade el de un amigo a la derecha.</size>");
            return;
        }

        // Solicitudes recibidas (aceptar / rechazar) y enviadas (pendientes).
        List<(SocialMus.Amigo a, bool recibida)> todas = new();
        foreach (SocialMus.Amigo a in s.Solicitudes) todas.Add((a, true));
        foreach (SocialMus.Amigo a in s.Enviadas) todas.Add((a, false));

        for (int i = 0; i < filasAmigos.Length; i++)
        {
            FilaAmigo f = filasAmigos[i];
            bool hay = i < todas.Count;
            f.Raiz.SetActive(hay);

            if (!hay)
                continue;

            SocialMus.Amigo a = todas[i].a;
            bool recibida = todas[i].recibida;
            PintarCara(f.Cara, a.Nombre, false);
            f.Nombre.text = a.Nombre;
            f.Estado.text = recibida ? "Quiere ser tu amigo" : "Solicitud enviada, esperando respuesta";

            if (recibida)
            {
                MostrarAccion(f.Accion, f.TxtAccion, "verde", "ACEPTAR");
                f.AlPulsar = () => s.Aceptar(a);
                f.Accion2.gameObject.SetActive(true);
                f.AlPulsar2 = () => s.Rechazar(a);
            }
            else
            {
                f.Accion.gameObject.SetActive(false);
                f.Accion2.gameObject.SetActive(false);
            }
        }

        if (!s.AmigosListos)
            estadoAmigos.Poner(string.IsNullOrEmpty(s.ErrorAmigos) ? EstadoLista.Cargando : EstadoLista.Error,
                string.IsNullOrEmpty(s.ErrorAmigos) ? "Cargando..." : s.ErrorAmigos);
        else
            estadoAmigos.Poner(todas.Count == 0 ? EstadoLista.Vacio : EstadoLista.Nada, todas.Count == 0 ? "No tienes solicitudes." : "");
#else
        foreach (FilaAmigo f in filasAmigos) f.Raiz.SetActive(false);
        foreach (var r in filasRecientes) r.Raiz.SetActive(false);
        estadoAmigos.Poner(EstadoLista.Vacio, "Amigos no disponible en esta versión.");
#endif
    }

    // ------------------------------------------------------------------ CLASIFICACION

    private int pestanaClasificacion;
    private Button[] chipsClasificacion;
    private TextMeshProUGUI txtInfoClasif, txtMisPuntos, txtReinicio;
    private (GameObject Raiz, Cara Cara, TextMeshProUGUI Nombre, RectTransform Peana, TextMeshProUGUI Puesto, TextMeshProUGUI Puntos)[] podio;
    private (GameObject Raiz, Image Resalte, TextMeshProUGUI Puesto, Cara Cara, TextMeshProUGUI Nombre, TextMeshProUGUI Puntos)[] filasClasif;
    private int versionClasifPintada = -1;
    private static readonly Color[] MedallasPodio = { PaletaMus.Oro, PaletaMus.Plata, PaletaMus.Bronce };
    private string podioAnimado;   // qué clasificación ya ha hecho su entrada (se repite al volver a la pantalla)

    private string TipoClasificacion => pestanaClasificacion == 0 ? "semanal" : pestanaClasificacion == 1 ? "global" : "amigos";

    private GameObject CrearPantallaClasificacion()
    {
        RectTransform p = Caja("Clasificación", contenidoMenu, 0, 0, 1560, 1000);
        Letra(p, 0, 0, 470, 74, "Clasificación", TamTitulo, Oro, true);
        chipsClasificacion = Chips(p, 480, 8, 196, 62, 14, new[] { "ESTA SEMANA", "GLOBAL", "AMIGOS" }, i =>
        {
            pestanaClasificacion = i;
#if !MUS_TINKO_SIN_INTERNET
            SocialMus.Instancia.CargarClasificacion(TipoClasificacion);
#endif
        });

        // Podio: tres escalones de madera (2.º, 1.º, 3.º) con su medalla de oro, plata o bronce;
        // la cara de cada uno lleva un aro del color de su medalla.
        podio = new (GameObject, Cara, TextMeshProUGUI, RectTransform, TextMeshProUGUI, TextMeshProUGUI)[3];
        float[] xs = { 435, 165, 705 };   // 1.º en el centro
        float[] altos = { 200, 152, 120 };

        for (int i = 0; i < 3; i++)
        {
            RectTransform col = Caja("Podio", p, xs[i], 90, 240, 384);
            float tam = i == 0 ? 112 : 88;
            float peanaY = 384 - altos[i];
            float caraY = peanaY - tam - 56;
            Image aro = Caja("Aro", col, (240 - tam) * 0.5f - 6, caraY - 6, tam + 12, tam + 12).gameObject.AddComponent<Image>();
            aro.sprite = SpriteUI("circulo", 0);
            aro.color = MedallasPodio[i];
            aro.raycastTarget = false;
            Cara cara = Circulo(col, (240 - tam) * 0.5f, caraY, tam);
            TextMeshProUGUI nombre = Letra(col, 0, peanaY - 50, 240, 44, "", TamTexto, Crema, false, TextAlignmentOptions.Center);
            nombre.fontStyle = FontStyles.Bold;
            nombre.enableWordWrapping = false;
            nombre.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform peana = Caja("Peana", col, 0, peanaY, 240, altos[i], "panel_madera");
            RectTransform medalla = Caja("Medalla", peana, 90, 12, 60, 60);
            Image disco = medalla.gameObject.AddComponent<Image>();
            disco.sprite = SpriteUI("circulo", 0);
            disco.color = MedallasPodio[i];
            disco.raycastTarget = false;
            TextMeshProUGUI puesto = Letra(medalla, 0, 0, 60, 60, (i + 1).ToString(), TamTarjeta, Tinta, true, TextAlignmentOptions.Center, false);
            TextMeshProUGUI puntos = Letra(peana, 0, 76, 240, 32, "", TamDetalle, CremaApagada, false, TextAlignmentOptions.Center);
            podio[i] = (col.gameObject, cara, nombre, peana, puesto, puntos);
        }

        RectTransform tabla = Caja("Tabla", p, 0, 494, 1110, 506, "panel_madera_oscura");
        filasClasif = new (GameObject, Image, TextMeshProUGUI, Cara, TextMeshProUGUI, TextMeshProUGUI)[7];

        for (int i = 0; i < filasClasif.Length; i++)
        {
            RectTransform f = Caja("Fila", tabla, 16, 14 + i * 68, 1078, 64);
            Image resalte = f.gameObject.AddComponent<Image>();
            resalte.sprite = SpriteUI("placa", 12);
            resalte.type = Image.Type.Sliced;
            resalte.color = new Color(1f, 0.8f, 0.3f, 0.35f);
            resalte.raycastTarget = false;
            TextMeshProUGUI puesto = Letra(f, 12, 4, 96, 56, "", TamTarjeta, Oro, true, TextAlignmentOptions.MidlineLeft);
            Cara cara = Circulo(f, 110, 6, 52);
            TextMeshProUGUI nombre = Letra(f, 176, 4, 640, 56, "", TamTexto, Crema, false, TextAlignmentOptions.MidlineLeft);
            nombre.fontStyle = FontStyles.Bold;
            TextMeshProUGUI puntos = Letra(f, 830, 4, 230, 56, "", TamTarjeta, Crema, true, TextAlignmentOptions.MidlineRight);
            filasClasif[i] = (f.gameObject, resalte, puesto, cara, nombre, puntos);
        }

        txtInfoClasif = Letra(p, 0, 200, 1110, 300, "", TamTexto, CremaApagada, false, TextAlignmentOptions.Top);
        estadoClasif = EstadoListaMus.Crear(txtInfoClasif, IconoMus.Copa, SpriteReversoEquipado());

        RectTransform info = Caja("ComoPuntua", p, 1130, 0, 430, 1000, "panel_pergamino");
        Letra(info, 28, 20, 374, 56, "Cómo se puntúa", TamTarjeta, Tinta, true, TextAlignmentOptions.TopLeft, false);
        Letra(info, 28, 86, 374, 200, "3 puntos por victoria y 1 por partida jugada.\n\nSolo cuentan las partidas con al menos 2 personas: contra bots no.", TamTexto, Tinta, false, TextAlignmentOptions.TopLeft, false);
        Letra(info, 28, 300, 374, 40, "Tus puntos", TamTexto, Tinta, false, TextAlignmentOptions.TopLeft, false).fontStyle = FontStyles.Bold;
        txtMisPuntos = Letra(info, 28, 344, 374, 130, "", TamTexto, Tinta, false, TextAlignmentOptions.TopLeft, false);
        RectTransform reinicio = Caja("Reinicio", info, 28, 494, 374, 126, "panel_madera_oscura");
        Letra(reinicio, 22, 14, 330, 32, "La semanal se reinicia en", TamDetalle, CremaApagada);
        txtReinicio = Letra(reinicio, 22, 50, 330, 60, "", TamTarjeta, Oro, true);
        BotonEn(info, 28, 900, 374, 70, "gris", "ACTUALIZAR", () =>
        {
#if !MUS_TINKO_SIN_INTERNET
            SocialMus.Instancia.CargarClasificacion(TipoClasificacion);
#endif
        });

        return p.gameObject;
    }

    private void ActualizarClasificacionMenu()
    {
        PintarChips(chipsClasificacion, pestanaClasificacion);
        TimeSpan queda = PerfilMus.QuedaSemana;
        txtReinicio.text = queda.Days + " días " + queda.Hours + " h";

#if !MUS_TINKO_SIN_INTERNET
        SocialMus s = SocialMus.Instancia;
        string puesto = s.MiPuesto != null && s.TipoCargado != "amigos" ? "\nTu puesto: " + s.MiPuesto.Rango + ".º" : "";
        txtMisPuntos.text = "Esta semana: " + PerfilMus.PuntosSemana + "\nEn total: " + PerfilMus.PuntosTotal + puesto;

        if (versionClasifPintada == s.Version)
            return;

        versionClasifPintada = s.Version;
        List<SocialMus.Puesto> lista = s.TipoCargado == TipoClasificacion ? s.Clasificacion : new List<SocialMus.Puesto>();

        for (int i = 0; i < 3; i++)
        {
            bool hay = i < lista.Count;
            podio[i].Raiz.SetActive(hay);

            if (!hay)
                continue;

            PintarCara(podio[i].Cara, lista[i].Nombre, false);
            podio[i].Nombre.text = lista[i].Nombre + (lista[i].Yo ? " (tú)" : "");
            podio[i].Nombre.color = lista[i].Yo ? Oro : Crema;
            podio[i].Puntos.text = lista[i].Puntos.ToString("0") + " puntos";
        }

        if (lista.Count > 0 && podioAnimado != s.TipoCargado)
        {
            podioAnimado = s.TipoCargado;
            StartCoroutine(SubirPodio(Mathf.Min(3, lista.Count)));
        }

        for (int i = 0; i < filasClasif.Length; i++)
        {
            int k = i + 3;
            bool hay = k < lista.Count;
            filasClasif[i].Raiz.SetActive(hay);

            if (!hay)
                continue;

            SocialMus.Puesto e = lista[k];
            filasClasif[i].Resalte.enabled = e.Yo;
            filasClasif[i].Puesto.text = e.Rango + ".º";
            PintarCara(filasClasif[i].Cara, e.Nombre, false);
            filasClasif[i].Nombre.text = e.Nombre + (e.Yo ? " (tú)" : "");
            filasClasif[i].Puntos.text = e.Puntos.ToString("0");
        }

        if (s.CargandoClasificacion && lista.Count == 0)
            estadoClasif.Poner(EstadoLista.Cargando, "Cargando...");
        else if (!string.IsNullOrEmpty(s.ErrorClasificacion))
            estadoClasif.Poner(EstadoLista.Error, "<size=85%>" + s.ErrorClasificacion + "</size>");
        else if (lista.Count == 0 && s.TipoCargado == TipoClasificacion)
            estadoClasif.Poner(EstadoLista.Vacio, "Aún no hay nadie en esta clasificación.\n<size=80%>¡Juega una partida con otra persona y serás el primero!</size>");
        else
            estadoClasif.Poner(EstadoLista.Nada, "");
#else
        foreach (var f in filasClasif) f.Raiz.SetActive(false);
        foreach (var c in podio) c.Raiz.SetActive(false);
        estadoClasif.Poner(EstadoLista.Vacio, "La clasificación no está disponible en esta versión.");
        txtMisPuntos.text = "Esta semana: " + PerfilMus.PuntosSemana + "\nEn total: " + PerfilMus.PuntosTotal;
#endif
    }

    // Los escalones suben de uno en uno, del 3.º al 1.º, y el ganador se lleva un pop y unos destellos.
    private System.Collections.IEnumerator SubirPodio(int cuantos)
    {
        for (int i = 0; i < cuantos; i++)
            AnimUIMus.Fundir((RectTransform)podio[i].Raiz.transform, 0f, 0f);   // ninguno a la vista hasta su turno

        for (int i = cuantos - 1; i >= 0; i--)
        {
            AnimUIMus.Entrar((RectTransform)podio[i].Raiz.transform, new Vector2(0f, -40f), 0.22f);
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Madera, 1f + (2 - i) * 0.08f);
            yield return new WaitForSecondsRealtime(0.1f);
        }

        yield return new WaitForSecondsRealtime(0.12f);

        if (podio[0].Raiz.activeInHierarchy)
        {
            AnimUIMus.Pop(podio[0].Cara.Raiz, 1.12f);
            ParticulasUIMus.Destellos(podio[0].Cara.Raiz, 3);
        }
    }

    // ------------------------------------------------------------------ MISMA WIFI

    private GameObject CrearPantallaWifi()
    {
        RectTransform p = Caja("Wifi", contenidoMenu, 0, 0, 1560, 1000);
        Image farol = Caja("Farol", p, 0, 8, 56, 56).gameObject.AddComponent<Image>();
        farol.sprite = IconosMus.Sprite(IconoMus.Farol);
        farol.color = Oro;
        farol.raycastTarget = false;
        Letra(p, 72, 0, 700, 74, "Misma WiFi", TamTitulo, Oro, true);
        BotonEn(p, 1310, 8, 250, 62, "gris", "VOLVER", () => IrA(PantallaMenu.Inicio));

        RectTransform caja = Caja("Caja", p, 250, 96, 1060, 900, "panel_madera");
        Transform c = caja;

        Button crear = Boton(c, "azul", "CREAR PARTIDA (MISMA WIFI)", new Vector2(560, 70), () =>
        {
            GuardarNombre(campoNombreUI.text);
            conexion?.CrearPartida();
        }, 28);
        Rect(crear.gameObject, c, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(560, 70));

        campoIpUI = Campo(c, new Vector2(-95, -126), new Vector2(360, 70), "IP del host", conexion != null ? conexion.IpGuardada : "127.0.0.1");
        Button unirse = Boton(c, "verde", "UNIRSE", new Vector2(190, 70), () =>
        {
            GuardarNombre(campoNombreUI.text);
            conexion?.Unirse(campoIpUI.text);
        }, 28);
        Rect(unirse.gameObject, c, new Vector2(0.5f, 1f), new Vector2(185, -126), new Vector2(190, 70));

        // Buscar la partida de otro movil en la misma WiFi (sin escribir la IP).
        CrearBusquedaLan(c, -222);

        Button demo = Boton(c, "naranja", "MODO DEMO (PARA GRABAR)", new Vector2(420, 56), EmpezarDemoDesdeMenu, 22);
        Rect(demo.gameObject, c, new Vector2(0.5f, 1f), new Vector2(0, -470), new Vector2(420, 56));

        GameObject estado = new("Estado", typeof(RectTransform));
        Rect(estado, c, new Vector2(0.5f, 1f), new Vector2(0, -560), new Vector2(940, 300));
        txtEstadoMenuUI = Texto(estado.transform, "", 26, Crema);
        return p.gameObject;
    }

    // ------------------------------------------------------------------ cada fotograma (con el menu a la vista)

    private bool menuEnMarcha;

    private void ActualizarMenuNuevo()
    {
        if (marcoMenu == null)
            return;

        if (!menuEnMarcha)
        {
            menuEnMarcha = true;
            IrA(pantallaMenu);
        }

        // El marco se escala para caber en la pantalla.
        Vector2 tam = ((RectTransform)panelMenuUI.transform).rect.size;
        float escala = Mathf.Clamp(Mathf.Min((tam.x - 40f) / AnchoMarco, (tam.y - 40f) / AltoMarco), 0.3f, 1.35f);
        marcoMenu.localScale = new Vector3(escala, escala, 1f);

        ActualizarNaipesInicio();
        ActualizarAvisoMenu();

#if !MUS_TINKO_SIN_INTERNET
        int solicitudes = SocialMus.Instancia.Solicitudes.Count;
        insigniaAmigos.SetActive(solicitudes > 0);
        txtInsigniaAmigos.text = solicitudes.ToString();
#endif

        if (Time.unscaledTime < siguienteRefrescoMenu)
            return;

        siguienteRefrescoMenu = Time.unscaledTime + 0.25f;

        switch (pantallaMenu)
        {
            case PantallaMenu.Inicio: ActualizarInicio(); break;
            case PantallaMenu.Salas: ActualizarSalasMenu(); break;
            case PantallaMenu.Perfil: ActualizarPerfil(); break;
            case PantallaMenu.Amigos: ActualizarAmigosMenu(); break;
            case PantallaMenu.Clasificacion: ActualizarClasificacionMenu(); break;
            case PantallaMenu.Wifi: ActualizarBusquedaLan(); break;
        }
    }
}
