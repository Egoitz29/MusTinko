using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// MODO "MUS CON MAÑAS" (Docs/ModoManas.md)
//  - En el menu hay una tarjeta propia; en la sala el host puede encenderlo o apagarlo.
//  - La Feria: despues de repartir, cada uno elige una maña entre las que le salen (cartas de papel).
//  - Intercambio: eliges la carta que le pasas a tu companero.
//  - "Quiero y redoblo" aparece en la barra de acciones si llevas el Redoble guardado.
//  - Un panel a la derecha ensena las mañas que hay en la mesa y lo que has visto con ellas.
public partial class VistaMesaOnlineMus
{
    // Por ahora desactivado: sin la tarjeta del menu ni el boton de la sala. Para activarlo, en el Inspector
    // de VistaMesaOnlineMus escribe "maña" en el buscador y marca "Mañas Activadas".
    [Header("Mus con Mañas")]
    [Tooltip("Desactivado por ahora. Marcalo para que salga la tarjeta \"Mus con Mañas\" en el menu y el boton del modo en la sala.")]
    [SerializeField] private bool mañasActivadas = false;

    // Lo que se ha pedido desde el menu: -1 nada, 0 mus normal, 1 mus con mañas. Se aplica al crear la sala.
    private int modoManasPedido = -1;

    private sealed class CartaFeriaUI
    {
        public RectTransform Raiz;
        public TextMeshProUGUI Nombre, Rareza, Texto;
        public readonly List<Button> Botones = new();
    }

    private GameObject panelFeriaUI;
    private TextMeshProUGUI txtFeriaTitulo, txtFeriaInfo;
    private readonly CartaFeriaUI[] cartasFeriaUI = new CartaFeriaUI[4];
    private Button botonNadaFeria;
    private string firmaFeriaPintada = "";

    private GameObject panelIntercambioUI;
    private TextMeshProUGUI txtIntercambio;
    private readonly Button[] botonesIntercambio = new Button[4];

    private GameObject panelManasMesaUI;
    private TextMeshProUGUI txtManasMesa;
    private Button botonModoSala;
    private Button botonSenasSala;

    private const float AnchoCartaFeria = 420f;
    private const float AltoCartaFeria = 470f;

    private void CrearInterfazManas()
    {
        // Quiero y redoblo: va con los demas botones de accion (se ensena solo cuando es legal).
        botonesAccion[TipoAccionMus.QuieroRedoble] = Boton(barraAcciones.transform, "dorado", "Quiero y redoblo", new Vector2(250, HudMovil ? 110 : 88),
            () => Pedir(AccionMus.QuieroRedoble), 30);
        botonesAccion[TipoAccionMus.QuieroRedoble].gameObject.SetActive(false);

        // ---- La Feria ----
        panelFeriaUI = Panel("Feria", raizUI, "panel_madera", new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1880, 780));
        GameObject titulo = new("Titulo", typeof(RectTransform));
        Rect(titulo, panelFeriaUI.transform, new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(1800, 80));
        txtFeriaTitulo = Texto(titulo.transform, "LA FERIA: ELIGE TU MAÑA", 60, Oro, true);
        GameObject info = new("Info", typeof(RectTransform));
        Rect(info, panelFeriaUI.transform, new Vector2(0.5f, 1f), new Vector2(0, -96), new Vector2(1800, 50));
        txtFeriaInfo = Texto(info.transform, "", 28, Crema);

        for (int i = 0; i < cartasFeriaUI.Length; i++)
        {
            CartaFeriaUI c = new() { Raiz = Caja("CartaMaña" + i, panelFeriaUI.transform, 0, 160, AnchoCartaFeria, AltoCartaFeria, "panel_pergamino") };
            c.Nombre = Letra(c.Raiz, 20, 18, AnchoCartaFeria - 40, 62, "", 42, Tinta, true, TextAlignmentOptions.Center, false);
            c.Rareza = Letra(c.Raiz, 20, 82, AnchoCartaFeria - 40, 36, "", 24, new Color(0.45f, 0.3f, 0.15f), false, TextAlignmentOptions.Center, false);
            c.Texto = Letra(c.Raiz, 26, 126, AnchoCartaFeria - 52, 170, "", 28, Tinta, false, TextAlignmentOptions.Top, false);
            cartasFeriaUI[i] = c;
        }

        botonNadaFeria = Boton(panelFeriaUI.transform, "gris", "NO COGER NADA", new Vector2(360, 66), () => Pedir(AccionMus.ElegirMana(IdMana.Ninguna)), 26);
        Rect(botonNadaFeria.gameObject, panelFeriaUI.transform, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(360, 66));
        panelFeriaUI.SetActive(false);

        // ---- Intercambio ----
        panelIntercambioUI = Panel("Intercambio", raizUI, "panel_madera", new Vector2(0.5f, 0f), new Vector2(0, 200), new Vector2(1300, 240));
        GameObject ti = new("Titulo", typeof(RectTransform));
        Rect(ti, panelIntercambioUI.transform, new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(1240, 80));
        txtIntercambio = Texto(ti.transform, "", 34, Oro, true);

        for (int i = 0; i < botonesIntercambio.Length; i++)
        {
            int posicion = i;
            botonesIntercambio[i] = Boton(panelIntercambioUI.transform, "verde", "", new Vector2(290, 90), () => Pedir(AccionMus.DarCarta(posicion)), 26);
            Rect(botonesIntercambio[i].gameObject, panelIntercambioUI.transform, new Vector2(0.5f, 0f), new Vector2(-465 + i * 310, 24), new Vector2(290, 90));
        }

        panelIntercambioUI.SetActive(false);

        // ---- Mañas en la mesa ----
        panelManasMesaUI = Panel("ManasMesa", raizUI, "panel_madera_oscura", new Vector2(1f, 0.5f), new Vector2(-20, 140), new Vector2(520, 460));
        GameObject tm = new("Texto", typeof(RectTransform));
        Rect(tm, panelManasMesaUI.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 420));
        txtManasMesa = Texto(tm.transform, "", 24, Crema, false, TextAlignmentOptions.TopLeft);
        panelManasMesaUI.SetActive(false);

        // ---- Interruptor en la sala (solo el host lo puede tocar) ----
        botonModoSala = Boton(panelSalaUI.transform, "gris", "", new Vector2(300, 58), () =>
        {
            if (partida.IsServer)
                partida.ConfigurarManas(!partida.ModoManasSala);
        }, 22);
        Rect(botonModoSala.gameObject, panelSalaUI.transform, new Vector2(1f, 1f), new Vector2(-22, -20), new Vector2(300, 58));

        // ---- Jugar con o sin señas (solo el host lo puede tocar) ----
        // Va en la esquina de arriba a la derecha del dibujo de la mesa, donde no hay etiquetas de sillas.
        botonSenasSala = Boton(panelSalaUI.transform, "gris", "", new Vector2(300, 58), () =>
        {
            if (partida.IsServer)
                partida.ConfigurarSenas(!partida.SenasSala);
        }, 22);
        Rect(botonSenasSala.gameObject, panelSalaUI.transform, new Vector2(1f, 1f), new Vector2(-22, -296), new Vector2(300, 58));
    }

    // El menu pide el modo; se aplica en cuanto la sala existe y somos el host.
    private void PedirModoManas(bool activo) => modoManasPedido = activo ? 1 : 0;

    private void ActualizarManasUI(bool enMesa, bool empezada, bool revision)
    {
        if (panelFeriaUI == null)
            return;

        if (!mañasActivadas && partida.ModoManasSala && enMesa && partida.IsServer && !partida.PartidaEnCurso)
            modoManasPedido = 0;   // desactivado: la sala siempre es de mus normal

        if (modoManasPedido >= 0 && enMesa && partida.IsServer && !partida.PartidaEnCurso)
        {
            partida.ConfigurarManas(modoManasPedido == 1 && mañasActivadas);
            modoManasPedido = -1;
        }

        ActualizarBotonModoSala(enMesa);

        EstadoPublicoMus e = partida.Estado;
        bool hayManas = enMesa && empezada && !revision && e.ModoManas && e.EnCurso;
        ActualizarFeria(hayManas && e.FaseActual == FaseMus.Feria);
        ActualizarIntercambio(hayManas && e.FaseActual == FaseMus.Intercambio);
        ActualizarManasMesa(hayManas && e.FaseActual != FaseMus.Feria);
    }

    private void ActualizarBotonModoSala(bool enMesa)
    {
        if (botonModoSala == null || !panelSalaUI.activeSelf)
            return;

        if (botonModoSala.gameObject.activeSelf != mañasActivadas)
            botonModoSala.gameObject.SetActive(mañasActivadas);

        bool manas = partida.ModoManasSala;
        string color = manas ? "dorado" : "gris";
        TextMeshProUGUI t = botonModoSala.GetComponentInChildren<TextMeshProUGUI>(true);
        string texto = manas ? "MODO: MUS CON MAÑAS" : "MODO: MUS NORMAL";

        if (t.text != texto)
        {
            t.text = texto;
            botonModoSala.GetComponent<Image>().sprite = SpriteUI("boton_" + color, 22);
            botonModoSala.spriteState = new SpriteState { pressedSprite = SpriteUI("boton_" + color + "_pulsado", 22) };
            AjustarTextoBoton(botonModoSala, color);
        }

        botonModoSala.interactable = enMesa && partida.IsServer;

        if (botonSenasSala == null)
            return;

        // Con señas es lo normal (gris); sin señas es un cambio elegido (naranja, como un chip elegido).
        bool senas = partida.SenasSala;
        string colorSenas = senas ? "gris" : "naranja";
        TextMeshProUGUI ts = botonSenasSala.GetComponentInChildren<TextMeshProUGUI>(true);
        string textoSenas = senas ? "CON SEÑAS" : "SIN SEÑAS";

        if (ts.text != textoSenas)
        {
            ts.text = textoSenas;
            botonSenasSala.GetComponent<Image>().sprite = SpriteUI("boton_" + colorSenas, 22);
            botonSenasSala.spriteState = new SpriteState { pressedSprite = SpriteUI("boton_" + colorSenas + "_pulsado", 22) };
            AjustarTextoBoton(botonSenasSala, colorSenas);
        }

        botonSenasSala.interactable = enMesa && partida.IsServer;
    }

    // ---------- La Feria ----------

    private void ActualizarFeria(bool visible)
    {
        if (panelFeriaUI.activeSelf != visible)
            panelFeriaUI.SetActive(visible);

        if (!visible)
        {
            firmaFeriaPintada = "";
            return;
        }

        EstadoPublicoMus e = partida.Estado;
        int local = partida.PuestoLocal;
        bool miTurno = local >= 0 && e.JugadorActual == local && cola.Count == 0;
        ObservacionManasMus m = partida.ManasLocales;
        List<IdMana> opciones = m != null ? m.Opciones : new List<IdMana>();

        txtFeriaInfo.text = local < 0 ? "Los jugadores están eligiendo su maña."
            : opciones.Count == 0 ? "Ya has elegido. Esperando a los demás… (nadie ve lo que coge nadie hasta el final)"
            : miTurno ? "Te toca. Lo que elijas se verá en la mesa cuando hayan elegido los cuatro."
            : "Mira tus opciones: elige cuando te toque (ahora elige " + Nombre(e.JugadorActual) + ").";

        botonNadaFeria.gameObject.SetActive(opciones.Count > 0);
        botonNadaFeria.interactable = miTurno;

        string firma = partida.VersionManas + ":" + miTurno + ":" + local;

        if (firma == firmaFeriaPintada)
            return;

        firmaFeriaPintada = firma;
        float total = opciones.Count * AnchoCartaFeria + Mathf.Max(0, opciones.Count - 1) * 30f;
        float x0 = (1880f - total) * 0.5f;

        for (int i = 0; i < cartasFeriaUI.Length; i++)
        {
            CartaFeriaUI c = cartasFeriaUI[i];
            bool hay = i < opciones.Count;
            c.Raiz.gameObject.SetActive(hay);

            foreach (Button b in c.Botones)
                Destroy(b.gameObject);

            c.Botones.Clear();

            if (!hay)
                continue;

            DefinicionMana d = CatalogoManasMus.Definicion(opciones[i]);
            c.Raiz.anchoredPosition = new Vector2(x0 + i * (AnchoCartaFeria + 30f), -160f);
            c.Raiz.localRotation = Quaternion.Euler(0f, 0f, (i - (opciones.Count - 1) * 0.5f) * -1.5f);
            c.Nombre.text = d.Nombre;
            c.Rareza.text = TextoRareza(d.Rareza) + " · " + TextoDuracion(d.Duracion) + (d.Global ? " · para toda la mesa" : "");
            c.Texto.text = d.Descripcion;
            CrearBotonesCarta(c, d, local, miTurno);
        }
    }

    private void CrearBotonesCarta(CartaFeriaUI c, DefinicionMana d, int local, bool miTurno)
    {
        List<KeyValuePair<string, AccionMus>> opciones = new();

        switch (d.Objetivo)
        {
            case ObjetivoMana.Rival:
                int izquierda = (local + 3) % 4, derecha = (local + 1) % 4;
                opciones.Add(new KeyValuePair<string, AccionMus>("A " + Nombre(derecha), AccionMus.ElegirMana(d.Id, derecha)));
                opciones.Add(new KeyValuePair<string, AccionMus>("A " + Nombre(izquierda), AccionMus.ElegirMana(d.Id, izquierda)));
                break;

            case ObjetivoMana.Lance:
                for (int lance = 0; lance < 4; lance++)
                    opciones.Add(new KeyValuePair<string, AccionMus>(lance == 3 ? "Juego" : ManasMus.NombreLance(lance), AccionMus.ElegirMana(d.Id, lance)));
                break;

            default:
                opciones.Add(new KeyValuePair<string, AccionMus>("COGER", AccionMus.ElegirMana(d.Id)));
                break;
        }

        int columnas = opciones.Count > 2 ? 2 : opciones.Count;
        float ancho = (AnchoCartaFeria - 56f - (columnas - 1) * 12f) / columnas;

        for (int i = 0; i < opciones.Count; i++)
        {
            AccionMus accion = opciones[i].Value;
            int fila = i / columnas, col = i % columnas;
            float y = AltoCartaFeria - 28f - (opciones.Count > 2 ? 2 : 1) * 70f + fila * 70f;
            Button b = BotonEn(c.Raiz, 28 + col * (ancho + 12f), y, ancho, 62, "verde", opciones[i].Key, () => Pedir(accion), 24);
            b.interactable = miTurno;
            c.Botones.Add(b);
        }
    }

    private static string TextoRareza(RarezaMana r) => r switch
    {
        RarezaMana.Comun => "común",
        RarezaMana.Rara => "<color=#2C6FA6>rara</color>",
        _ => "<color=#B8860B>legendaria</color>"
    };

    private static string TextoDuracion(DuracionMana d) => d switch
    {
        DuracionMana.Mano => "esta mano",
        DuracionMana.Permanente => "permanente",
        _ => "guardada (un uso)"
    };

    // ---------- Intercambio ----------

    private void ActualizarIntercambio(bool visible)
    {
        if (panelIntercambioUI.activeSelf != visible)
            panelIntercambioUI.SetActive(visible);

        if (!visible)
            return;

        EstadoPublicoMus e = partida.Estado;
        int local = partida.PuestoLocal;
        bool miTurno = local >= 0 && e.JugadorActual == local && cola.Count == 0;
        txtIntercambio.text = miTurno
            ? "INTERCAMBIO: ELIGE LA CARTA QUE LE PASAS A TU COMPAÑERO"
            : "INTERCAMBIO: " + Nombre(e.JugadorActual) + " ELIGE QUÉ CARTA PASA";

        for (int i = 0; i < botonesIntercambio.Length; i++)
        {
            int carta = i < partida.CartasLocales.Count ? partida.CartasLocales[i] : -1;
            botonesIntercambio[i].gameObject.SetActive(miTurno && carta >= 0);
            botonesIntercambio[i].GetComponentInChildren<TextMeshProUGUI>(true).text = NombreCarta(carta);
        }
    }

    private static string NombreCarta(int carta)
    {
        if (carta < 0 || carta >= CartasMus.TotalCartas)
            return "?";

        string valor = CartasMus.Valores[CartasMus.Valor(carta)];
        valor = valor.Length > 2 ? valor.Substring(0, 1) + valor.Substring(1).ToLower() : valor;
        return valor + " de " + CartasMus.Palos[CartasMus.Palo(carta)].ToLower();
    }

    // ---------- Mañas en la mesa ----------

    private void ActualizarManasMesa(bool visible)
    {
        ObservacionManasMus m = partida.ManasLocales;
        visible &= m != null;

        if (panelManasMesaUI.activeSelf != visible)
            panelManasMesaUI.SetActive(visible);

        if (!visible)
            return;

        int local = Mathf.Max(0, partida.PuestoLocal);
        StringBuilder sb = new();
        sb.Append("<b><color=#FFD24D>MAÑAS EN LA MESA</color></b>\n");
        bool alguna = false;

        for (int paso = 0; paso < 4; paso++)
        {
            int p = (local + paso) % 4;
            List<string> nombres = new();

            foreach (ManaActivaMus a in m.EnMesa)
            {
                if (a.Jugador != p)
                    continue;

                string texto = a.TextoSinJugador().Replace("-> J" + a.Objetivo, "-> " + Nombre(a.Objetivo));
                DuracionMana d = a.Definicion.Duracion;
                nombres.Add(d == DuracionMana.Permanente ? texto + " <size=80%>(perm.)</size>" : d == DuracionMana.Guardada ? texto + " <size=80%>(guardada)</size>" : texto);
            }

            if (nombres.Count == 0)
                continue;

            alguna = true;
            string quien = paso == 0 ? "Tú" : paso == 2 ? Nombre(p) + " <size=80%>(compañero)</size>" : Nombre(p);
            sb.Append("<b>").Append(quien).Append(":</b> ").Append(string.Join(", ", nombres)).Append('\n');
        }

        if (!alguna)
            sb.Append("<color=#BBBBBB>Nadie lleva mañas.</color>\n");

        foreach (CartaVistaMus c in m.CartasVistas)
            sb.Append("<color=#9FE39F>Has espiado a ").Append(Nombre(c.Jugador)).Append(": ").Append(NombreCarta(c.Carta)).Append("</color>\n");

        if (m.CartasMazoVistas.Count > 0)
            sb.Append("<color=#9FD3FF>Ojo de Halcón: la próxima carta del mazo es ")
              .Append(string.Join(", ", m.CartasMazoVistas.ConvertAll(NombreCarta))).Append("</color>\n");

        txtManasMesa.text = sb.ToString();
    }

    // ---------- Eventos de mañas en la mesa (bocadillos) ----------

    private void MostrarEventoMana(EventoMus e)
    {
        string texto = PartidaOnlineMus.TextoEventoMana(e).ToUpper();
        texto = texto.Replace("-> J" + ManasMus.Objetivo(e.Accion), "-> " + Nombre(ManasMus.Objetivo(e.Accion)).ToUpper());
        MostrarBocadillo(e.Jugador, texto, true, new Color(0.72f, 0.52f, 0.08f));
        Anunciar(Nombre(e.Jugador) + ": " + texto);
    }
}
