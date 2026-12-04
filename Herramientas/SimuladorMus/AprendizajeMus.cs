using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

// Entrena BotAprendidoMus con la base de datos (Entrenamiento/BaseDatos/*.jsonl.gz).
//
// Cada decision guardada es un ejemplo: "en este estado hice esta jugada y, al acabar la mano, mi pareja
// tenia mas (o menos) opciones de ganar la partida". Las opciones de ganar con cada marcador se sacan de
// la propia base de datos; ganar o perder la partida en la mano (p. ej. un ordago) cuenta como el 100 %.
// La red aprende a predecir ese cambio para cualquier estado y jugada; el bot elige la jugada que mas suma.
// Se mide en "tantos equivalentes": 20 = pasar de 50 % a 100 % de opciones de ganar.
public static class AprendizajeMus
{
    // Ejemplo compacto (unos 32 bytes) para poder cargar millones en memoria.
    private struct Muestra
    {
        public byte Fase, Posicion, C0, C1, C2, C3, PuntosPropios, PuntosRivales, Limite, EstadoEnvite, Tantos, RondaMus;
        public sbyte EnvidaPropia, CompaneroPares, CompaneroJuego, RivalesPares, RivalesJuego;
        public bool MusCorrido;
        public byte SenasCompanero, SenasMus;   // x 250
        public byte Tipo, Valor;
        public float Objetivo;                  // cambio en las opciones de ganar (x Equivalencia)
        public bool Validacion;
        public byte DespuesPropios, DespuesRivales;
        public sbyte GanaEnMano, Resultado;
    }

    private const float Equivalencia = 20f;
    private const int Casillas = 41;

    // Opciones de ganar (de -1 a 1) segun el marcador, llevado a partidas a 40.
    private static float[] tablaVictoria;

    private static int Casilla(int puntos, int limite) => Math.Max(0, Math.Min(Casillas - 1, (int)Math.Round(puntos * 40.0 / Math.Max(1, limite))));

    private static float Victoria(int propios, int rivales, int limite) =>
        tablaVictoria[Casilla(propios, limite) * Casillas + Casilla(rivales, limite)];

    private static void CalcularObjetivos(Muestra[] datos)
    {
        double[] suma = new double[Casillas * Casillas];
        int[] n = new int[Casillas * Casillas];

        foreach (Muestra m in datos)
        {
            int c = Casilla(m.PuntosPropios, m.Limite) * Casillas + Casilla(m.PuntosRivales, m.Limite);
            suma[c] += m.Resultado;
            n[c]++;
        }

        tablaVictoria = new float[Casillas * Casillas];
        for (int a = 0; a < Casillas; a++)
            for (int b = 0; b < Casillas; b++)
            {
                int c = a * Casillas + b;
                double previo = Math.Tanh((a - b) / 15.0);   // si hay pocos datos de ese marcador
                tablaVictoria[c] = (float)((suma[c] + 50 * previo) / (n[c] + 50));
            }

        for (int i = 0; i < datos.Length; i++)
        {
            ref Muestra m = ref datos[i];
            float antes = Victoria(m.PuntosPropios, m.PuntosRivales, m.Limite);
            float despues = m.GanaEnMano != 0 ? m.GanaEnMano : Victoria(m.DespuesPropios, m.DespuesRivales, m.Limite);
            m.Objetivo = Equivalencia * (despues - antes);
        }

        Console.WriteLine($"Opciones de ganar segun el marcador: 0-0 {Pct(0, 0)}, 20-10 {Pct(20, 10)}, 10-20 {Pct(10, 20)}, 35-30 {Pct(35, 30)}, 30-35 {Pct(30, 35)}");
    }

    // Las cantidades que salen en al menos el 2 % de esos envites (si no, la red no sabe lo que valen).
    private static int[] CantidadesFrecuentes(Muestra[] datos, TipoAccionMus tipo)
    {
        Dictionary<int, int> cuenta = new();
        int total = 0;

        foreach (Muestra m in datos)
            if (m.Tipo == (byte)tipo)
            {
                cuenta[m.Valor] = cuenta.GetValueOrDefault(m.Valor) + 1;
                total++;
            }

        int[] v = cuenta.Where(kv => kv.Value >= 0.02 * total).Select(kv => kv.Key).OrderBy(x => x).ToArray();
        return v.Length > 0 ? v : new[] { 2 };
    }

    private static string Pct(int a, int b) => ((Victoria(a, b, 40) + 1) * 50).ToString("0", CultureInfo.InvariantCulture) + "%";

    // Devuelve la red entrenada (o null si no hay datos). No la guarda.
    public static RedMus Aprender(string carpeta, int epocas, int maxMuestras, int oculta)
    {
        Stopwatch reloj = Stopwatch.StartNew();
        string[] archivos = Directory.Exists(carpeta) ? Directory.GetFiles(carpeta, "lote_*.jsonl.gz").OrderBy(f => f).ToArray() : Array.Empty<string>();

        if (archivos.Length == 0)
        {
            Console.WriteLine("No hay partidas en " + Path.GetFullPath(carpeta) + ". Genera primero:  dotnet run -c Release -- basedatos 200000");
            return null;
        }

        // Si hay mas datos de los que caben, se usan los lotes mas nuevos (los que tienen bots mejores).
        Muestra[] datos = Cargar(archivos.Reverse().ToArray(), maxMuestras, out int sinEstado);
        Console.WriteLine($"Ejemplos: {datos.Length:N0} de {archivos.Length} lotes ({reloj.Elapsed.TotalSeconds:0} s)" +
                          (sinEstado > 0 ? $", {sinEstado:N0} lineas antiguas sin los datos nuevos ignoradas" : ""));

        if (datos.Length < 10000)
        {
            Console.WriteLine("Muy pocos ejemplos para entrenar.");
            return null;
        }

        CalcularObjetivos(datos);
        int[] entreno = Enumerable.Range(0, datos.Length).Where(i => !datos[i].Validacion).ToArray();
        int[] validacion = Enumerable.Range(0, datos.Length).Where(i => datos[i].Validacion).ToArray();

        RedMus red = new(CaracteristicasMus.Total, oculta);
        red.Iniciar(new Random(12345));
        Entrenador ent = new(red);

        double media = entreno.Average(i => (double)datos[i].Objetivo);
        double varianza = entreno.Average(i => Math.Pow(datos[i].Objetivo - media, 2));
        Console.WriteLine($"Objetivo: media {media:0.00}, error si siempre dijera la media {varianza:0.00}");

        Random azar = new(777);
        int lote = 512;
        float tasaInicial = 0.001f;
        long pasos = (long)epocas * (entreno.Length / lote);
        long paso = 0;

        for (int ep = 1; ep <= epocas; ep++)
        {
            Barajar(entreno, azar);
            double perdida = 0;
            int vistos = 0;

            for (int inicio = 0; inicio + lote <= entreno.Length; inicio += lote)
            {
                float tasa = tasaInicial * (float)(0.1 + 0.9 * 0.5 * (1 + Math.Cos(Math.PI * paso / Math.Max(1, pasos))));
                perdida += ent.Paso(datos, entreno, inicio, lote, tasa);
                vistos += lote;
                paso++;
            }

            double val = Error(red, datos, validacion);
            Console.WriteLine($"  epoca {ep}/{epocas}: error entreno {perdida / vistos:0.00}, validacion {val:0.00} ({reloj.Elapsed.TotalMinutes:0.0} min)");
        }

        red.CantidadesEnvidar = CantidadesFrecuentes(datos, TipoAccionMus.Envidar);
        red.CantidadesReenvidar = CantidadesFrecuentes(datos, TipoAccionMus.Reenvidar);
        Console.WriteLine("Cantidades de envite que usara: envidar " + string.Join(" ", red.CantidadesEnvidar) +
                          ", reenvidar " + string.Join(" ", red.CantidadesReenvidar));

        Ejemplos = datos.Length;
        return red;
    }

    public static int Ejemplos { get; private set; }

    // Juega la red contra cada rival y devuelve el % medio de victorias.
    public static double Evaluar(string nombre, RedMus red, int partidas, Func<IBotMus>[] rivales)
    {
        Console.WriteLine();
        Console.WriteLine($"== {nombre} contra los demas ({partidas} partidas cada uno) ==");
        ComparacionBotsMus[] r = new ComparacionBotsMus[rivales.Length];
        Parallel.For(0, rivales.Length, i =>
            r[i] = ComparacionBotsMus.Comparar(() => new BotAprendidoMus(nombre, red), rivales[i], partidas, 424242 + i * 1000003));

        foreach (ComparacionBotsMus c in r)
            Console.WriteLine(c);

        double media = r.Average(c => c.TasaA) * 100;
        Console.WriteLine($"Media: {media:0.0}% de victorias");
        return media;
    }

    // ------------------------------------------------------------ carga

    private static Muestra[] Cargar(string[] archivos, int maxMuestras, out int sinEstado)
    {
        List<Muestra> todas = new();
        int ignoradas = 0;
        int siguiente = 0;
        object cerrojo = new();
        int hilos = Math.Max(1, Environment.ProcessorCount);

        // Se leen varios lotes a la vez hasta tener bastantes ejemplos.
        while (siguiente < archivos.Length && todas.Count < maxMuestras)
        {
            string[] tanda = archivos.Skip(siguiente).Take(hilos).ToArray();
            siguiente += tanda.Length;
            List<Muestra>[] partes = new List<Muestra>[tanda.Length];

            Parallel.For(0, tanda.Length, k =>
            {
                partes[k] = LeerLote(tanda[k], out int ign);
                Interlocked.Add(ref ignoradas, ign);
            });

            lock (cerrojo)
                foreach (List<Muestra> p in partes)
                    todas.AddRange(p);
        }

        sinEstado = ignoradas;
        if (todas.Count > maxMuestras)
            todas.RemoveRange(maxMuestras, todas.Count - maxMuestras);
        return todas.ToArray();
    }

    private static List<Muestra> LeerLote(string archivo, out int sinEstado)
    {
        List<Muestra> lista = new();
        sinEstado = 0;
        using StreamReader r = new(new GZipStream(File.OpenRead(archivo), CompressionMode.Decompress));
        string linea;

        while ((linea = r.ReadLine()) != null)
        {
            using JsonDocument doc = JsonDocument.Parse(linea);
            JsonElement j = doc.RootElement;

            if (j.TryGetProperty("tipo", out JsonElement t) && t.GetString() != "decision")
                continue;

            if (!j.TryGetProperty("estado", out JsonElement est) || !j.TryGetProperty("puntosDespuesPropios", out JsonElement dp))
            {
                sinEstado++;
                continue;
            }

            EstadoAprendidoMus e = EstadoAprendidoMus.Decodificar(est.GetString());
            if (e == null || e.Fase > 5)
            {
                sinEstado++;
                continue;
            }

            if (!Enum.TryParse(j.GetProperty("accionTipo").GetString(), out TipoAccionMus tipo) ||
                !CaracteristicasMus.AccionConocida(new AccionMus(tipo)))
                continue;

            // En las partidas online la mano que no llego a acabar no vale.
            if (j.TryGetProperty("manoTerminada", out JsonElement mt) && mt.ValueKind == JsonValueKind.False)
                continue;

            lista.Add(new Muestra
            {
                Fase = (byte)e.Fase, Posicion = (byte)e.Posicion,
                C0 = (byte)e.Cartas[0], C1 = (byte)e.Cartas[1], C2 = (byte)e.Cartas[2], C3 = (byte)e.Cartas[3],
                PuntosPropios = (byte)e.PuntosPropios, PuntosRivales = (byte)e.PuntosRivales, Limite = (byte)e.Limite,
                EstadoEnvite = (byte)e.EstadoEnvite, Tantos = (byte)Math.Min(255, e.TantosApostados), RondaMus = (byte)e.RondaMus,
                EnvidaPropia = (sbyte)e.EnvidaPropia, CompaneroPares = (sbyte)e.CompaneroPares, CompaneroJuego = (sbyte)e.CompaneroJuego,
                RivalesPares = (sbyte)e.RivalesPares, RivalesJuego = (sbyte)e.RivalesJuego, MusCorrido = e.MusCorrido,
                SenasCompanero = (byte)Math.Round(e.SenasCompanero * 250), SenasMus = (byte)Math.Round(e.SenasMus * 250),
                Tipo = (byte)tipo, Valor = (byte)Math.Min(255, j.GetProperty("accionValor").GetInt32()),
                DespuesPropios = (byte)Math.Min(255, dp.GetInt32()),
                DespuesRivales = (byte)Math.Min(255, j.GetProperty("puntosDespuesRivales").GetInt32()),
                GanaEnMano = (sbyte)j.GetProperty("ganaPartidaEnMano").GetInt32(),
                Resultado = (sbyte)j.GetProperty("resultadoPartida").GetInt32(),
                Validacion = j.GetProperty("partida").GetInt32() % 20 == 0
            });
        }

        return lista;
    }

    private static void AEstado(in Muestra m, EstadoAprendidoMus e)
    {
        e.Fase = m.Fase; e.Posicion = m.Posicion;
        e.Cartas[0] = m.C0; e.Cartas[1] = m.C1; e.Cartas[2] = m.C2; e.Cartas[3] = m.C3;
        e.PuntosPropios = m.PuntosPropios; e.PuntosRivales = m.PuntosRivales; e.Limite = m.Limite;
        e.EstadoEnvite = m.EstadoEnvite; e.TantosApostados = m.Tantos; e.RondaMus = m.RondaMus;
        e.EnvidaPropia = m.EnvidaPropia; e.CompaneroPares = m.CompaneroPares; e.CompaneroJuego = m.CompaneroJuego;
        e.RivalesPares = m.RivalesPares; e.RivalesJuego = m.RivalesJuego; e.MusCorrido = m.MusCorrido;
        e.SenasCompanero = m.SenasCompanero / 250f; e.SenasMus = m.SenasMus / 250f;
    }

    private static void Caracteristicas(in Muestra m, EstadoAprendidoMus e, float[] x)
    {
        AEstado(m, e);
        CaracteristicasMus.RellenarEstado(e, x);
        CaracteristicasMus.RellenarAccion(e, new AccionMus((TipoAccionMus)m.Tipo, m.Valor), x);
    }

    private static double Error(RedMus red, Muestra[] datos, int[] indices)
    {
        int hilos = Environment.ProcessorCount;
        double[] sumas = new double[hilos];

        Parallel.For(0, hilos, h =>
        {
            EstadoAprendidoMus e = new();
            float[] x = new float[CaracteristicasMus.Total], h1 = new float[red.Oculta], h2 = new float[red.Oculta];
            double s = 0;

            for (int k = h; k < indices.Length; k += hilos)
            {
                Caracteristicas(datos[indices[k]], e, x);
                double d = red.Evaluar(x, h1, h2) - datos[indices[k]].Objetivo;
                s += d * d;
            }

            sumas[h] = s;
        });

        return sumas.Sum() / Math.Max(1, indices.Length);
    }

    private static void Barajar(int[] v, Random azar)
    {
        for (int i = v.Length - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            (v[i], v[j]) = (v[j], v[i]);
        }
    }

    // ------------------------------------------------------------ descenso de gradiente (Adam)

    private class Entrenador
    {
        private readonly RedMus red;
        private readonly float[][] parametros;
        private readonly float[][] m, v;
        private readonly Hilo[] hilos;
        private int t;

        private class Hilo
        {
            public float[][] G;
            public float[] X, H1, H2, D1, D2;
            public EstadoAprendidoMus E = new();
            public double Perdida;
        }

        public Entrenador(RedMus red)
        {
            this.red = red;
            parametros = new[] { red.W1, red.B1, red.W2, red.B2, red.W3, new float[1] };
            parametros[5][0] = red.B3;
            m = parametros.Select(p => new float[p.Length]).ToArray();
            v = parametros.Select(p => new float[p.Length]).ToArray();
            hilos = Enumerable.Range(0, Environment.ProcessorCount).Select(_ => new Hilo
            {
                G = parametros.Select(p => new float[p.Length]).ToArray(),
                X = new float[CaracteristicasMus.Total],
                H1 = new float[red.Oculta], H2 = new float[red.Oculta],
                D1 = new float[red.Oculta], D2 = new float[red.Oculta]
            }).ToArray();
        }

        public double Paso(Muestra[] datos, int[] indices, int inicio, int lote, float tasa)
        {
            red.B3 = parametros[5][0];
            int nh = hilos.Length;

            Parallel.For(0, nh, h =>
            {
                Hilo th = hilos[h];
                foreach (float[] g in th.G) Array.Clear(g, 0, g.Length);
                th.Perdida = 0;

                for (int k = inicio + h; k < inicio + lote; k += nh)
                    Retropropagar(datos[indices[k]], th);
            });

            t++;
            const float b1 = 0.9f, b2 = 0.999f, eps = 1e-8f;
            float c1 = 1f - (float)Math.Pow(b1, t), c2 = 1f - (float)Math.Pow(b2, t);
            double perdida = 0;

            foreach (Hilo th in hilos)
                perdida += th.Perdida;

            for (int p = 0; p < parametros.Length; p++)
            {
                float[] w = parametros[p], mp = m[p], vp = v[p];

                for (int i = 0; i < w.Length; i++)
                {
                    float g = 0f;
                    foreach (Hilo th in hilos) g += th.G[p][i];
                    g /= lote;
                    mp[i] = b1 * mp[i] + (1 - b1) * g;
                    vp[i] = b2 * vp[i] + (1 - b2) * g * g;
                    w[i] -= tasa * (mp[i] / c1) / ((float)Math.Sqrt(vp[i] / c2) + eps);
                }
            }

            red.B3 = parametros[5][0];
            return perdida;
        }

        private void Retropropagar(in Muestra mu, Hilo th)
        {
            Caracteristicas(mu, th.E, th.X);
            int n = red.Entradas, o = red.Oculta;
            float[] x = th.X, h1 = th.H1, h2 = th.H2, d1 = th.D1, d2 = th.D2;

            float y = red.Evaluar(x, h1, h2) / red.Escala;
            float objetivo = mu.Objetivo / red.Escala;
            float dy = 2f * (y - objetivo);
            th.Perdida += (double)(y - objetivo) * (y - objetivo) * red.Escala * red.Escala;

            float[] gW1 = th.G[0], gB1 = th.G[1], gW2 = th.G[2], gB2 = th.G[3], gW3 = th.G[4], gB3 = th.G[5];
            gB3[0] += dy;

            for (int i = 0; i < o; i++)
            {
                gW3[i] += dy * h2[i];
                d2[i] = h2[i] > 0f ? dy * red.W3[i] : 0f;
            }

            Array.Clear(d1, 0, o);

            for (int j = 0; j < o; j++)
            {
                float dj = d2[j];
                if (dj == 0f) continue;
                gB2[j] += dj;
                int f = j * o;
                for (int i = 0; i < o; i++)
                {
                    gW2[f + i] += dj * h1[i];
                    d1[i] += dj * red.W2[f + i];
                }
            }

            for (int j = 0; j < o; j++)
            {
                float dj = h1[j] > 0f ? d1[j] : 0f;
                if (dj == 0f) continue;
                gB1[j] += dj;
                int f = j * n;
                for (int i = 0; i < n; i++)
                    if (x[i] != 0f)
                        gW1[f + i] += dj * x[i];
            }
        }
    }
}
