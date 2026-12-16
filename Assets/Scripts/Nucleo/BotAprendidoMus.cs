using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Bot que ha aprendido de la base de datos de partidas (Entrenamiento/BaseDatos).
//
// Para cada decision, una red neuronal pequena estima cuantos tantos va a sacar su pareja en la mano
// (ganados menos perdidos) si hace cada una de las jugadas posibles, y elige la que mas da.
// La red se entrena con el simulador:  dotnet run -c Release -- aprender
// y se guarda en Assets/Resources/Bots/BotAprendidoMus.txt.
//
// Todo lo que ve la red sale de EstadoAprendidoMus, que se guarda tal cual en el registro de partidas
// ("estado" en cada linea), asi el entrenamiento y el juego usan exactamente los mismos datos.

// Lo que sabe el jugador al decidir, en numeros sencillos.
public class EstadoAprendidoMus
{
    public const int Version = 1;

    public int Fase;                  // FaseMus
    public int Posicion;              // 0 = mano ... 3 = postre
    public int[] Cartas = new int[4];
    public int PuntosPropios, PuntosRivales, Limite = 40;
    public int EstadoEnvite;          // MotorEnvitesMus.EstadoEnvite
    public int TantosApostados;
    public int EnvidaPropia = -1;     // -1 nadie, 0 rivales, 1 su pareja
    public bool MusCorrido;
    public int RondaMus;
    public int CompaneroPares = -1, CompaneroJuego = -1;   // -1 aun no se sabe, 0 no tiene, 1 tiene
    public int RivalesPares = -1, RivalesJuego = -1;       // -1 aun no se sabe, 0 ninguno, 1 alguno
    public float SenasCompanero;      // lo que dicen las senas del companero para este lance (0..1)
    public float SenasMus;            // lo que dicen las senas del companero para el mus (0..1)

    public static EstadoAprendidoMus DesdeObservacion(ObservacionMus obs)
    {
        EstadoAprendidoMus e = new()
        {
            Fase = (int)obs.Fase,
            Posicion = obs.PosicionRespectoMano,
            PuntosPropios = obs.PuntosPropios,
            PuntosRivales = obs.PuntosRivales,
            Limite = obs.Limite > 0 ? obs.Limite : 40,
            EstadoEnvite = (int)obs.EstadoEnvite,
            TantosApostados = obs.TantosApostados,
            EnvidaPropia = obs.ParejaEnvidante < 0 ? -1 : obs.ParejaEnvidante == obs.Pareja ? 1 : 0,
            MusCorrido = obs.MusCorrido,
            RondaMus = obs.RondaMus,
            SenasCompanero = BotReglasMus.EstimacionCompanero(obs, true),
            SenasMus = BotReglasMus.FuerzaMusCompanero(obs)
        };

        for (int i = 0; i < 4; i++)
            e.Cartas[i] = obs.Cartas[i];

        foreach (EventoMus ev in obs.HistorialMano)
        {
            if (ev.Tipo != TipoEventoMus.Declaracion || (ev.Fase != FaseMus.Pares && ev.Fase != FaseMus.JuegoPunto))
                continue;

            bool pares = ev.Fase == FaseMus.Pares;
            int tiene = ev.Dato == 1 ? 1 : 0;

            if (ev.Jugador == obs.Companero)
            {
                if (pares) e.CompaneroPares = tiene; else e.CompaneroJuego = tiene;
            }
            else if (ev.Jugador % 2 != obs.Pareja)
            {
                if (pares) e.RivalesPares = Math.Max(e.RivalesPares, tiene); else e.RivalesJuego = Math.Max(e.RivalesJuego, tiene);
            }
        }

        return e;
    }

    public string Codificar()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return string.Join(",", Version, Fase, Posicion, Cartas[0], Cartas[1], Cartas[2], Cartas[3],
            PuntosPropios, PuntosRivales, Limite, EstadoEnvite, TantosApostados, EnvidaPropia, MusCorrido ? 1 : 0, RondaMus,
            CompaneroPares, CompaneroJuego, RivalesPares, RivalesJuego,
            SenasCompanero.ToString("0.###", c), SenasMus.ToString("0.###", c));
    }

    public static EstadoAprendidoMus Decodificar(string texto)
    {
        string[] p = texto.Split(',');

        if (p.Length != 21 || p[0] != Version.ToString(CultureInfo.InvariantCulture))
            return null;

        int I(int i) => int.Parse(p[i], CultureInfo.InvariantCulture);

        return new EstadoAprendidoMus
        {
            Fase = I(1), Posicion = I(2), Cartas = new[] { I(3), I(4), I(5), I(6) },
            PuntosPropios = I(7), PuntosRivales = I(8), Limite = I(9), EstadoEnvite = I(10), TantosApostados = I(11),
            EnvidaPropia = I(12), MusCorrido = I(13) == 1, RondaMus = I(14),
            CompaneroPares = I(15), CompaneroJuego = I(16), RivalesPares = I(17), RivalesJuego = I(18),
            SenasCompanero = float.Parse(p[19], CultureInfo.InvariantCulture),
            SenasMus = float.Parse(p[20], CultureInfo.InvariantCulture)
        };
    }
}

// Convierte estado + jugada en los numeros que entran en la red.
public static class CaracteristicasMus
{
    public const int Estado = 64;
    public const int Accion = 22;
    public const int Total = Estado + Accion;

    // Rango 1..8 (as, 4, 5, 6, 7, sota, caballo, rey) -> valor para el juego.
    private static int ValorJuego(int rango) => rango == 1 ? 1 : rango <= 5 ? rango + 2 : 10;

    // Escribe las caracteristicas del estado en x[0..Estado).
    public static void RellenarEstado(EstadoAprendidoMus e, float[] x)
    {
        Array.Clear(x, 0, Total);
        int k = 0;

        // Fase (6)
        if (e.Fase >= 0 && e.Fase < 6) x[k + e.Fase] = 1f;
        k += 6;

        // Posicion (4)
        x[k + Math.Max(0, Math.Min(3, e.Posicion))] = 1f;
        k += 4;

        // Probabilidad de ganar cada lance con esta mano (7)
        for (int l = 0; l < TablasProbabilidadMus.Lances; l++)
            x[k + l] = TablasProbabilidadMus.Probabilidad(e.Cartas, e.Posicion, l);
        k += TablasProbabilidadMus.Lances;

        // La mano: rangos ordenados, pares, juego (4 + 16)
        int[] r = new int[4];
        for (int i = 0; i < 4; i++) r[i] = CartasMus.Rango(e.Cartas[i]);
        Array.Sort(r);
        for (int i = 0; i < 4; i++) x[k + i] = r[i] / 8f;
        k += 4;
        k = RellenarMano(r, 4, x, k);

        // Marcador (4)
        float lim = Math.Max(1, e.Limite);
        x[k++] = e.PuntosPropios / lim;
        x[k++] = e.PuntosRivales / lim;
        x[k++] = (e.PuntosPropios - e.PuntosRivales) / lim;
        x[k++] = e.PuntosRivales >= lim - 6 ? 1f : 0f;

        // Envite (6 + 2 + 3)
        if (e.EstadoEnvite >= 0 && e.EstadoEnvite < 6) x[k + e.EstadoEnvite] = 1f;
        k += 6;
        x[k++] = (float)Math.Log(1 + Math.Max(0, e.TantosApostados)) / 4f;
        x[k++] = e.TantosApostados / lim;
        x[k + e.EnvidaPropia + 1] = 1f;
        k += 3;

        // Mus (2)
        x[k++] = e.MusCorrido ? 1f : 0f;
        x[k++] = Math.Min(4, e.RondaMus) / 4f;

        // Declaraciones de pares y juego (4 x 2)
        k = Tri(e.CompaneroPares, x, k);
        k = Tri(e.CompaneroJuego, x, k);
        k = Tri(e.RivalesPares, x, k);
        k = Tri(e.RivalesJuego, x, k);

        // Senas del companero (2)
        x[k++] = e.SenasCompanero;
        x[k++] = e.SenasMus;

        if (k != Estado)
            throw new InvalidOperationException("CaracteristicasMus.Estado deberia ser " + k);
    }

    // Pares (4), juego (puntos, tiene, 31, 32, punto) y cuantas figuras/ases (6+2) = 16 si hay 4 cartas.
    private static int RellenarMano(int[] rangos, int n, float[] x, int k)
    {
        int[] cuenta = new int[9];
        int suma = 0, figuras = 0, ases = 0;

        for (int i = 0; i < n; i++)
        {
            if (rangos[i] <= 0) continue;
            cuenta[rangos[i]]++;
            suma += ValorJuego(rangos[i]);
            if (rangos[i] >= 6) figuras++;
            if (rangos[i] == 1) ases++;
        }

        int parejas = 0, trios = 0, cuatro = 0;
        for (int v = 1; v <= 8; v++)
        {
            if (cuenta[v] == 2) parejas++;
            else if (cuenta[v] == 3) trios++;
            else if (cuenta[v] == 4) cuatro++;
        }

        int tipo = cuatro > 0 || parejas == 2 ? 3 : trios > 0 ? 2 : parejas == 1 ? 1 : 0;
        x[k + tipo] = 1f;
        k += 4;

        x[k++] = suma / 40f;
        x[k++] = suma >= 31 ? 1f : 0f;
        x[k++] = suma == 31 ? 1f : 0f;
        x[k++] = suma == 32 ? 1f : 0f;
        x[k++] = suma < 31 ? suma / 30f : 0f;
        x[k++] = figuras / 4f;
        x[k++] = ases / 4f;
        x[k++] = cuenta[8] / 4f;        // reyes
        x[k++] = (cuenta[1] + cuenta[2]) / 4f;   // cartas bajas (as y 4) para la chica
        x[k++] = cuenta[7] / 4f;
        x[k++] = cuenta[6] / 4f;
        x[k++] = n / 4f;
        return k;
    }

    private static int Tri(int valor, float[] x, int k)
    {
        if (valor == 0) x[k] = 1f;
        else if (valor == 1) x[k + 1] = 1f;
        return k + 2;
    }

    public static bool AccionConocida(AccionMus a)
    {
        switch (a.Tipo)
        {
            case TipoAccionMus.Mus:
            case TipoAccionMus.NoHayMus:
            case TipoAccionMus.Descartar:
            case TipoAccionMus.Pasar:
            case TipoAccionMus.Envidar:
            case TipoAccionMus.Reenvidar:
            case TipoAccionMus.Quiero:
            case TipoAccionMus.NoQuiero:
            case TipoAccionMus.Ordago:
            case TipoAccionMus.Pedrete:
                return true;
            default:
                return false;
        }
    }

    // Escribe las caracteristicas de la jugada en x[Estado..Total) (el estado ya debe estar escrito).
    public static void RellenarAccion(EstadoAprendidoMus e, AccionMus a, float[] x)
    {
        Array.Clear(x, Estado, Accion);
        int k = Estado;
        int tipo = (int)a.Tipo;

        // Tipo (10)
        if (tipo >= 0 && tipo < 10) x[k + tipo] = 1f;
        k += 10;

        // Cantidad del envite (2)
        bool envite = a.Tipo == TipoAccionMus.Envidar || a.Tipo == TipoAccionMus.Reenvidar;
        x[k++] = envite ? (float)Math.Log(Math.Max(1, a.Valor)) / 3f : 0f;
        x[k++] = envite ? a.Valor / (float)Math.Max(1, e.Limite) : 0f;

        // Descarte: con que se queda (10)
        if (a.Tipo == TipoAccionMus.Descartar)
        {
            int[] quedan = new int[4];
            int n = 0;

            for (int i = 0; i < 4; i++)
                if ((a.Valor & (1 << i)) == 0)
                    quedan[n++] = CartasMus.Rango(e.Cartas[i]);

            x[k] = (4 - n) / 4f;
            float[] mano = new float[Total];
            RellenarMano(quedan, n, mano, 0);
            // tipo de pares que se queda (4) + suma, figuras, ases, reyes, bajas (5)
            for (int i = 0; i < 4; i++) x[k + 1 + i] = mano[i];
            x[k + 5] = mano[4];
            x[k + 6] = mano[9];
            x[k + 7] = mano[10];
            x[k + 8] = mano[11];
            x[k + 9] = mano[12];
        }

        k += 10;

        if (k != Total)
            throw new InvalidOperationException("CaracteristicasMus.Accion deberia ser " + (k - Estado));
    }
}

// Red neuronal pequena (entradas -> oculta -> oculta -> 1) con ReLU. Solo hace la pasada hacia delante;
// el entrenamiento esta en Herramientas/SimuladorMus.
public class RedMus
{
    public readonly int Entradas, Oculta;
    public readonly float[] W1, B1, W2, B2, W3;
    public float B3;
    public float Escala = 10f;   // la red predice tantos / Escala
    // Cantidades de envite que salen a menudo en la base de datos: la red solo sabe valorar esas.
    public int[] CantidadesEnvidar = { 2 };
    public int[] CantidadesReenvidar = { 2 };

    public RedMus(int entradas, int oculta)
    {
        Entradas = entradas;
        Oculta = oculta;
        W1 = new float[oculta * entradas];
        B1 = new float[oculta];
        W2 = new float[oculta * oculta];
        B2 = new float[oculta];
        W3 = new float[oculta];
    }

    public void Iniciar(Random azar)
    {
        void Rellenar(float[] w, int fanIn)
        {
            double s = Math.Sqrt(2.0 / fanIn);
            for (int i = 0; i < w.Length; i++)
            {
                double u1 = 1.0 - azar.NextDouble(), u2 = azar.NextDouble();
                w[i] = (float)(s * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2));
            }
        }

        Rellenar(W1, Entradas);
        Rellenar(W2, Oculta);
        Rellenar(W3, Oculta);
        for (int i = 0; i < W3.Length; i++) W3[i] *= 0.1f;
    }

    // Devuelve la prediccion en tantos. h1 y h2 (tamano Oculta) guardan las activaciones.
    public float Evaluar(float[] x, float[] h1, float[] h2)
    {
        for (int j = 0; j < Oculta; j++)
        {
            float s = B1[j];
            int f = j * Entradas;
            for (int i = 0; i < Entradas; i++)
                s += W1[f + i] * x[i];
            h1[j] = s > 0f ? s : 0f;
        }

        for (int j = 0; j < Oculta; j++)
        {
            float s = B2[j];
            int f = j * Oculta;
            for (int i = 0; i < Oculta; i++)
                s += W2[f + i] * h1[i];
            h2[j] = s > 0f ? s : 0f;
        }

        float y = B3;
        for (int i = 0; i < Oculta; i++)
            y += W3[i] * h2[i];

        return y * Escala;
    }

    public string Guardar(string comentario)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder sb = new();
        sb.Append("# Bot aprendido de Mus TINKO. ").Append(comentario.Replace('\n', ' ')).Append('\n');
        sb.Append("red ").Append(EstadoAprendidoMus.Version).Append(' ').Append(Entradas).Append(' ').Append(Oculta)
          .Append(' ').Append(Escala.ToString("R", c)).Append('\n');

        void Linea(float[] v)
        {
            for (int i = 0; i < v.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(v[i].ToString("R", c));
            }
            sb.Append('\n');
        }

        Linea(W1); Linea(B1); Linea(W2); Linea(B2); Linea(W3);
        sb.Append(B3.ToString("R", c)).Append('\n');
        sb.Append("envidar ").Append(string.Join(" ", CantidadesEnvidar)).Append('\n');
        sb.Append("reenvidar ").Append(string.Join(" ", CantidadesReenvidar)).Append('\n');
        return sb.ToString();
    }

    public static RedMus Cargar(string texto)
    {
        if (string.IsNullOrEmpty(texto))
            return null;

        List<string> lineas = new();
        foreach (string l in texto.Split('\n'))
        {
            string t = l.Trim();
            if (t.Length > 0 && t[0] != '#')
                lineas.Add(t);
        }

        if (lineas.Count != 9)
            return null;

        string[] cab = lineas[0].Split(' ');
        CultureInfo c = CultureInfo.InvariantCulture;

        if (cab.Length != 5 || cab[0] != "red" || int.Parse(cab[1], c) != EstadoAprendidoMus.Version)
            return null;

        RedMus red = new(int.Parse(cab[2], c), int.Parse(cab[3], c)) { Escala = float.Parse(cab[4], c) };

        if (red.Entradas != CaracteristicasMus.Total)
            return null;

        bool Leer(string linea, float[] destino)
        {
            string[] p = linea.Split(' ');
            if (p.Length != destino.Length) return false;
            for (int i = 0; i < p.Length; i++) destino[i] = float.Parse(p[i], c);
            return true;
        }

        if (!Leer(lineas[1], red.W1) || !Leer(lineas[2], red.B1) || !Leer(lineas[3], red.W2) ||
            !Leer(lineas[4], red.B2) || !Leer(lineas[5], red.W3))
            return null;

        red.B3 = float.Parse(lineas[6], c);
        red.CantidadesEnvidar = Cantidades(lineas[7], "envidar");
        red.CantidadesReenvidar = Cantidades(lineas[8], "reenvidar");
        return red.CantidadesEnvidar == null || red.CantidadesReenvidar == null ? null : red;
    }

    private static int[] Cantidades(string linea, string nombre)
    {
        string[] p = linea.Split(' ');
        if (p.Length < 2 || p[0] != nombre)
            return null;

        int[] v = new int[p.Length - 1];
        for (int i = 1; i < p.Length; i++)
            v[i - 1] = int.Parse(p[i], CultureInfo.InvariantCulture);
        return v;
    }
}

// Lo que tiene que valer la mano (probabilidad de ganar el lance contra cartas al azar) para cada locura.
// "Apurado" es cuando los rivales estan a punto de ganar y van por delante.
// Quien echa un ordago no lleva cartas al azar sino una mano muy buena, asi que para quererlo hace falta mucho
// mas que una mano normal tirando a buena: con el 75 % que se pedia antes se queria con dos reyes y dos ases.
// Tampoco se puede pedir el 100 %: alguien que echara ordagos de farol se llevaria siempre el lance.
// Los valores se han elegido con el simulador:  dotnet run -c Release -- ordagos
public class FrenoOrdagosMus
{
    public float Echar = 0.97f, EcharApurado = 0.80f;
    public float Querer = 0.92f, QuererApurado = 0.80f;
    public float QuererEnorme = 0.85f, QuererEnormeApurado = 0.70f;   // envites de 10 tantos o mas
}

public class BotAprendidoMus : IBotMus
{
    private readonly RedMus red;
    private readonly BotProbabilistaMus respaldo;   // senas, mañas y jugadas que la red no conoce
    private readonly float exploracion;
    private readonly float[] x = new float[CaracteristicasMus.Total];
    private readonly float[] h1, h2;

    public string Nombre { get; }

    // Se puede cambiar para probar otros valores en el simulador.
    public FrenoOrdagosMus Freno { get; set; } = new();

    // exploracion: probabilidad de hacer una jugada al azar (solo para generar partidas de entrenamiento).
    public BotAprendidoMus(string nombre, RedMus red, ParametrosProbabilistaMus respaldo = null, float exploracion = 0f)
    {
        Nombre = nombre;
        this.red = red;
        this.respaldo = new BotProbabilistaMus(nombre + "_respaldo", respaldo);
        this.exploracion = exploracion;
        h1 = new float[red.Oculta];
        h2 = new float[red.Oculta];
    }

    public IEnumerable<TipoSenalMus> ElegirSenales(ObservacionMus obs, Random azar) => respaldo.ElegirSenales(obs, azar);

    public AccionMus Decidir(ObservacionMus obs, IReadOnlyList<AccionMus> legales, Random azar)
    {
        // El mus lo decide el respaldo con la regla de persona: la red aprendio a cortarlo casi siempre.
        if (obs.Manas != null || (int)obs.Fase >= 6 || obs.Fase == FaseMus.Mus)
            return respaldo.Decidir(obs, legales, azar);

        List<AccionMus> candidatas = Candidatas(obs, legales);
        FrenarLocuras(obs, candidatas);

        if (candidatas.Count == 0)
            return respaldo.Decidir(obs, legales, azar);

        if (exploracion > 0f && azar.NextDouble() < exploracion)
            return candidatas[azar.Next(candidatas.Count)];

        EstadoAprendidoMus e = EstadoAprendidoMus.DesdeObservacion(obs);
        CaracteristicasMus.RellenarEstado(e, x);

        AccionMus mejor = candidatas[0];
        float mejorValor = float.NegativeInfinity;

        foreach (AccionMus a in candidatas)
        {
            CaracteristicasMus.RellenarAccion(e, a, x);
            float v = red.Evaluar(x, h1, h2);

            if (v > mejorValor)
            {
                mejorValor = v;
                mejor = a;
            }
        }

        return mejor;
    }

    // FRENO DE SENTIDO COMUN: la red aprendio jugando contra otros bots y a veces echa ordagos (o quiere
    // ordagos y envites enormes) sin llevar casi nada, porque a esos bots les funcionaba. Contra personas
    // queda fatal, asi que esas jugadas solo se permiten si la mano (con lo que dice el companero) lo vale.
    // Si los rivales estan a punto de ganar, se arriesga mas.
    private const float MinimoEnviteGrande = 0.62f;
    private const int EnviteGrande = 6;
    private const int EnviteEnorme = 10;

    private void FrenarLocuras(ObservacionMus obs, List<AccionMus> c)
    {
        if (obs.Fase != FaseMus.Grande && obs.Fase != FaseMus.Chica && obs.Fase != FaseMus.Pares && obs.Fase != FaseMus.JuegoPunto)
            return;

        float prob = respaldo.FuerzaLance(obs);
        bool apurado = obs.PuntosRivales >= obs.Limite - 6 && obs.PuntosPropios < obs.PuntosRivales;
        bool ordagoPendiente = obs.EstadoEnvite == MotorEnvitesMus.EstadoEnvite.OrdagoPendiente;
        bool hayAlternativa = c.Exists(a => a.Tipo == TipoAccionMus.Pasar || a.Tipo == TipoAccionMus.NoQuiero || a.Tipo == TipoAccionMus.Quiero);

        if (!hayAlternativa)
            return;

        float minimoEchar = apurado ? Freno.EcharApurado : Freno.Echar;
        float minimoQuerer = ordagoPendiente ? (apurado ? Freno.QuererApurado : Freno.Querer)
            : obs.TantosApostados >= EnviteEnorme ? (apurado ? Freno.QuererEnormeApurado : Freno.QuererEnorme) : 0f;

        c.RemoveAll(a =>
            (a.Tipo == TipoAccionMus.Ordago && prob < minimoEchar) ||
            (a.Tipo == TipoAccionMus.Quiero && prob < minimoQuerer) ||
            (!apurado && (a.Tipo == TipoAccionMus.Envidar || a.Tipo == TipoAccionMus.Reenvidar) && a.Valor >= EnviteGrande &&
             prob < MinimoEnviteGrande));
    }

    private List<AccionMus> Candidatas(ObservacionMus obs, IReadOnlyList<AccionMus> legales)
    {
        List<AccionMus> c = new();
        int limite = obs.Limite > 0 ? obs.Limite : 40;

        foreach (AccionMus a in legales)
        {
            if (!CaracteristicasMus.AccionConocida(a))
                continue;

            if (a.Tipo == TipoAccionMus.Envidar)
            {
                foreach (int n in red.CantidadesEnvidar)
                    if (n <= Math.Max(2, limite - 1))
                        c.Add(AccionMus.Envidar(n));
            }
            else if (a.Tipo == TipoAccionMus.Reenvidar)
            {
                int maximo = limite - 1 - obs.TantosApostados;
                foreach (int n in red.CantidadesReenvidar)
                    if (n <= maximo)
                        c.Add(AccionMus.Reenvidar(n));
                if (c.Count == 0 || c[c.Count - 1].Tipo != TipoAccionMus.Reenvidar)
                    c.Add(a);
            }
            else
            {
                c.Add(a);
            }
        }

        return c;
    }
}
