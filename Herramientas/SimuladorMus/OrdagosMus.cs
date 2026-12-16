using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

// Mide como se portan los ordagos del bot aprendido con distintos frenos (FrenoOrdagosMus):
//   - en una mesa con cuatro bots iguales, como la de Unity: cuanto duran las partidas, cuantas acaban por
//     ordago y cuantas veces gana quien lo quiere;
//   - contra los demas bots y contra los bots trampa, para no arreglar una cosa y estropear otra.
public static class OrdagosMus
{
    // Cuenta los ordagos que pasan por un bot sin cambiar lo que hace.
    private class Espia : IBotMus
    {
        private readonly IBotMus bot;
        public int Echados, Queridos;

        public Espia(IBotMus bot) => this.bot = bot;
        public string Nombre => bot.Nombre;
        public IEnumerable<TipoSenalMus> ElegirSenales(ObservacionMus obs, Random azar) => bot.ElegirSenales(obs, azar);

        public AccionMus Decidir(ObservacionMus obs, IReadOnlyList<AccionMus> legales, Random azar)
        {
            AccionMus a = bot.Decidir(obs, legales, azar);

            if (a.Tipo == TipoAccionMus.Ordago)
                Echados++;
            else if (a.Tipo == TipoAccionMus.Quiero && obs.EstadoEnvite == MotorEnvitesMus.EstadoEnvite.OrdagoPendiente)
                Queridos++;

            return a;
        }
    }

    public static void Medir(int partidas, string[] frenos)
    {
        if (!Program.CargarTablas() || Program.CargarAprendido() == null)
        {
            Console.WriteLine("Faltan las tablas de probabilidad o el bot aprendido.");
            return;
        }

        RedMus red = Program.CargarAprendido();
        ParametrosProbabilistaMus prob = Program.CargarProbabilista();

        Console.WriteLine($"{partidas} partidas por casilla. Mesa = cuatro bots iguales.");
        Console.WriteLine($"{"echar/querer/enorme",-34} {"manos",6} {"1 mano",7} {"por ord",8} {"ord/mano",9} {"gana quien quiere",18} {"rivales",8} {"peor",6} {"trampas",8} {"peor",6} {"farol",6}");

        foreach (FrenoOrdagosMus f in frenos.Length == 0 ? new[] { new FrenoOrdagosMus() } : frenos.Select(Leer))
            Fila(partidas, f, () => new BotAprendidoMus("Aprendido", red, prob) { Freno = f }, prob);
    }

    private static FrenoOrdagosMus Leer(string texto)
    {
        float[] v = texto.Split('/').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();

        if (v.Length != 6)
            throw new ArgumentException("Cada freno son 6 numeros: echar/echarApurado/querer/quererApurado/enorme/enormeApurado");

        return new FrenoOrdagosMus
        {
            Echar = v[0], EcharApurado = v[1], Querer = v[2], QuererApurado = v[3], QuererEnorme = v[4], QuererEnormeApurado = v[5]
        };
    }

    private static void Fila(int partidas, FrenoOrdagosMus f, Func<IBotMus> crear, ParametrosProbabilistaMus prob)
    {
        // Mesa de cuatro iguales
        SimuladorMus sim = new();
        long manos = 0, echados = 0;
        int porOrdago = 0, unaMano = 0, ganaQuienQuiere = 0;

        for (int i = 0; i < partidas; i++)
        {
            Espia[] bots = Enumerable.Range(0, 4).Select(_ => new Espia(crear())).ToArray();
            ResultadoPartidaMus r = sim.JugarPartida(bots, 5000 + i, i);
            manos += r.Manos;
            echados += bots.Sum(b => b.Echados);
            if (r.Manos == 1) unaMano++;

            // Un ordago querido acaba siempre la partida, asi que solo hay una pareja que haya querido.
            if (r.PorOrdago)
            {
                porOrdago++;
                if (bots[r.ParejaGanadora].Queridos + bots[r.ParejaGanadora + 2].Queridos > 0) ganaQuienQuiere++;
            }
        }

        Func<IBotMus>[] rivales = Program.RivalesAprendido();
        TrucoTrampaMus[] trucos = (TrucoTrampaMus[])Enum.GetValues(typeof(TrucoTrampaMus));
        double[] tr = new double[rivales.Length], tt = new double[trucos.Length];

        Parallel.For(0, rivales.Length + trucos.Length, i =>
        {
            if (i < rivales.Length)
                tr[i] = 100 * ComparacionBotsMus.Comparar(crear, rivales[i], partidas, 424242 + i * 1000003).TasaA;
            else
                tt[i - rivales.Length] = 100 * ComparacionBotsMus.Comparar(crear, () => new BotTrampaMus(trucos[i - rivales.Length], prob),
                    partidas, 777 + (i - rivales.Length) * 1000003).TasaA;
        });

        string nombre = string.Join("/", new[] { f.Echar, f.EcharApurado, f.Querer, f.QuererApurado, f.QuererEnorme, f.QuererEnormeApurado }
            .Select(v => v.ToString("0.00", CultureInfo.InvariantCulture)));
        Console.WriteLine($"{nombre,-34} {(double)manos / partidas,6:0.0} {100.0 * unaMano / partidas,6:0.0}% {100.0 * porOrdago / partidas,7:0.0}% " +
                          $"{(double)echados / manos,9:0.00} {(porOrdago == 0 ? 0 : 100.0 * ganaQuienQuiere / porOrdago),17:0.0}% " +
                          $"{tr.Average(),7:0.0}% {tr.Min(),5:0.0}% {tt.Average(),7:0.0}% {tt.Min(),5:0.0}% {tt[(int)TrucoTrampaMus.OrdagoDeFarol],5:0.0}%");
    }
}
