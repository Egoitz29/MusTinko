using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Monedas: saldo y regalo diario en el menu, mesa con entrada en la sala,
// se paga la entrada al empezar y la pareja ganadora cobra el doble.
public partial class VistaMesaOnlineMus
{
    private TextMeshProUGUI txtSaldoMenu, txtEstadisticasMenu;
    private Button botonRegaloMenu;
    private int saldoMostrado = -1;

    private readonly List<Button> botonesMesa = new();
    private readonly List<int> entradasBotones = new();
    private TextMeshProUGUI txtInfoMesa;

    private int codigoPagado, codigoCobrado, apuestaPagada, parejaPagada;

    private GameObject avisoMonedas;
    private TextMeshProUGUI txtAvisoMonedas;
    private float finAvisoMonedas;

    // ---------- Menu ----------

    private void CrearMonedasMenu()
    {
        GameObject caja = Panel("Monedas", panelMenuUI.transform, "panel_madera", new Vector2(1f, 1f), new Vector2(-40, -40), new Vector2(380, 230));
        caja.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        Icono(caja.transform, new Vector2(0f, 1f), new Vector2(30, -22), 78);

        GameObject saldo = new("Saldo", typeof(RectTransform));
        Rect(saldo, caja.transform, new Vector2(0f, 1f), new Vector2(120, -20), new Vector2(240, 80));
        txtSaldoMenu = Texto(saldo.transform, "", 54, Oro, true, TextAlignmentOptions.Left);

        GameObject stats = new("Estadisticas", typeof(RectTransform));
        Rect(stats, caja.transform, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(340, 36));
        txtEstadisticasMenu = Texto(stats.transform, "", 20, Crema);

        botonRegaloMenu = Boton(caja.transform, "dorado", "REGALO DIARIO +" + MonederoMus.RegaloDiario, new Vector2(330, 66), () =>
        {
            if (MonederoMus.ReclamarRegalo())
                MostrarAvisoMonedas("+" + MonederoMus.RegaloDiario + " monedas de regalo. ¡Vuelve manana!");
        }, 24);
        Rect(botonRegaloMenu.gameObject, caja.transform, new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(330, 66));

        Button taquilla = Boton(panelMenuUI.transform, "morado", "TAQUILLA", new Vector2(380, 84), AbrirTaquilla, 34);
        Rect(taquilla.gameObject, panelMenuUI.transform, new Vector2(1f, 1f), new Vector2(-230, -330), new Vector2(380, 84));
    }

    private Image Icono(Transform padre, Vector2 ancla, Vector2 pos, float tam)
    {
        GameObject go = new("Moneda", typeof(RectTransform), typeof(Image));
        Rect(go, padre, ancla, pos, new Vector2(tam, tam));
        Image img = go.GetComponent<Image>();
        img.sprite = SpriteUI("moneda", 0);
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // ---------- Sala: elegir mesa ----------

    private void CrearSelectorMesa(Transform padre, float y)
    {
        GameObject fila = new("Mesas", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        Rect(fila, padre, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(1000, 64));
        HorizontalLayoutGroup h = fila.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 14;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        GameObject etiqueta = new("Etiqueta", typeof(RectTransform), typeof(LayoutElement));
        etiqueta.transform.SetParent(fila.transform, false);
        LayoutElement le = etiqueta.GetComponent<LayoutElement>();
        le.preferredWidth = 150;
        le.preferredHeight = 62;
        Texto(etiqueta.transform, "MESA:", 40, Oro, true);

        IReadOnlyList<int> entradas = partida.EntradasMesa;

        for (int i = 0; i < entradas.Count; i++)
        {
            int entrada = entradas[i];
            string texto = entrada == 0 ? "GRATIS" : MonederoMus.Formato(entrada);
            Button b = Boton(fila.transform, entrada == 0 ? "gris" : "dorado", texto, new Vector2(165, 62), () => partida.CambiarApuesta(entrada), 28);
            botonesMesa.Add(b);
            entradasBotones.Add(entrada);
        }

        GameObject info = new("InfoMesa", typeof(RectTransform));
        // Dos lineas de alto: a veces sale el aviso de que no te llega.
        Rect(info, padre, new Vector2(0.5f, 1f), new Vector2(0, y - 70), new Vector2(1040, 52));
        txtInfoMesa = Texto(info.transform, "", 22, Crema);
    }

    private void ActualizarSelectorMesa(int miSitio)
    {
        int apuesta = partida.ApuestaSalaVista;
        bool soloBots = partida.IsServer && !partida.ApuestasPermitidas;

        for (int i = 0; i < botonesMesa.Count; i++)
        {
            bool elegida = entradasBotones[i] == apuesta;
            botonesMesa[i].interactable = (partida.IsServer && (!soloBots || entradasBotones[i] == 0)) || elegida;
            botonesMesa[i].transform.localScale = Vector3.one * (elegida ? 1.12f : 0.92f);
            botonesMesa[i].image.color = elegida ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        }

        int saldo = MonederoMus.Saldo;
        string texto;

        if (soloBots)
            texto = "Contra bots se juega gratis: sin monedas en juego.\n<size=85%>Para jugar con entrada hace falta al menos otra persona en la sala.</size>";
        else if (apuesta <= 0)
            texto = "Mesa gratis: sin monedas en juego.   Tienes <color=#FFD24D>" + MonederoMus.Formato(saldo) + "</color>";
        else
            texto = "Entrada " + MonederoMus.Formato(apuesta) + "  ·  Si ganais cobras <color=#7CD67C>" +
                    MonederoMus.Formato(apuesta * 2) + "</color>  ·  Tienes <color=#FFD24D>" + MonederoMus.Formato(saldo) + "</color>";

        if (!MonederoMus.PuedePagar(apuesta))
            texto += partida.IsServer
                ? "\n<color=#FF6B5E>No te llega para esta mesa: elige una mas barata</color>"
                : "\n<color=#FF6B5E>No te llega: jugaras sin apostar</color>";
        else if (!partida.IsServer)
            texto += "  <size=80%>(la mesa la elige el host)</size>";

        txtInfoMesa.text = texto;
    }

    // ---------- Pagar y cobrar ----------

    private void ActualizarMonedas(bool conectado, bool enMesa)
    {
        ActualizarAvisoMonedas();

        if (!conectado)
        {
            RodarSaldo();

            int jugadas = MonederoMus.PartidasJugadas;
            txtEstadisticasMenu.text = jugadas == 0 ? "Aun no has jugado partidas"
                : "Ganadas " + MonederoMus.PartidasGanadas + " de " + jugadas;
            botonRegaloMenu.gameObject.SetActive(MonederoMus.RegaloDisponible);
            codigoPagado = 0;
            return;
        }

        if (!enMesa || DemoActiva)
            return;

        EstadoPublicoMus e = partida.Estado;
        int local = partida.PuestoLocal;

        // Para el logro "Remontada": lo maximo que ha ido perdiendo mi pareja en esta partida.
        if (e.EnCurso && local >= 0 && e.CodigoPartida == codigoPagado)
        {
            int nos = local % 2 == 0 ? e.Puntos0 : e.Puntos1;
            int ellos = local % 2 == 0 ? e.Puntos1 : e.Puntos0;
            peorDiferencia = Mathf.Max(peorDiferencia, ellos - nos);
        }

        // Al empezar una partida en la que estoy sentado, pago la entrada.
        if (e.EnCurso && local >= 0 && e.CodigoPartida != 0 && e.CodigoPartida != codigoPagado)
        {
            codigoPagado = e.CodigoPartida;
            peorDiferencia = 0;
            parejaPagada = local % 2;
            apuestaPagada = MonederoMus.Pagar(e.Apuesta) ? e.Apuesta : 0;

            if (e.Apuesta > 0)
                MostrarAvisoMonedas(apuestaPagada > 0
                    ? "Entrada pagada: -" + MonederoMus.Formato(apuestaPagada) + " monedas. ¡Bote en juego!"
                    : "No te llegan las monedas: juegas sin apostar");
        }

        // Al terminar (y cuando la mesa ya ha ensenado el final), cobro si ha ganado mi pareja.
        if (!e.EnCurso && e.ParejaGanadora >= 0 && e.CodigoPartida == codigoPagado && codigoPagado != 0 &&
            codigoCobrado != codigoPagado && cola.Count == 0)
        {
            codigoCobrado = codigoPagado;
            bool ganamos = e.ParejaGanadora == parejaPagada;
            MonederoMus.ContarPartida(ganamos);
            int rangoAntes = PerfilMus.IndiceRango(PerfilMus.Copas);
            RegistrarEnPerfil(e, ganamos, ganamos && apuestaPagada > 0 ? apuestaPagada : 0);

            // Copas ganadas o perdidas (y si se sube o baja de rango).
            int cambio = PerfilMus.UltimoCambioCopas;
            int rangoAhora = PerfilMus.IndiceRango(PerfilMus.Copas);
            string copas = cambio == 0 ? "" : "\n" + (cambio > 0 ? "+" : "") + cambio + " copas" +
                (rangoAhora > rangoAntes ? "  ·  ¡SUBES A " + PerfilMus.RangoActual.Nombre.ToUpperInvariant() + "!" :
                 rangoAhora < rangoAntes ? "  ·  bajas a " + PerfilMus.RangoActual.Nombre : "");

            if (apuestaPagada > 0)
            {
                if (ganamos)
                {
                    MonederoMus.Cobrar(apuestaPagada * 2);
                    MostrarAvisoMonedas("¡GANAIS! +" + MonederoMus.Formato(apuestaPagada * 2) + " monedas" + copas);
                }
                else
                {
                    MostrarAvisoMonedas("Habeis perdido la entrada (" + MonederoMus.Formato(apuestaPagada) + " monedas)" + copas);
                }
            }
            else if (copas.Length > 0)
            {
                MostrarAvisoMonedas(copas.Substring(1));
            }
        }
    }

    private int peorDiferencia;

    // Al acabar la partida: estadisticas, copas, ultimas partidas y puntos de la clasificacion.
    private void RegistrarEnPerfil(EstadoPublicoMus e, bool ganamos, int monedasGanadas)
    {
        int local = Mathf.Clamp(parejaPagada, 0, 1);
        int yo = partida.PuestoLocal >= 0 ? partida.PuestoLocal : local;
        int companero = (yo + 2) % 4;
        int r1 = (yo + 1) % 4, r2 = (yo + 3) % 4;
        int humanos = 0;

        for (int p = 0; p < 4; p++)
            if (!e.EsBot(p))
                humanos++;

        string Nombre(int p) => e.EsBot(p) ? "bot" : ColoresJugadoresMus.NombresPorPuesto[p];
        string rivales = e.EsBot(r1) && e.EsBot(r2) ? "2 bots" : Nombre(r1) + " y " + Nombre(r2);

        PerfilMus.RegistrarPartida(new PerfilMus.Resumen
        {
            Ganada = ganamos,
            PorOrdago = e.PorOrdago,
            Nos = yo % 2 == 0 ? e.Puntos0 : e.Puntos1,
            Ellos = yo % 2 == 0 ? e.Puntos1 : e.Puntos0,
            Companero = ColoresJugadoresMus.NombresPorPuesto[companero],
            CompaneroHumano = !e.EsBot(companero),
            Rivales = rivales,
            Humanos = humanos,
            PeorDiferencia = peorDiferencia,
            MonedasGanadas = monedasGanadas
        });

#if !MUS_TINKO_SIN_INTERNET
        if (humanos >= 2)
            SocialMus.Instancia.SubirPuntos();
#endif
    }

    // ---------- Monedas que vuelan al contador (Docs/ESTILO_UI.md, apartado 7) ----------
    //  - Las monedas cobradas salen del botón y vuelan en arco al contador, en grupos de 5 a 10.
    //  - El contador no cuenta lo que aún está en el aire: sube rodando según van llegando.
    //  - Cada moneda que llega suena "tlin", un poco más agudo que la anterior, y vibra muy suave.
    //  - Al terminar de subir, el contador hace un pop (1,15 → 1).

    private RectTransform iconoMonedaMenu;
    private int monedasEnElAire;          // cobradas pero aún volando: el contador no las enseña todavía
    private float enElAireDesde;
    private float saldoEnPantalla = -1f;
    private bool saldoSubiendo;

    private void CobrarConMonedas(RectTransform desde, int cantidad)
    {
        if (cantidad <= 0 || iconoMonedaMenu == null)
            return;

        int cuantas = Mathf.Clamp(cantidad / 10, 5, 10);
        int porMoneda = cantidad / cuantas;
        monedasEnElAire += cantidad;
        enElAireDesde = Time.unscaledTime;

        ParticulasUIMus.Monedas(desde, iconoMonedaMenu, SpriteUI("moneda", 0), cuantas, i =>
        {
            // La última se lleva lo que sobre del reparto, para que el total cuadre.
            int llega = i == cuantas - 1 ? cantidad - porMoneda * (cuantas - 1) : porMoneda;
            monedasEnElAire = Mathf.Max(0, monedasEnElAire - llega);
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Moneda, 1f + i * 0.06f);
            VibracionMus.Seleccion();

            if (i == cuantas - 1)
            {
                ParticulasUIMus.Destellos(iconoMonedaMenu, 2);
                SonidosUIMus.Tocar(SonidosUIMus.Sonido.Exito);
            }
        });
    }

    private void RodarSaldo()
    {
        // Por si una moneda no llegara nunca (el menú se cerró a mitad), a los 3 s se da por llegada.
        if (monedasEnElAire > 0 && Time.unscaledTime - enElAireDesde > 3f)
            monedasEnElAire = 0;

        int objetivo = MonederoMus.Saldo - monedasEnElAire;

        if (saldoEnPantalla < 0f)
            saldoEnPantalla = objetivo;

        float falta = objetivo - saldoEnPantalla;

        if (Mathf.Abs(falta) > 0.5f)
        {
            // Rueda deprisa si falta mucho y despacio al final, como un cuentakilómetros.
            float paso = Mathf.Max(Mathf.Abs(falta) * 10f, 40f) * Time.unscaledDeltaTime;
            saldoEnPantalla = Mathf.MoveTowards(saldoEnPantalla, objetivo, paso);
            saldoSubiendo |= falta > 0f;
        }
        else
        {
            saldoEnPantalla = objetivo;

            if (saldoSubiendo && monedasEnElAire == 0)
            {
                saldoSubiendo = false;
                AnimUIMus.Pop(txtSaldoMenu.rectTransform, 1.15f);
            }
        }

        int mostrar = Mathf.RoundToInt(saldoEnPantalla);

        if (mostrar != saldoMostrado)
        {
            saldoMostrado = mostrar;
            txtSaldoMenu.text = MonederoMus.Formato(mostrar);
        }
    }

    // ---------- Aviso con la moneda ----------

    private void MostrarAvisoMonedas(string texto)
    {
        if (avisoMonedas == null)
        {
            avisoMonedas = Panel("AvisoMonedas", raizUI, "panel_madera", new Vector2(0.5f, 1f), new Vector2(0, -300), new Vector2(980, 110));
            avisoMonedas.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            Icono(avisoMonedas.transform, new Vector2(0f, 0.5f), new Vector2(24, 36), 76);

            GameObject t = new("Texto", typeof(RectTransform));
            Rect(t, avisoMonedas.transform, new Vector2(0.5f, 0.5f), new Vector2(40, 0), new Vector2(840, 90))
                .pivot = new Vector2(0.5f, 0.5f);
            txtAvisoMonedas = Texto(t.transform, "", 36, Oro, true);
        }

        avisoMonedas.transform.SetAsLastSibling();
        txtAvisoMonedas.text = texto;
        finAvisoMonedas = Time.time + 4.5f;
        avisoMonedas.SetActive(true);
        avisoMonedas.transform.localScale = Vector3.one * 0.6f;
    }

    private void ActualizarAvisoMonedas()
    {
        if (avisoMonedas == null || !avisoMonedas.activeSelf)
            return;

        if (Time.time > finAvisoMonedas)
        {
            avisoMonedas.SetActive(false);
            return;
        }

        float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f);
        avisoMonedas.transform.localScale = Vector3.Lerp(avisoMonedas.transform.localScale, Vector3.one, k);
    }
}
