using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// TANTEO DE LA MANO (Docs/ESTILO_UI.md, «Tanteo de la mano»; maqueta en Docs/Maquetas/Tanteo/)
// Una hoja de madera oscura de 1720 × 920 con tres bandas:
//   24-136   cabecera: a cuantos tantos se juega, el titulo y el marcador de las dos parejas
//   168-598  las cartas: pareja azul a la izquierda, roja a la derecha, un jugador por fila
//   612-860  los cuatro lances en naipes de papel y, a la derecha, los botones
// Cada etiqueta dorada es un lance que ha ganado ese jugador; las grises, lo que llevaba.
// Todas las cajas tienen medida fija y los textos se encogen solos (nunca por debajo de 22) para no salirse.
public partial class VistaMesaOnlineMus
{
    private const float HojaTanteoAncho = 1720f, HojaTanteoAlto = 920f;
    private const float MargenTanteo = 40f;
    private const float AnchoColumnaTanteo = 806f, AltoFilaJugador = 176f;
    // Fila de un jugador (806 de ancho): franja 0-6 · cara 18-66 · nombre 76-236 · cartas 246-496 · etiquetas 508-792.
    // Medido con la letra de verdad: el nombre mas largo de un bot ("MOSTAZA") ocupa 133 a 28 y la etiqueta mas larga
    // ("GRANDE · CABALLOS") 254 a 22; las cajas dejan holgura para que quepan sin encogerse.
    private const float TamCaraTanteo = 48f, XCaraTanteo = 18f, XNombreTanteo = 76f, AnchoNombreTanteo = 160f;
    private const float XCartasTanteo = 246f, AnchoCartaTanteo = 58f, AltoCartaTanteo = 91f, HuecoCartaTanteo = 6f;
    private const float XEtiquetasJugador = 508f, AnchoEtiquetaJugador = 284f, AltoEtiquetaJugador = 40f;
    private const float YLances = 612f, AltoLance = 248f, AnchoLance = 319f, HuecoLance = 16f, AnchoBotonesTanteo = 300f;

    // Rango de cada valor de carta como en EvaluadorManoMus: el 2 cuenta como as y el 3 como rey.
    private static readonly int[] RangoPorValor = { 1, 1, 8, 2, 3, 4, 5, 6, 7, 8 };   // AS, 2, 3, 4, 5, 6, 7, SOTA, CABALLO, REY

    private static readonly string[] NombreRangoSingular = { "", "AS", "CUATRO", "CINCO", "SEIS", "SIETE", "SOTA", "CABALLO", "REY" };
    private static readonly string[] NombreRangoPlural = { "", "ASES", "CUATROS", "CINCOS", "SEISES", "SIETES", "SOTAS", "CABALLOS", "REYES" };

    private static Color ColorPareja(int parejaAbsoluta, bool clara) => parejaAbsoluta == 0
        ? (clara ? PaletaMus.ParejaAzulClara : PaletaMus.ParejaAzul)
        : (clara ? PaletaMus.ParejaRojaClara : PaletaMus.ParejaRoja);

    private static string HexPareja(int parejaAbsoluta, bool clara) => "#" + ColorUtility.ToHtmlStringRGB(ColorPareja(parejaAbsoluta, clara));

    private void ConstruirTanteo(Transform h)
    {
        EstadoPublicoMus e = partida.Estado;
        bool espectador = partida.PuestoLocal < 0;
        int local = Mathf.Max(0, partida.PuestoLocal);
        int parejaLocal = local % 2;
        EvaluadorManoMus.Resultado[] ev = EvaluarManosTanteo();
        int[] ganadores = GanadoresDeLances(ev, e.Mano, parejaLocal);

        // ---------- Cabecera ----------
        TextMeshProUGUI limite = Letra(h, MargenTanteo, 24, 500, 42, "A " + e.Limite + " TANTOS", TamBoton, CremaApagada, true, TextAlignmentOptions.MidlineLeft, false);
        limite.characterSpacing = 6;
        TextMeshProUGUI titulo = Letra(h, MargenTanteo, 66, 520, 62, e.EnCurso ? "Tanteo de la mano" : TextoFase(e, false), TamTarjeta, Oro, true, TextAlignmentOptions.MidlineLeft);
        AjustarLetraTanteo(titulo, 26);

        int deltaAzul = parejaLocal == 0 ? tabla.TotalNosotros : tabla.TotalEllos;
        int deltaRoja = parejaLocal == 0 ? tabla.TotalEllos : tabla.TotalNosotros;
        CrearMarcadorPareja(h, 580, 24, 0, e.Puntos0, deltaAzul, e.Limite, !espectador && parejaLocal == 0);
        Letra(h, 1100, 50, 60, 60, "VS", TamBoton, CremaApagada, true, TextAlignmentOptions.Center, false);
        CrearMarcadorPareja(h, 1160, 24, 1, e.Puntos1, deltaRoja, e.Limite, !espectador && parejaLocal == 1);

        Caja("Raya", h, MargenTanteo, 150, HojaTanteoAncho - MargenTanteo * 2, 2, "placa", new Color(1f, 0.8f, 0.3f, 0.25f));

        // ---------- Las cartas: una columna por pareja ----------
        for (int pa = 0; pa < 2; pa++)
        {
            float x = pa == 0 ? MargenTanteo : HojaTanteoAncho - MargenTanteo - AnchoColumnaTanteo;
            Color clara = ColorPareja(pa, true);
            TextMeshProUGUI cabecera = Letra(h, x + 6, 168, 280, 40, pa == 0 ? "PAREJA AZUL" : "PAREJA ROJA", TamBoton, clara, true, TextAlignmentOptions.MidlineLeft, false);
            cabecera.characterSpacing = 8;
            Caja("Linea", h, x + 296, 187, AnchoColumnaTanteo - 296, 2, "placa", new Color(clara.r, clara.g, clara.b, 0.35f));

            // En tu pareja vas tu primero.
            int primero = pa == parejaLocal && !espectador ? local : pa;
            int[] puestos = { primero, (primero + 2) % 4 };

            for (int k = 0; k < 2; k++)
                CrearFilaJugadorTanteo(h, x, 220 + k * (AltoFilaJugador + 14), puestos[k], pa, local, espectador, e.Mano, ev, ganadores);
        }

        // ---------- Los lances ----------
        for (int i = 0; i < tabla.Filas.Length; i++)
            CrearNaipeLance(h, MargenTanteo + i * (AnchoLance + HuecoLance), tabla.Filas[i], i, ganadores[i], parejaLocal);

        CrearBotonesTanteo(h);
    }

    // ------------------------------------------------------------------ cabecera

    private void CrearMarcadorPareja(Transform h, float x, float y, int pareja, int total, int delta, int limite, bool tuya)
    {
        const float Ancho = 520, Alto = 112;
        RectTransform caja = Caja("Marcador", h, x, y, Ancho, Alto, "placa", new Color(0f, 0f, 0f, 0.28f));

        Letra(caja, 24, 12, 100, 44, pareja == 0 ? "AZUL" : "ROJA", TamBoton, ColorPareja(pareja, true), true, TextAlignmentOptions.MidlineLeft, false);

        RectTransform chip = Caja("Suma", caja, 130, 14, 80, 40, "placa", delta > 0 ? ColorPareja(pareja, false) : new Color(1f, 0.95f, 0.84f, 0.12f));
        Letra(chip, 0, 0, 80, 40, "+" + delta, TamBoton, Crema, true, TextAlignmentOptions.Center, false);

        if (tuya)
            AjustarLetraTanteo(Letra(caja, 222, 16, 130, 36, "TU PAREJA", TamDetalle, CremaApagada, false, TextAlignmentOptions.MidlineLeft, false), TamDetalle);

        Letra(caja, 352, 4, 144, 64, total + "<size=50%><color=#D9C4A1> /" + limite + "</color></size>", TamTarjeta, Crema, true, TextAlignmentOptions.MidlineRight, false);

        // Barra: lo que llevabais en el color de la pareja y lo de esta mano, mas claro, a continuacion.
        RectTransform barra = Caja("Barra", caja, 24, 82, Ancho - 48, 14, "placa", new Color(0f, 0f, 0f, 0.45f));
        float ahora = Mathf.Clamp01(total / (float)Mathf.Max(1, limite));
        float antes = Mathf.Clamp01((total - delta) / (float)Mathf.Max(1, limite));

        if (ahora > 0f)
            Caja("Nuevo", barra, 0, 0, barra.sizeDelta.x * ahora, 14, "placa", ColorPareja(pareja, true));

        if (antes > 0f)
            Caja("Antes", barra, 0, 0, barra.sizeDelta.x * antes, 14, "placa", ColorPareja(pareja, false));
    }

    // ------------------------------------------------------------------ jugadores

    private void CrearFilaJugadorTanteo(Transform h, float x, float y, int puesto, int pareja, int local, bool espectador, int mano,
        EvaluadorManoMus.Resultado[] ev, int[] ganadores)
    {
        RectTransform fila = Caja("Jugador_" + puesto, h, x, y, AnchoColumnaTanteo, AltoFilaJugador, "placa", new Color(0f, 0f, 0f, 0.22f));
        Caja("Franja", fila, 0, 8, 6, AltoFilaJugador - 16, "placa", ColorPareja(pareja, true));

        bool persona = partida.ClienteEnSitio(puesto) != PartidaOnlineMus.SinCliente;
        string nombre = persona ? partida.NombreEnSitio(puesto) : ColoresJugadoresMus.Nombres[ColoresJugadoresMus.PersonajeDe(puesto)];
        Color colorJugador = ColoresJugadoresMus.ColorDe(puesto);

        Cara cara = Circulo(fila, XCaraTanteo, (AltoFilaJugador - TamCaraTanteo) * 0.5f, TamCaraTanteo);
        cara.Fondo.color = colorJugador;
        cara.Letra.text = Inicial(nombre);

        AjustarLetraTanteo(Letra(fila, XNombreTanteo, 40, AnchoNombreTanteo, 46, nombre, TamBoton, colorJugador, true, TextAlignmentOptions.MidlineLeft), TamDetalle);

        string quien = !espectador && puesto == local ? "tú" : !espectador && puesto == (local + 2) % 4 ? "pareja" : espectador ? "" : "rival";
        List<string> partes = new();
        if (quien.Length > 0) partes.Add(quien);
        if (!persona) partes.Add("bot");
        if (puesto == mano) partes.Add("mano");
        AjustarLetraTanteo(Letra(fila, XNombreTanteo, 88, AnchoNombreTanteo, 60, string.Join(" · ", partes), TamDetalle, CremaApagada, false, TextAlignmentOptions.TopLeft, false), TamDetalle);

        int[] cartas = CartasDeTanteo(puesto);
        EvaluadorManoMus.Resultado r = ev[puesto];
        HashSet<int> clave = new();
        List<(string texto, bool gana)> etiquetas = new();
        List<int> lancesGanados = new();

        for (int i = 0; i < 4; i++)
            if (ganadores[i] == puesto)
                lancesGanados.Add(i);

        if (r != null)
        {
            foreach (int i in lancesGanados)
            {
                MarcarCartasClave(cartas, r, i, clave);
                etiquetas.Add((tabla.Filas[i].Lance + " · " + DescripcionLance(r, i), true));
            }

            // Ganar los cuatro lances no cabe en cuatro etiquetas: van de dos en dos y sin detalle.
            if (etiquetas.Count > 3)
            {
                etiquetas.Clear();
                etiquetas.Add((tabla.Filas[0].Lance + " · " + tabla.Filas[1].Lance, true));
                etiquetas.Add((tabla.Filas[2].Lance + " · " + tabla.Filas[3].Lance, true));
            }

            if (!lancesGanados.Contains(2) && etiquetas.Count < 3)
                etiquetas.Add((ParesCorto(r), false));

            if (!lancesGanados.Contains(3) && etiquetas.Count < 3)
                etiquetas.Add(((r.TieneJuego ? "JUEGO " : "PUNTO ") + r.PuntosJuego, false));
        }

        // Las cartas, con las que han ganado algo subidas y con marco de oro.
        float xc = XCartasTanteo;
        float yc = (AltoFilaJugador - AltoCartaTanteo) * 0.5f;

        for (int c = 0; c < 4 && cartas[0] >= 0; c++)
        {
            bool destacada = clave.Contains(c);
            float yy = destacada ? yc - 8 : yc;
            float xx = xc + c * (AnchoCartaTanteo + HuecoCartaTanteo);

            if (destacada)
                Caja("Marco", fila, xx - 4, yy - 4, AnchoCartaTanteo + 8, AltoCartaTanteo + 8, "placa", Oro);

            RectTransform hueco = Caja("Carta", fila, xx, yy, AnchoCartaTanteo, AltoCartaTanteo);
            Image img = hueco.gameObject.AddComponent<Image>();
            img.sprite = BarajaSpritesMus.Obtener(CartasMus.Texto(cartas[c]));
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        // Las etiquetas, centradas en vertical.
        float alto = etiquetas.Count * AltoEtiquetaJugador + Mathf.Max(0, etiquetas.Count - 1) * 6f;
        float ye = (AltoFilaJugador - alto) * 0.5f;

        for (int k = 0; k < etiquetas.Count; k++)
        {
            bool gana = etiquetas[k].gana;
            RectTransform chip = Caja("Etiqueta", fila, XEtiquetasJugador, ye + k * (AltoEtiquetaJugador + 6), AnchoEtiquetaJugador, AltoEtiquetaJugador,
                "placa", gana ? Oro : new Color(1f, 0.95f, 0.84f, 0.08f));
            TextMeshProUGUI t = Letra(chip, 6, 0, AnchoEtiquetaJugador - 12, AltoEtiquetaJugador, etiquetas[k].texto, TamDetalle,
                gana ? Tinta : CremaApagada, true, TextAlignmentOptions.Center, false);
            AjustarLetraTanteo(t, TamDetalle);
        }
    }

    // ------------------------------------------------------------------ lances

    private void CrearNaipeLance(Transform h, float x, TablaTanteoMus.Fila f, int lance, int ganador, int parejaLocal)
    {
        RectTransform naipe = Caja("Lance_" + lance, h, x, YLances, AnchoLance, AltoLance, "panel_pergamino");
        int azul = parejaLocal == 0 ? f.TantosNosotros : f.TantosEllos;
        int roja = parejaLocal == 0 ? f.TantosEllos : f.TantosNosotros;
        int masTantos = azul > roja ? 0 : roja > azul ? 1 : -1;

        if (masTantos >= 0)
            Caja("Franja", naipe, 0, 14, 10, AltoLance - 28, "placa", ColorPareja(masTantos, false));

        Letra(naipe, 28, 18, AnchoLance - 56, 40, f.Lance, TamBoton, Tinta, true, TextAlignmentOptions.MidlineLeft, false);

        string tantos = azul == 0 && roja == 0 ? "<color=#594533>—</color>"
            : (azul > 0 ? "<color=" + HexPareja(0, false) + ">+" + azul + "</color>" : "") +
              (azul > 0 && roja > 0 ? "  " : "") +
              (roja > 0 ? "<color=" + HexPareja(1, false) + ">+" + roja + "</color>" : "");
        Letra(naipe, 28, 58, AnchoLance - 56, 64, tantos, TamTarjeta, Tinta, true, TextAlignmentOptions.MidlineLeft, false);

        TextMeshProUGUI detalle = Letra(naipe, 28, 128, AnchoLance - 56, 104, DetalleLance(f, lance, ganador), TamTexto, PaletaMus.TintaSuave,
            false, TextAlignmentOptions.TopLeft, false);
        AjustarLetraTanteo(detalle, TamDetalle);
    }

    // Como se cobraron los tantos del lance y quien lo gano con las cartas.
    private string DetalleLance(TablaTanteoMus.Fila f, int lance, int ganador)
    {
        List<string> como = new();
        int jugadas = 0;

        foreach (ConceptoTanteoMus c in f.Conceptos)
        {
            switch (c.Tipo)
            {
                case TipoConceptoMus.EnPaso: como.Add("En paso +" + c.Tantos); break;
                case TipoConceptoMus.Querido: como.Add("Envite de " + c.Tantos + ", querido"); break;
                case TipoConceptoMus.NoQuerido: como.Add("No querido +" + c.Tantos); break;
                case TipoConceptoMus.Ordago: como.Add("Órdago querido"); break;
                case TipoConceptoMus.Pares:
                case TipoConceptoMus.Juego:
                case TipoConceptoMus.Punto: jugadas += c.Tantos; break;
                case TipoConceptoMus.Mana: como.Add("Maña +" + c.Tantos); break;
                case TipoConceptoMus.Pedrete: como.Add("Pedrete +" + c.Tantos); break;
            }
        }

        if (jugadas > 0)
            como.Add((lance == 2 ? "Pares" : lance == 3 ? f.Lance == "PUNTO" ? "Punto" : "Juego" : "Jugadas") + " +" + jugadas);

        // Cada cosa en su linea: asi no se parte un "+5" suelto al final de la linea.
        string texto = como.Count > 0 ? string.Join("\n", como) : lance == 2 ? "Nadie tiene pares" : "Sin tantos";

        if (ganador >= 0)
            texto += "\nGana " + NombreCortoTanteo(ganador);

        return texto;
    }

    // ------------------------------------------------------------------ botones

    // A la derecha de los lances, uno debajo de otro y del mismo ancho.
    private void CrearBotonesTanteo(Transform h)
    {
        RectTransform columna = Caja("Botones", h, HojaTanteoAncho - MargenTanteo - AnchoBotonesTanteo, YLances, AnchoBotonesTanteo, AltoLance);
        VerticalLayoutGroup v = columna.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 16;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = v.childForceExpandHeight = true;

        botonSiguienteUI = Boton(columna, "verde", "SIGUIENTE MANO", new Vector2(AnchoBotonesTanteo, 116), () => partida.PedirSiguienteMano(), TamBoton);
        Boton(columna, "gris", "VER LA MESA", new Vector2(AnchoBotonesTanteo, 116), () => tablaVisible = false, TamBoton);
        CrearBotonesFinTanteo(columna);
    }

    // ------------------------------------------------------------------ calculos

    private int[] CartasDeTanteo(int puesto) => manosVistas == null || manosVistas.Length < 16
        ? new[] { -1, -1, -1, -1 }
        : new[] { manosVistas[puesto * 4], manosVistas[puesto * 4 + 1], manosVistas[puesto * 4 + 2], manosVistas[puesto * 4 + 3] };

    private EvaluadorManoMus.Resultado[] EvaluarManosTanteo()
    {
        EvaluadorManoMus.Resultado[] ev = new EvaluadorManoMus.Resultado[4];

        for (int p = 0; p < 4; p++)
        {
            int[] cartas = CartasDeTanteo(p);
            ev[p] = cartas[0] >= 0 ? CartasMus.Evaluar(cartas) : null;
        }

        return ev;
    }

    // Quien gana cada lance con las cartas (-1 nadie). Solo cuenta si su pareja es la que se lleva el lance en el tanteo.
    private int[] GanadoresDeLances(EvaluadorManoMus.Resultado[] ev, int mano, int parejaLocal)
    {
        int[] g = { -1, -1, -1, -1 };

        foreach (EvaluadorManoMus.Resultado r in ev)
            if (r == null)
                return g;

        int[] orden = ComparadorLancesMus.OrdenDesdeMano(Mathf.Clamp(mano, 0, 3));
        g[0] = ComparadorLancesMus.GanadorGrande(ev, orden);
        g[1] = ComparadorLancesMus.GanadorChica(ev, orden);
        g[2] = ComparadorLancesMus.GanadorPares(ev, orden);
        g[3] = ComparadorLancesMus.GanadorJuegoPunto(ev, out _, orden);   // online no se juega con la Real

        for (int i = 0; i < 4; i++)
        {
            int ganadorTabla = tabla.Filas[i].Ganador;   // 0 nosotros, 1 ellos, -1 nadie
            int parejaJugador = g[i] < 0 ? -1 : g[i] % 2 == parejaLocal ? 0 : 1;

            if (ganadorTabla < 0 || parejaJugador != ganadorTabla)
                g[i] = -1;
        }

        return g;
    }

    // Con que gana el lance: "REYES", "AS", "DUPLES", "31"...
    private static string DescripcionLance(EvaluadorManoMus.Resultado r, int lance)
    {
        int[] rangos = r.RangosOrdenados;

        switch (lance)
        {
            case 0:
            case 1:
            {
                int rango = lance == 0 ? rangos[3] : rangos[0];
                int cuantas = 0;
                foreach (int x in rangos) if (x == rango) cuantas++;
                return cuantas >= 2 ? NombreRangoPlural[rango] : NombreRangoSingular[rango];
            }
            case 2:
                switch (r.Pares)
                {
                    case EvaluadorManoMus.TipoPares.Duples: return "DUPLES";
                    case EvaluadorManoMus.TipoPares.Medias: return "MEDIAS";
                    default: return NombreRangoPlural[RangoDelPar(rangos)];
                }
            default:
                return r.PuntosJuego.ToString();
        }
    }

    // Lo que lleva de pares, corto para que quepa en la etiqueta: "PAR DE SIETES", "MEDIAS", "SIN PARES".
    private static string ParesCorto(EvaluadorManoMus.Resultado r) => r.Pares switch
    {
        EvaluadorManoMus.TipoPares.Duples => "DUPLES",
        EvaluadorManoMus.TipoPares.Medias => "MEDIAS",
        EvaluadorManoMus.TipoPares.Par => "PAR DE " + NombreRangoPlural[RangoDelPar(r.RangosOrdenados)],
        _ => "SIN PARES"
    };

    private static int RangoDelPar(int[] rangos)
    {
        for (int i = 3; i > 0; i--)
            if (rangos[i] == rangos[i - 1])
                return rangos[i];

        return rangos[3];
    }

    // Las cartas que han hecho ganar el lance (no en el juego: ahi cuentan las cuatro).
    private static void MarcarCartasClave(int[] cartas, EvaluadorManoMus.Resultado r, int lance, HashSet<int> clave)
    {
        if (lance == 3 || cartas[0] < 0)
            return;

        int[] rangos = new int[4];
        for (int c = 0; c < 4; c++)
            rangos[c] = RangoPorValor[CartasMus.Valor(cartas[c])];

        for (int c = 0; c < 4; c++)
        {
            int iguales = 0;
            for (int d = 0; d < 4; d++) if (rangos[d] == rangos[c]) iguales++;

            bool es = lance == 0 ? rangos[c] == r.RangosOrdenados[3]
                : lance == 1 ? rangos[c] == r.RangosOrdenados[0]
                : iguales >= 2;

            if (es)
                clave.Add(c);
        }
    }

    private string NombreCortoTanteo(int puesto)
    {
        bool persona = partida.ClienteEnSitio(puesto) != PartidaOnlineMus.SinCliente;
        return persona ? partida.NombreEnSitio(puesto) : ColoresJugadoresMus.Nombres[ColoresJugadoresMus.PersonajeDe(puesto)];
    }

    // Que el texto quepa en su caja: se encoge hasta "minimo" (nunca menos de 22, la letra mas pequena de la guia)
    // y, si aun asi no cabe, se corta con puntos suspensivos en vez de salirse.
    private static void AjustarLetraTanteo(TextMeshProUGUI t, float minimo)
    {
        t.enableAutoSizing = true;
        t.fontSizeMin = Mathf.Max(EscalaLetraMus.Detalle, Mathf.Min(minimo, t.fontSizeMax));
        t.overflowMode = TextOverflowModes.Ellipsis;
    }
}
