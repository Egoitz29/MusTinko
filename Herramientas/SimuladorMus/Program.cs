using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public static class Program
{
    public static int Main(string[] args)
    {
        string comando = args.Length > 0 ? args[0] : "pruebas";
        int n = args.Length > 1 ? int.Parse(args[1]) : 0;

        switch (comando)
        {
            case "pruebas": return PruebasNucleoMus.Ejecutar(Console.WriteLine) == 0 ? 0 : 1;
            case "comparar": Comparar(n > 0 ? n : 2000); return 0;
            case "entrenar": Entrenar(n > 0 ? n : 30, args.Length > 2 ? int.Parse(args[2]) : 1000); return 0;
            case "tabla": Tabla(n); return 0;
            case "registrar": Registrar(n > 0 ? n : 200, args.Length > 2 ? args[2] : "salida/experiencias.jsonl"); return 0;
            case "aprender": Aprender(n > 0 ? n : 4, Arg(args, 2, 4000000), Arg(args, 3, 64), Arg(args, 4, 4000)); return 0;
            case "evaluaraprendido": EvaluarAprendido(n > 0 ? n : 4000); return 0;
            case "basedatos": BaseDatos(n > 0 ? n : 100000, args.Length > 2 ? args[2] : "../../Entrenamiento/BaseDatos", args.Length > 3 ? int.Parse(args[3]) : 1); return 0;
            case "imitador":
                if (args.Length < 5) goto default;
                return Imitador(n, args[2], args[3], args[4]);
            case "tablas": Tablas(n > 0 ? n : 40000); return 0;
            case "probabilista": Probabilista(n > 0 ? n : 60, args.Length > 2 ? int.Parse(args[2]) : 800); return 0;
            case "evaluarprob": EvaluarProbabilista(n > 0 ? n : 20000); return 0;
            case "manas": SimulacionManas.Salud(n > 0 ? n : 4000); return 0;
            case "trampas": Trampas(n > 0 ? n : 2000); return 0;
            case "ordagos": OrdagosMus.Medir(n > 0 ? n : 4000, args.Skip(2).ToArray()); return 0;
            default:
                Console.WriteLine("Uso: pruebas | comparar [partidas] | entrenar [generaciones] [partidasPorGen] | registrar [partidas] [archivo]\n" +
                                  "     basedatos [partidas] [carpeta] [lote inicial]\n" +
                                  "     aprender [epocas] [maxEjemplos] [neuronas] [partidasEvaluacion] | evaluaraprendido [partidas]\n" +
                                  "     tablas [muestrasPorCaso] | probabilista [generaciones] [partidasPorRival] | evaluarprob [partidas]\n" +
                                  "     manas [partidas] | trampas [partidas]\n" +
                                  "     ordagos [partidas] [echar/echarApurado/querer/quererApurado/enorme/enormeApurado ...]\n" +
                                  "     imitador partidas modelo.txt botOriginal carpetaSalida");
                return 1;
        }
    }

    private static void Tabla(int semilla)
    {
        string[] nombres = { "LILA", "MOSTAZA", "MENTA", "CORAL" };
        PartidaMus p = new(semilla, 40, 4);
        p.IniciarPartida();
        IBotMus[] bots = { new BotReglasMus("A", ParametrosBotMus.Agresivo()), new BotReglasMus("B", ParametrosBotMus.Equilibrado()),
                           new BotReglasMus("C", ParametrosBotMus.Agresivo()), new BotReglasMus("D", ParametrosBotMus.Equilibrado()) };
        Random azar = new(semilla);
        while (p.Fase != FaseMus.FinMano && !p.PartidaTerminada)
        {
            int j = p.JugadorActual;
            p.Aplicar(j, bots[j].Decidir(p.Observar(j), p.AccionesLegales(j), azar));
        }
        int[] todas = new int[16];
        for (int j = 0; j < 4; j++)
        {
            for (int c = 0; c < 4; c++) todas[j * 4 + c] = p.Carta(j, c);
            Console.WriteLine(nombres[j] + ": " + string.Join(" ", Array.ConvertAll(p.CartasDe(j), CartasMus.TextoCorto)));
        }
        foreach (EventoMus e in p.Historial) Console.WriteLine("   " + e);
        TablaTanteoMus.Tabla t = TablaTanteoMus.Construir(p.Desglose, todas, 0, nombres);
        Console.WriteLine();
        Console.WriteLine(string.Format("{0,-8}| {1,-40}| {2}", "", "NOSOTROS (LILA-MENTA)", "ELLOS"));
        foreach (TablaTanteoMus.Fila f in t.Filas)
            Console.WriteLine(string.Format("{0,-8}| {1,-40}| {2}", f.Lance, string.Join("; ", f.Nosotros), string.Join("; ", f.Ellos)));
        Console.WriteLine(string.Format("{0,-8}| {1,-40}| {2}", "TOTAL", "+" + t.TotalNosotros, "+" + t.TotalEllos));
    }

    private static void Comparar(int partidas)
    {
        Dictionary<string, Func<IBotMus>> bots = CatalogoBotsMus.Crear();
        List<string> nombres = new(bots.Keys);

        for (int a = 0; a < nombres.Count; a++)
            for (int b = a + 1; b < nombres.Count; b++)
                Console.WriteLine(ComparacionBotsMus.Comparar(bots[nombres[a]], bots[nombres[b]], partidas, 777));
    }

    private static void Entrenar(int generaciones, int partidasPorGeneracion)
    {
        EntrenadorBotsMus entrenador = new() { PartidasPorEvaluacion = partidasPorGeneracion };
        ParametrosBotMus inicial = ParametrosBotMus.Equilibrado();
        ParametrosBotMus final = entrenador.Entrenar(inicial, generaciones, 2024, Console.WriteLine);

        Directory.CreateDirectory("salida");
        File.WriteAllText("salida/bot_entrenado.txt", EntrenadorBotsMus.Guardar(final));

        Console.WriteLine();
        Console.WriteLine("== Evaluacion final con partidas nuevas ==");
        Console.WriteLine(ComparacionBotsMus.Comparar(
            () => new BotReglasMus("Entrenado", final),
            () => new BotReglasMus("Equilibrado", ParametrosBotMus.Equilibrado()), 4000, 999999));
        Console.WriteLine(ComparacionBotsMus.Comparar(
            () => new BotReglasMus("Entrenado", final),
            () => new BotReglasMus("Agresivo", ParametrosBotMus.Agresivo()), 4000, 888888));
        Console.WriteLine(ComparacionBotsMus.Comparar(
            () => new BotReglasMus("Entrenado", final),
            () => new BotReglasMus("Prudente", ParametrosBotMus.Prudente()), 4000, 777777));
    }

    private static void Registrar(int partidas, string archivo)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(archivo)));
        using RegistroExperienciasMus registro = new(new StreamWriter(archivo));
        SimuladorMus sim = new() { Registro = registro };
        Func<IBotMus>[] tipos =
        {
            () => new BotReglasMus("Prudente", ParametrosBotMus.Prudente()),
            () => new BotReglasMus("Equilibrado", ParametrosBotMus.Equilibrado()),
            () => new BotReglasMus("Agresivo", ParametrosBotMus.Agresivo()),
            () => new BotAleatorioMus()
        };

        for (int i = 0; i < partidas; i++)
        {
            IBotMus[] bots = new IBotMus[4];
            for (int j = 0; j < 4; j++) bots[j] = tipos[(i + j) % tipos.Length]();
            sim.JugarPartida(bots, i, i);
        }

        Console.WriteLine("Decisiones registradas: " + registro.LineasEscritas + " en " + archivo);
    }

    private static int Arg(string[] args, int i, int porDefecto) => args.Length > i ? int.Parse(args[i]) : porDefecto;

    // ---------------------------------------------------------------- bot aprendido

    private const string CarpetaBaseDatos = "../../Entrenamiento/BaseDatos";
    private const string ArchivoAprendido = CarpetaBots + "BotAprendidoMus.txt";

    internal static RedMus CargarAprendido() =>
        File.Exists(ArchivoAprendido) ? RedMus.Cargar(File.ReadAllText(ArchivoAprendido)) : null;

    internal static ParametrosProbabilistaMus CargarProbabilista() =>
        (File.Exists(ArchivoProbabilista) ? ParametrosProbabilistaMus.Cargar(File.ReadAllText(ArchivoProbabilista)) : null)
        ?? new ParametrosProbabilistaMus();

    internal static Func<IBotMus>[] RivalesAprendido()
    {
        ParametrosProbabilistaMus prob = CargarProbabilista();
        List<Func<IBotMus>> r = new() { () => new BotProbabilistaMus("Probabilista", prob) };

        if (File.Exists(ArchivoReglasEntrenado))
        {
            ParametrosBotMus entrenado = EntrenadorBotsMus.Cargar(File.ReadAllText(ArchivoReglasEntrenado));
            r.Add(() => new BotReglasMus("Entrenado", entrenado));
        }

        r.Add(() => new BotReglasMus("Equilibrado", ParametrosBotMus.Equilibrado()));
        r.Add(() => new BotReglasMus("Agresivo", ParametrosBotMus.Agresivo()));
        r.Add(() => new BotReglasMus("Prudente", ParametrosBotMus.Prudente()));
        return r.ToArray();
    }

    // Enfrenta los bots de verdad (como juegan en Unity) a los bots trampa: un buen bot les gana a todos.
    private static void Trampas(int partidas)
    {
        if (!CargarTablas())
        {
            Console.WriteLine("Faltan las tablas de probabilidad: ejecuta primero  tablas");
            return;
        }

        ParametrosProbabilistaMus prob = CargarProbabilista();
        RedMus red = CargarAprendido();
        List<(string Nombre, Func<IBotMus> Crear)> buenos = new() { ("Probabilista", () => new BotProbabilistaMus("Probabilista", prob)) };

        if (red != null)
            buenos.Insert(0, ("Aprendido", () => new BotAprendidoMus("Aprendido", red, prob)));

        TrucoTrampaMus[] trucos = (TrucoTrampaMus[])Enum.GetValues(typeof(TrucoTrampaMus));

        foreach ((string nombre, Func<IBotMus> crear) in buenos)
        {
            Console.WriteLine();
            Console.WriteLine($"== {nombre} contra los bots trampa ({partidas} partidas cada uno) ==");
            ComparacionBotsMus[] r = new ComparacionBotsMus[trucos.Length];
            Parallel.For(0, trucos.Length, i =>
            {
                TrucoTrampaMus t = trucos[i];
                r[i] = ComparacionBotsMus.Comparar(crear, () => new BotTrampaMus(t, prob), partidas, 777 + i * 1000003);
            });

            foreach (ComparacionBotsMus c in r)
                Console.WriteLine(c);

            Console.WriteLine($"Peor resultado: {r.Min(c => c.TasaA) * 100:0.0}%  |  media: {r.Average(c => c.TasaA) * 100:0.0}%");
        }
    }

    private const string ArchivoAnterior = "../../Entrenamiento/BotAprendidoMus_anterior.txt";

    // Entrena un bot nuevo con la base de datos y solo lo guarda si gana mas (de media) que el que habia.
    private static void Aprender(int epocas, int maxEjemplos, int neuronas, int partidasEvaluacion)
    {
        if (!CargarTablas())
            return;

        RedMus nueva = AprendizajeMus.Aprender(CarpetaBaseDatos, epocas, maxEjemplos, neuronas);
        if (nueva == null)
            return;

        RedMus actual = CargarAprendido();
        Func<IBotMus>[] rivales = RivalesAprendido();
        double mediaNueva = partidasEvaluacion > 0 ? AprendizajeMus.Evaluar("Aprendido nuevo", nueva, partidasEvaluacion, rivales) : 0;
        double mediaActual = actual != null && partidasEvaluacion > 0 ? AprendizajeMus.Evaluar("Aprendido actual", actual, partidasEvaluacion, rivales) : double.MinValue;

        if (actual != null && partidasEvaluacion > 0)
        {
            Console.WriteLine();
            Console.WriteLine(ComparacionBotsMus.Comparar(() => new BotAprendidoMus("Aprendido nuevo", nueva),
                                                          () => new BotAprendidoMus("Aprendido actual", actual), partidasEvaluacion, 31337));
        }

        Console.WriteLine();

        if (mediaNueva < mediaActual)
        {
            Console.WriteLine($"El nuevo gana menos ({mediaNueva:0.0}% frente a {mediaActual:0.0}%): se queda el actual.");
            return;
        }

        if (actual != null)
            File.Copy(ArchivoAprendido, ArchivoAnterior, true);

        string comentario = $"Entrenado con {AprendizajeMus.Ejemplos:N0} decisiones el {DateTime.Now:yyyy-MM-dd HH:mm}" +
                            (partidasEvaluacion > 0 ? $", gana el {mediaNueva:0.0}% de media a los demas bots" : "");
        Directory.CreateDirectory(CarpetaBots);
        File.WriteAllText(ArchivoAprendido, nueva.Guardar(comentario));
        Console.WriteLine("Bot nuevo guardado en " + Path.GetFullPath(ArchivoAprendido) +
                          (actual != null ? " (el anterior queda en " + Path.GetFullPath(ArchivoAnterior) + ")" : ""));
    }

    private static void EvaluarAprendido(int partidas)
    {
        RedMus red = CargarTablas() ? CargarAprendido() : null;

        if (red == null)
        {
            Console.WriteLine("No hay bot aprendido: ejecuta primero  dotnet run -c Release -- aprender");
            return;
        }

        AprendizajeMus.Evaluar("Aprendido", red, partidas, RivalesAprendido());
    }

    // ---------------------------------------------------------------- base de datos (mus original)

    private const int PartidasPorLote = 5000;

    // Genera muchas partidas de mus original (sin Mañas) entre bots variados y las guarda
    // comprimidas en lotes: <carpeta>/lote_000001.jsonl.gz, lote_000002... Una linea por
    // decision con "recompensaMano" y "resultadoPartida" (1 gana su pareja, -1 pierde).
    // Cada lote usa sus propias semillas, asi que se puede seguir otro dia con [lote inicial]
    // sin repetir partidas. Los lotes que ya existen se saltan.
    // Los bots que juegan en la base de datos, cada uno con su peso.
    private static List<(int Peso, Func<IBotMus> Crear)> Mezcla()
    {
        bool hayTablas = CargarTablas();

        ParametrosProbabilistaMus prob = hayTablas && File.Exists(ArchivoProbabilista)
            ? ParametrosProbabilistaMus.Cargar(File.ReadAllText(ArchivoProbabilista)) : null;
        ParametrosBotMus entrenado = File.Exists(ArchivoReglasEntrenado)
            ? EntrenadorBotsMus.Cargar(File.ReadAllText(ArchivoReglasEntrenado)) : null;

        // Mezcla de bots (peso, creador). Los fuertes juegan mas; el aleatorio da variedad.
        // Si ya hay bot aprendido, juega tambien (con algo de exploracion) para que la base de datos mejore.
        List<(int Peso, Func<IBotMus> Crear)> mezcla = new();
        RedMus aprendido = hayTablas ? CargarAprendido() : null;
        if (aprendido != null) mezcla.Add((30, () => new BotAprendidoMus("Aprendido", aprendido, prob, 0.05f)));
        if (hayTablas) mezcla.Add((35, () => new BotProbabilistaMus("Probabilista", prob ?? new ParametrosProbabilistaMus())));
        if (entrenado != null) mezcla.Add((20, () => new BotReglasMus("Entrenado", entrenado)));
        mezcla.Add((10, () => new BotReglasMus("Equilibrado", ParametrosBotMus.Equilibrado())));
        mezcla.Add((10, () => new BotReglasMus("Agresivo", ParametrosBotMus.Agresivo())));
        mezcla.Add((10, () => new BotReglasMus("Prudente", ParametrosBotMus.Prudente())));
        mezcla.Add((10, () => new BotReglasMus("SinSenales", ParametrosBotMus.SinSenales())));
        mezcla.Add((5, () => new BotAleatorioMus()));
        return mezcla;
    }

    private static void BaseDatos(int partidas, string carpeta, int loteInicial)
    {
        Directory.CreateDirectory(carpeta);
        List<(int Peso, Func<IBotMus> Crear)> mezcla = Mezcla();
        int pesoTotal = mezcla.Sum(m => m.Peso);

        int lotes = (partidas + PartidasPorLote - 1) / PartidasPorLote;
        long decisiones = 0, hechas = 0;
        Stopwatch reloj = Stopwatch.StartNew();
        Console.WriteLine($"Mus original: {partidas:N0} partidas en {lotes} lotes de {PartidasPorLote:N0} -> {Path.GetFullPath(carpeta)}");
        Console.WriteLine("Bots: " + string.Join(", ", mezcla.Select(m => m.Crear().Nombre + " " + (100 * m.Peso / pesoTotal) + "%")));

        Parallel.For(0, lotes, k =>
        {
            int lote = loteInicial + k;
            string archivo = Path.Combine(carpeta, $"lote_{lote:D6}.jsonl.gz");
            if (File.Exists(archivo))
                return;

            int enEste = Math.Min(PartidasPorLote, partidas - k * PartidasPorLote);
            string temporal = archivo + ".tmp";

            using (StreamWriter w = new(new GZipStream(File.Create(temporal), CompressionLevel.Optimal)))
            using (RegistroExperienciasMus registro = new(w))
            {
                SimuladorMus sim = new() { Registro = registro };
                Random azar = new(lote * 7919);

                for (int i = 0; i < enEste; i++)
                {
                    IBotMus[] bots = new IBotMus[4];
                    for (int j = 0; j < 4; j++)
                        bots[j] = Sortear(mezcla, pesoTotal, azar);

                    int id = lote * PartidasPorLote + i;
                    sim.JugarPartida(bots, id, id);
                }

                Interlocked.Add(ref decisiones, registro.LineasEscritas);
            }

            File.Move(temporal, archivo, true);
            long total = Interlocked.Add(ref hechas, enEste);
            Console.WriteLine($"  lote {lote} listo ({total:N0}/{partidas:N0} partidas, {reloj.Elapsed.TotalMinutes:0.0} min)");
        });

        Console.WriteLine($"Hecho: {decisiones:N0} decisiones nuevas en {reloj.Elapsed.TotalMinutes:0.0} min");
    }

    private static IBotMus Sortear(List<(int Peso, Func<IBotMus> Crear)> mezcla, int pesoTotal, Random azar)
    {
        int r = azar.Next(pesoTotal), b = 0;
        while (r >= mezcla[b].Peso) r -= mezcla[b++].Peso;
        return mezcla[b].Crear();
    }

    // ---------------------------------------------------------------- bot imitador (TFG)

    private class BotRenombrado : IBotMus
    {
        private readonly IBotMus bot;
        public string Nombre { get; }
        public BotRenombrado(string nombre, IBotMus bot) { Nombre = nombre; this.bot = bot; }
        public AccionMus Decidir(ObservacionMus obs, IReadOnlyList<AccionMus> legales, Random azar) => bot.Decidir(obs, legales, azar);
        public IEnumerable<TipoSenalMus> ElegirSenales(ObservacionMus obs, Random azar) => bot.ElegirSenales(obs, azar);
    }

    // El original y su imitador juegan, cada uno por su lado, las mismas partidas con los mismos companeros y rivales.
    // Tambien el original con otras cartas: es lo que cambia uno mismo de unas partidas a otras, el minimo alcanzable.
    // Las tres tandas las compara Herramientas/ImitacionMus/comparar_mus.py.
    private static int Imitador(int partidas, string archivoModelo, string original, string carpeta)
    {
        List<(int Peso, Func<IBotMus> Crear)> mezcla = Mezcla();
        int pesoTotal = mezcla.Sum(m => m.Peso);
        Func<IBotMus> crearOriginal = mezcla.Select(m => m.Crear).FirstOrDefault(c => c().Nombre == original);
        ModeloImitacionMus modelo = ModeloImitacionMus.Cargar(File.ReadAllText(archivoModelo));

        if (crearOriginal == null || modelo == null)
        {
            Console.WriteLine(modelo == null ? "El modelo no es valido." : "No hay ningun bot que se llame " + original);
            return 1;
        }

        Directory.CreateDirectory(carpeta);
        using StreamWriter probabilidades = new(Path.Combine(carpeta, "probabilidades.txt"));
        ParametrosProbabilistaMus prob = File.Exists(ArchivoProbabilista)
            ? ParametrosProbabilistaMus.Cargar(File.ReadAllText(ArchivoProbabilista)) : null;
        // Se apunta tambien que habria hecho el original en cada sitio al que llega el imitador: si sus errores
        // le llevan a situaciones que no conoce, ahi es donde se nota (Ross et al.).
        IBotMus consultado = crearOriginal();
        Random azarConsulta = new(1);
        BotImitadorMus imitador = new("Imitador", modelo, prob)
        {
            AlDecidir = (obs, jugadas, p) =>
            {
                // Como en la partida, con el envite de 2 como unica cantidad de la lista.
                List<AccionMus> legales = jugadas.Where(a => a.Tipo != TipoAccionMus.Envidar && a.Tipo != TipoAccionMus.Reenvidar || a.Valor == 2).ToList();
                probabilidades.WriteLine(EstadoImitacionMus.Nombre(consultado.Decidir(obs, legales, azarConsulta)) + "\t" +
                    string.Join(" ", jugadas.Select((a, i) =>
                        EstadoImitacionMus.Nombre(a) + "=" + p[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture))));
            }
        };

        Tanda("Original", () => new BotRenombrado("Original", crearOriginal()), 700_000_000);
        Tanda("Imitador", () => imitador, 700_000_000);
        Tanda("OtraVez", () => new BotRenombrado("OtraVez", crearOriginal()), 800_000_000);
        return 0;

        void Tanda(string nombre, Func<IBotMus> crear, int semilla)
        {
            using RegistroExperienciasMus registro = new(new StreamWriter(Path.Combine(carpeta, nombre + ".jsonl")));
            SimuladorMus sim = new() { Registro = registro };
            Random azar = new(semilla);
            int ganadas = 0, invalidas = 0, abortadas = 0;

            for (int i = 0; i < partidas; i++)
            {
                IBotMus[] bots = new IBotMus[4];
                int silla = i % 4;
                for (int j = 0; j < 4; j++)
                    bots[j] = j == silla ? crear() : Sortear(mezcla, pesoTotal, azar);

                ResultadoPartidaMus r = sim.JugarPartida(bots, semilla + i, semilla + i);
                if (r.ParejaGanadora == silla % 2) ganadas++;
                if (r.Abortada) abortadas++;
                invalidas += r.AccionesInvalidas;
            }

            Console.WriteLine($"{nombre}: gana {100.0 * ganadas / partidas:0.0} % de {partidas} partidas, {invalidas} jugadas invalidas, {abortadas} abortadas");
        }
    }

    // ---------------------------------------------------------------- bot probabilista

    private const string CarpetaBots = "../../Assets/Resources/Bots/";
    private const string ArchivoTablas = CarpetaBots + "ProbabilidadesMus.txt";
    private const string ArchivoProbabilista = CarpetaBots + "BotProbabilistaMus.txt";
    private const string ArchivoReglasEntrenado = "../../Assets/Resources/BotEntrenadoMus.txt";

    private static void Tablas(int muestras)
    {
        Stopwatch reloj = Stopwatch.StartNew();
        TablasProbabilidadMus.Generar(muestras, 31337, Console.WriteLine);
        Console.WriteLine("Tiempo: " + reloj.Elapsed.TotalSeconds.ToString("0.0") + " s");
        Directory.CreateDirectory(CarpetaBots);
        File.WriteAllText(ArchivoTablas, TablasProbabilidadMus.Guardar());
        Console.WriteLine("Guardado en " + Path.GetFullPath(ArchivoTablas));
        MostrarEjemplos();
    }

    private static void MostrarEjemplos()
    {
        // Algunas manos para ver que los numeros tienen sentido.
        (string, int[])[] ejemplos =
        {
            ("Duples de reyes (R R R R)", new[] { 9, 19, 29, 39 }),
            ("31 real (R R S As)", new[] { 9, 19, 7, 0 }),
            ("Cuatro ases", new[] { 0, 10, 20, 30 }),
            ("Medias de sotas (S S S 4)", new[] { 7, 17, 27, 3 }),
            ("Nada (4 5 6 7)", new[] { 3, 4, 5, 6 })
        };
        string[] lances = { "grande", "chica", "pares", "pares+comp", "juego", "juego+comp", "punto" };

        foreach ((string nombre, int[] cartas) in ejemplos)
        {
            Console.WriteLine(nombre + "  [" + string.Join(" ", cartas.Select(CartasMus.TextoCorto)) + "]");

            for (int pos = 0; pos < 4; pos += 3)
                Console.WriteLine("   " + (pos == 0 ? "mano  " : "postre") + ": " + string.Join("  ", Enumerable.Range(0, TablasProbabilidadMus.Lances)
                    .Select(l => lances[l] + " " + (TablasProbabilidadMus.Probabilidad(cartas, pos, l) * 100).ToString("0") + "%")));
        }
    }

    internal static bool CargarTablas()
    {
        if (TablasProbabilidadMus.Cargadas)
            return true;

        if (File.Exists(ArchivoTablas) && TablasProbabilidadMus.Cargar(File.ReadAllText(ArchivoTablas)))
            return true;

        Console.WriteLine("No hay tablas guardadas: ejecuta primero  dotnet run -- tablas");
        return false;
    }

    private static List<EntrenadorProbabilistaMus.Rival> RivalesFijos()
    {
        List<EntrenadorProbabilistaMus.Rival> r = new();

        if (File.Exists(ArchivoReglasEntrenado))
        {
            ParametrosBotMus entrenado = EntrenadorBotsMus.Cargar(File.ReadAllText(ArchivoReglasEntrenado));
            r.Add(new EntrenadorProbabilistaMus.Rival { Nombre = "Reglas entrenado (el de ahora)", Crear = () => new BotReglasMus("Entrenado", entrenado) });
        }

        r.Add(new EntrenadorProbabilistaMus.Rival { Nombre = "Equilibrado", Crear = () => new BotReglasMus("Equilibrado", ParametrosBotMus.Equilibrado()) });
        r.Add(new EntrenadorProbabilistaMus.Rival { Nombre = "Agresivo", Crear = () => new BotReglasMus("Agresivo", ParametrosBotMus.Agresivo()) });
        r.Add(new EntrenadorProbabilistaMus.Rival { Nombre = "Prudente", Crear = () => new BotReglasMus("Prudente", ParametrosBotMus.Prudente()) });
        r.Add(new EntrenadorProbabilistaMus.Rival { Nombre = "Probabilista sin entrenar", Crear = () => new BotProbabilistaMus("Base", new ParametrosProbabilistaMus()) });
        return r;
    }

    private static void Probabilista(int generaciones, int partidasPorRival)
    {
        if (!CargarTablas())
            return;

        EntrenadorProbabilistaMus entrenador = new() { PartidasPorRival = partidasPorRival };
        ParametrosProbabilistaMus inicial = new();

        if (File.Exists(ArchivoProbabilista))
            inicial = ParametrosProbabilistaMus.Cargar(File.ReadAllText(ArchivoProbabilista)) ?? inicial;

        Console.WriteLine("Parametros iniciales: " + inicial);
        Stopwatch reloj = Stopwatch.StartNew();
        ParametrosProbabilistaMus final = entrenador.Entrenar(inicial, RivalesFijos(), generaciones, 4242, Console.WriteLine);
        Console.WriteLine("Partidas de entrenamiento: " + entrenador.PartidasJugadas.ToString("N0") + " en " + reloj.Elapsed.TotalMinutes.ToString("0.0") + " min");
        Console.WriteLine("Parametros finales:   " + final);

        Directory.CreateDirectory(CarpetaBots);
        File.WriteAllText(ArchivoProbabilista, final.Guardar());
        Console.WriteLine("Guardado en " + Path.GetFullPath(ArchivoProbabilista));
        EvaluarProbabilista(20000);
    }

    private static void EvaluarProbabilista(int partidas)
    {
        if (!CargarTablas())
            return;

        ParametrosProbabilistaMus p = File.Exists(ArchivoProbabilista) ? ParametrosProbabilistaMus.Cargar(File.ReadAllText(ArchivoProbabilista)) : null;
        p ??= new ParametrosProbabilistaMus();
        List<EntrenadorProbabilistaMus.Rival> rivales = RivalesFijos();
        string[] lineas = new string[rivales.Count];

        Console.WriteLine();
        Console.WriteLine("== Evaluacion con partidas nuevas (" + partidas + " por rival) ==");
        Parallel.For(0, rivales.Count, i =>
            lineas[i] = ComparacionBotsMus.Comparar(() => new BotProbabilistaMus("Probabilista", p), rivales[i].Crear, partidas, 13579 + i).ToString()
                        .Replace(" vs " + rivales[i].Crear().Nombre, " vs " + rivales[i].Nombre));

        foreach (string l in lineas)
            Console.WriteLine(l);
    }
}
