using System;
using System.Collections.Generic;
using System.Globalization;

// Prueba de salud del modo Mañas: los mismos bots juegan las mismas semillas con y sin mañas,
// y se compara como cambian las partidas. Tambien cuenta que mañas se ofrecen y cuales se eligen.
public static class SimulacionManas
{
    private class Estadistica
    {
        public int Ofrecida;
        public int Elegida;
        public int EligioYGano;
        public long Extra;   // tantos extra cobrados por esta maña
    }

    private class Totales
    {
        public int Partidas;
        public int Victorias0;
        public int Abortadas;
        public int Ordagos;
        public int Invalidas;
        public long Manos;
        public long TantosMano;   // tantos repartidos en manos completas
        public long ManosCompletas;
        public readonly Dictionary<IdMana, Estadistica> PorMana = new();

        public Estadistica De(IdMana id)
        {
            if (!PorMana.TryGetValue(id, out Estadistica e))
                PorMana[id] = e = new Estadistica();
            return e;
        }
    }

    // Envuelve a un bot para apuntar lo que le ofrecen y lo que elige en la Feria.
    private class BotObservado : IBotMus
    {
        private readonly IBotMus bot;
        private readonly Totales totales;
        public readonly List<IdMana> Elegidas = new();

        public BotObservado(IBotMus bot, Totales totales)
        {
            this.bot = bot;
            this.totales = totales;
        }

        public string Nombre => bot.Nombre;

        public IEnumerable<TipoSenalMus> ElegirSenales(ObservacionMus obs, Random azar) => bot.ElegirSenales(obs, azar);

        public AccionMus Decidir(ObservacionMus obs, IReadOnlyList<AccionMus> legales, Random azar)
        {
            AccionMus accion = bot.Decidir(obs, legales, azar);

            if (obs.Fase == FaseMus.Feria && obs.Manas != null)
            {
                foreach (IdMana id in obs.Manas.Opciones)
                    totales.De(id).Ofrecida++;

                IdMana elegida = ManasMus.Mana(accion);

                if (elegida != IdMana.Ninguna)
                {
                    totales.De(elegida).Elegida++;
                    Elegidas.Add(elegida);
                }
            }

            return accion;
        }
    }

    public static void Salud(int partidas)
    {
        Func<IBotMus> crear = () => new BotReglasMus("Equilibrado", ParametrosBotMus.Equilibrado());
        CultureInfo c = CultureInfo.InvariantCulture;

        Console.WriteLine("== Modo Mañas: " + partidas + " partidas a 40 con bots Equilibrado ==");
        Totales sin = Jugar(partidas, crear, null);
        Totales con = Jugar(partidas, crear, new ConfigManasMus());

        Console.WriteLine();
        Console.WriteLine(string.Format(c, "{0,-26}{1,12}{2,12}{3,10}", "", "SIN MAÑAS", "CON MAÑAS", "CAMBIO"));
        Fila("Gana la pareja 0", sin.Victorias0 * 100.0 / Validas(sin), con.Victorias0 * 100.0 / Validas(con), "%");
        Fila("Manos por partida", (double)sin.Manos / partidas, (double)con.Manos / partidas, "");
        Fila("Tantos por mano", (double)sin.TantosMano / Math.Max(1, sin.ManosCompletas), (double)con.TantosMano / Math.Max(1, con.ManosCompletas), "");
        Fila("Partidas por ordago", sin.Ordagos * 100.0 / partidas, con.Ordagos * 100.0 / partidas, "%");
        Console.WriteLine("Acciones invalidas: " + sin.Invalidas + " / " + con.Invalidas + "   abortadas: " + sin.Abortadas + " / " + con.Abortadas);

        Console.WriteLine();
        Console.WriteLine(string.Format(c, "{0,-16}{1,10}{2,10}{3,11}{4,14}{5,13}", "MAÑA", "OFRECIDA", "ELEGIDA", "% ELEGIDA", "GANA QUIEN LA", "EXTRA/ELEG."));

        foreach (IdMana id in CatalogoManasMus.Elegibles())
        {
            Estadistica e = con.De(id);
            Console.WriteLine(string.Format(c, "{0,-16}{1,10}{2,10}{3,10:0.0}%{4,13:0.0}%{5,13:0.00}",
                CatalogoManasMus.Nombre(id), e.Ofrecida, e.Elegida,
                e.Ofrecida == 0 ? 0 : e.Elegida * 100.0 / e.Ofrecida,
                e.Elegida == 0 ? 0 : e.EligioYGano * 100.0 / e.Elegida,
                e.Elegida == 0 ? 0 : (double)e.Extra / e.Elegida));
        }

        Console.WriteLine();
        Console.WriteLine("\"Gana quien la elige\" esta sesgado: los bots cogen las mañas cuando ya llevan buena mano.");
        Console.WriteLine("La prueba buena es la aislada (siguiente fase): misma maña siempre a una pareja, mismas semillas.");
    }

    private static int Validas(Totales t) => Math.Max(1, t.Partidas - t.Abortadas);

    private static void Fila(string nombre, double a, double b, string unidad)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        Console.WriteLine(string.Format(c, "{0,-26}{1,11:0.00}{4}{2,11:0.00}{4}{3,9:+0.00;-0.00}{4}", nombre, a, b, b - a, unidad == "" ? " " : unidad));
    }

    private static Totales Jugar(int partidas, Func<IBotMus> crear, ConfigManasMus manas)
    {
        Totales t = new();
        BotObservado[] bots = null;
        SimuladorMus simulador = new() { Manas = manas };

        simulador.AlEmpezar = partida =>
        {
            partida.EventoRegistrado += evento =>
            {
                if (evento.Tipo != TipoEventoMus.FinMano || partida.JuegoRecienTerminado || partida.PartidaTerminada)
                    return;

                t.ManosCompletas++;
                t.TantosMano += partida.PuntosGanadosEnMano(0) + partida.PuntosGanadosEnMano(1);

                foreach (ConceptoTanteoMus concepto in partida.Desglose)
                    if (concepto.Tipo == TipoConceptoMus.Mana)
                        t.De(concepto.Mana).Extra += concepto.Tantos;
            };
        };

        simulador.AlTerminar = partida =>
        {
            for (int j = 0; j < PartidaMus.Jugadores; j++)
                foreach (IdMana id in bots[j].Elegidas)
                    if (partida.ParejaGanadora == j % 2)
                        t.De(id).EligioYGano++;
        };

        for (int i = 0; i < partidas; i++)
        {
            bots = new BotObservado[PartidaMus.Jugadores];
            for (int j = 0; j < bots.Length; j++)
                bots[j] = new BotObservado(crear(), t);

            ResultadoPartidaMus r = simulador.JugarPartida(bots, 424242 + i);
            t.Partidas++;
            if (r.Abortada) t.Abortadas++;
            else if (r.ParejaGanadora == 0) t.Victorias0++;
            if (r.PorOrdago) t.Ordagos++;
            t.Invalidas += r.AccionesInvalidas;
            t.Manos += r.Manos;
        }

        return t;
    }
}
