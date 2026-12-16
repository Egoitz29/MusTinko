using System;
using System.Collections.Generic;
using System.Globalization;

// Bot que juega COMO una persona (TFG, Docs/TFG_IMITACION.md): no busca la mejor jugada, sino la que haria ella.
//
// La red se entrena en Python (Herramientas/ImitacionMus/exportar_mus.py) y se guarda en un archivo de texto.
// Para cada decision da la probabilidad de cada jugada y se elige al azar segun esas probabilidades, porque
// una persona no hace siempre lo mismo con las mismas cartas.
//
// OJO: EstadoImitacionMus tiene que decir exactamente lo mismo que adaptador_mus.py. Si se cambia uno, se cambia
// el otro. Se comprueba con comparar_mus.py.

// Lo que ve la red, con los mismos nombres y textos que el formato generico (Docs/TFG_FORMATO.md).
public static class EstadoImitacionMus
{
    private static readonly string[] Quien = { "yo", "rival_siguiente", "companero", "rival_anterior" };
    private static readonly string[] NombresTramo = { "2", "3a5", "6a10", "11mas" };
    private static readonly int[] MinimosTramo = { 2, 3, 6, 11 };

    public static string Tramo(int tantos)
    {
        int t = 0;
        while (t + 1 < MinimosTramo.Length && tantos >= MinimosTramo[t + 1]) t++;
        return NombresTramo[t];
    }

    // null si el estudio no contempla esa jugada (descartes y mañas).
    public static string Nombre(AccionMus a)
    {
        switch (a.Tipo)
        {
            case TipoAccionMus.Mus: return "mus";
            case TipoAccionMus.NoHayMus: return "no_hay_mus";
            case TipoAccionMus.Pedrete: return "pedrete";
            case TipoAccionMus.Pasar: return "pasar";
            case TipoAccionMus.Quiero: return "quiero";
            case TipoAccionMus.NoQuiero: return "no_quiero";
            case TipoAccionMus.Ordago: return "ordago";
            case TipoAccionMus.Envidar: return "envidar_" + Tramo(a.Valor);
            case TipoAccionMus.Reenvidar: return "subir_" + Tramo(a.Valor);
            default: return null;
        }
    }

    public static int MaximoEnvite(ObservacionMus obs, TipoAccionMus tipo) =>
        tipo == TipoAccionMus.Envidar ? Math.Max(2, obs.Limite - 1) : obs.Limite - 1 - obs.TantosApostados;

    // Las jugadas posibles con todos los tramos de envite que permite el limite (el motor solo lista el de 2).
    public static List<AccionMus> Candidatas(ObservacionMus obs, IReadOnlyList<AccionMus> legales)
    {
        List<AccionMus> c = new();

        foreach (AccionMus a in legales)
        {
            if (a.Tipo == TipoAccionMus.Envidar || a.Tipo == TipoAccionMus.Reenvidar)
            {
                foreach (int minimo in MinimosTramo)
                    if (minimo <= MaximoEnvite(obs, a.Tipo))
                        c.Add(new AccionMus(a.Tipo, minimo));
            }
            else if (Nombre(a) != null)
            {
                c.Add(a);
            }
        }

        return c;
    }

    private static string Lance(FaseMus fase) => fase == FaseMus.JuegoPunto ? "juego" : fase.ToString().ToLowerInvariant();

    private static string Situacion(ObservacionMus obs)
    {
        if (obs.Fase == FaseMus.Mus)
            return "mus";

        string lance = Lance(obs.Fase);

        if (obs.Fase == FaseMus.JuegoPunto &&
            !obs.HistorialMano.Exists(e => e.Tipo == TipoEventoMus.Declaracion && e.Fase == FaseMus.JuegoPunto && e.Dato == 1))
            lance = "punto";

        switch (obs.EstadoEnvite)
        {
            case MotorEnvitesMus.EstadoEnvite.OrdagoPendiente: return lance + ":responder_ordago";
            case MotorEnvitesMus.EstadoEnvite.PendienteRespuesta: return lance + ":responder";
            default: return lance + ":abrir";
        }
    }

    public static void Describir(ObservacionMus obs, Action<string, double> numero, Action<string, string> texto)
    {
        texto("situacion", Situacion(obs));
        texto("posicion", obs.PosicionRespectoMano.ToString(CultureInfo.InvariantCulture));

        for (int i = 0; i < 4; i++)
            numero("carta" + (i + 1), obs.Evaluacion.RangosOrdenados[i]);

        texto("pares", obs.Evaluacion.Pares.ToString());
        numero("puntos_juego", obs.Evaluacion.PuntosJuego);
        numero("tantos_propios", obs.PuntosPropios);
        numero("tantos_rivales", obs.PuntosRivales);
        numero("limite", obs.Limite);
        numero("tantos_apostados", obs.TantosApostados);
        texto("envida", obs.ParejaEnvidante < 0 ? "nadie" : obs.ParejaEnvidante == obs.Pareja ? "nosotros" : "rivales");
        numero("mus_corrido", obs.MusCorrido ? 1 : 0);
        numero("ronda_mus", obs.RondaMus);

        foreach (TipoSenalMus s in obs.SenalesRecibidas)
            texto("senas_companero", s.ToString());

        for (int i = 0; i < 4; i++)
            numero("descartes_" + Quien[i], obs.CartasDescartadas[(obs.Jugador + i) % 4]);

        foreach (EventoMus e in obs.HistorialMano)
        {
            if (e.Tipo != TipoEventoMus.Accion && e.Tipo != TipoEventoMus.Declaracion)
                continue;

            string quien = Quien[(e.Jugador - obs.Jugador + 4) % 4];

            if (e.Tipo == TipoEventoMus.Declaracion)
                texto("historial", quien + ":" + (e.Fase == FaseMus.Pares ? "pares" : "juego") + (e.Dato == 1 ? ":tiene" : ":no_tiene"));
            else if (e.Accion.Tipo == TipoAccionMus.Descartar)
                texto("historial", quien + ":descarte:" + AccionMus.ContarBits(e.Accion.Valor));
            else
                texto("historial", quien + ":" + Lance(e.Fase) + ":" + Nombre(e.Accion));
        }
    }
}

// La red entrenada con una persona, tal como la guarda exportar_mus.py.
public class ModeloImitacionMus
{
    public const int Version = 1;

    private class Capa
    {
        public int Entradas, Salidas;
        public float[] W, B;
    }

    public string Jugador { get; private set; } = "";
    private readonly Dictionary<string, (int Indice, double Media, double Desviacion)> numeros = new();
    private readonly Dictionary<string, int> textos = new();   // "clave\tvalor" -> entrada
    private readonly Dictionary<string, int> acciones = new();
    private readonly Dictionary<string, List<(int Valor, int Veces)>> cantidades = new();
    private readonly List<Capa> capas = new();

    private int Entradas => numeros.Count + textos.Count;

    // Probabilidad de cada candidata, en el mismo orden. null si la red no conoce ninguna.
    public double[] Probabilidades(ObservacionMus obs, List<AccionMus> candidatas)
    {
        float[] x = new float[Entradas];
        EstadoImitacionMus.Describir(obs,
            (clave, valor) =>
            {
                if (numeros.TryGetValue(clave, out (int Indice, double Media, double Desviacion) n))
                    x[n.Indice] = (float)((valor - n.Media) / n.Desviacion);
            },
            (clave, valor) =>
            {
                if (textos.TryGetValue(clave + "\t" + valor, out int i))
                    x[i] = 1f;
            });

        for (int c = 0; c < capas.Count; c++)
        {
            Capa capa = capas[c];
            float[] y = new float[capa.Salidas];

            for (int j = 0; j < capa.Salidas; j++)
            {
                float s = capa.B[j];
                int f = j * capa.Entradas;
                for (int i = 0; i < capa.Entradas; i++)
                    s += capa.W[f + i] * x[i];
                y[j] = c + 1 < capas.Count && s < 0f ? 0f : s;
            }

            x = y;
        }

        double[] p = new double[candidatas.Count];
        double maximo = double.NegativeInfinity, suma = 0;

        for (int k = 0; k < p.Length; k++)
        {
            p[k] = acciones.TryGetValue(EstadoImitacionMus.Nombre(candidatas[k]), out int i) ? x[i] : double.NegativeInfinity;
            maximo = Math.Max(maximo, p[k]);
        }

        if (double.IsNegativeInfinity(maximo))
            return null;

        for (int k = 0; k < p.Length; k++)
            suma += p[k] = Math.Exp(p[k] - maximo);

        for (int k = 0; k < p.Length; k++)
            p[k] /= suma;

        return p;
    }

    // Cuanto envida esa persona dentro del tramo: una de las cantidades que ha usado, sin pasarse del limite.
    public int Cantidad(AccionMus tramo, int maximo, Random azar)
    {
        if (!cantidades.TryGetValue(EstadoImitacionMus.Nombre(tramo), out List<(int Valor, int Veces)> usadas))
            return tramo.Valor;

        int total = 0;
        foreach ((int valor, int veces) in usadas)
            if (valor <= maximo) total += veces;

        if (total == 0)
            return tramo.Valor;

        int r = azar.Next(total);
        foreach ((int valor, int veces) in usadas)
        {
            if (valor > maximo) continue;
            r -= veces;
            if (r < 0) return valor;
        }

        return tramo.Valor;
    }

    public static ModeloImitacionMus Cargar(string texto)
    {
        if (string.IsNullOrEmpty(texto))
            return null;

        CultureInfo c = CultureInfo.InvariantCulture;
        ModeloImitacionMus m = new();
        bool versionBuena = false;

        float[] Floats(string linea, int n)
        {
            string[] t = linea.Split(' ');
            if (t.Length != n) throw new FormatException("Se esperaban " + n + " pesos y hay " + t.Length);
            return Array.ConvertAll(t, s => float.Parse(s, c));
        }

        foreach (string cruda in texto.Split('\n'))
        {
            string linea = cruda.TrimEnd('\r');
            if (linea.Length == 0 || linea[0] == '#')
                continue;

            string[] p = linea.Split('\t');

            switch (p[0])
            {
                case "imitador": versionBuena = int.Parse(p[1], c) == Version; break;
                case "jugador": m.Jugador = p[1]; break;
                case "numero": m.numeros.Add(p[1], (m.Entradas, double.Parse(p[2], c), double.Parse(p[3], c))); break;
                case "texto": m.textos.Add(p[1] + "\t" + p[2], m.Entradas); break;
                case "accion": m.acciones.Add(p[1], m.acciones.Count); break;
                case "cantidad":
                    if (!m.cantidades.TryGetValue(p[1], out List<(int, int)> l))
                        m.cantidades[p[1]] = l = new();
                    l.Add((int.Parse(p[2], c), int.Parse(p[3], c)));
                    break;
                case "capa":
                    int entradas = int.Parse(p[1], c), salidas = int.Parse(p[2], c);
                    m.capas.Add(new Capa { Entradas = entradas, Salidas = salidas, W = Floats(p[3], entradas * salidas), B = Floats(p[4], salidas) });
                    break;
                default: throw new FormatException("Linea desconocida en el modelo: " + p[0]);
            }
        }

        bool encaja = versionBuena && m.capas.Count > 0 && m.capas[0].Entradas == m.Entradas &&
                      m.capas[m.capas.Count - 1].Salidas == m.acciones.Count;
        for (int i = 1; encaja && i < m.capas.Count; i++)
            encaja = m.capas[i].Entradas == m.capas[i - 1].Salidas;

        return encaja ? m : null;
    }
}

public class BotImitadorMus : IBotMus
{
    private readonly ModeloImitacionMus modelo;
    private readonly BotProbabilistaMus respaldo;   // descartes, senas y mañas: no se han aprendido

    public string Nombre { get; }

    // Para las comprobaciones: lo que ve, las jugadas y sus probabilidades en cada decision tomada con la red.
    public Action<ObservacionMus, List<AccionMus>, double[]> AlDecidir;

    public BotImitadorMus(string nombre, ModeloImitacionMus modelo, ParametrosProbabilistaMus respaldo = null)
    {
        Nombre = nombre;
        this.modelo = modelo;
        this.respaldo = new BotProbabilistaMus(nombre + "_respaldo", respaldo);
    }

    public IEnumerable<TipoSenalMus> ElegirSenales(ObservacionMus obs, Random azar) => respaldo.ElegirSenales(obs, azar);

    public AccionMus Decidir(ObservacionMus obs, IReadOnlyList<AccionMus> legales, Random azar)
    {
        if (legales.Count == 1)
            return legales[0];

        if (obs.Manas != null || (obs.Fase != FaseMus.Mus && !PartidaMus.EsLance(obs.Fase)))
            return respaldo.Decidir(obs, legales, azar);

        List<AccionMus> candidatas = EstadoImitacionMus.Candidatas(obs, legales);
        double[] p = modelo.Probabilidades(obs, candidatas);

        if (p == null)
            return respaldo.Decidir(obs, legales, azar);

        AlDecidir?.Invoke(obs, candidatas, p);

        double r = azar.NextDouble();
        int k = 0;
        while (k < p.Length - 1 && (r -= p[k]) >= 0) k++;

        AccionMus a = candidatas[k];
        bool envite = a.Tipo == TipoAccionMus.Envidar || a.Tipo == TipoAccionMus.Reenvidar;
        return envite ? new AccionMus(a.Tipo, modelo.Cantidad(a, EstadoImitacionMus.MaximoEnvite(obs, a.Tipo), azar)) : a;
    }
}
