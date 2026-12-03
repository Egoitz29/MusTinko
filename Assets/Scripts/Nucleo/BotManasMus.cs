using System;
using System.Collections.Generic;

// Decisiones de los bots en el modo Mañas: que maña coger en la Feria, que carta dar en un
// Intercambio y cuando gastar el Redoble. Es una heuristica sencilla: valora cada maña en
// "tantos esperados" segun las cartas que lleva. Las simulaciones la iran afinando.
public static class BotManasMus
{
    public static bool EsFaseManas(FaseMus fase) => fase == FaseMus.Feria || fase == FaseMus.Intercambio;

    public static AccionMus Decidir(ObservacionMus obs, IReadOnlyList<AccionMus> legales, Random azar)
    {
        if (obs.Fase == FaseMus.Intercambio)
            return AccionMus.DarCarta(CartaParaDar(obs.Cartas));

        AccionMus mejor = AccionMus.ElegirMana(IdMana.Ninguna);
        double mejorValor = 0.0;

        foreach (AccionMus accion in legales)
        {
            if (accion.Tipo != TipoAccionMus.ElegirMana)
                continue;

            double valor = Valorar(obs, ManasMus.Mana(accion), ManasMus.Objetivo(accion)) + azar.NextDouble() * 0.05;

            if (valor > mejorValor)
            {
                mejorValor = valor;
                mejor = accion;
            }
        }

        return mejor;
    }

    // Con un "quiero" decidido, lo cambia por "quiero y redoblo" si la mano es muy buena en el lance.
    public static AccionMus AjustarQuiero(AccionMus accion, IReadOnlyList<AccionMus> legales, float fuerza)
    {
        if (accion.Tipo == TipoAccionMus.Quiero && fuerza >= 0.8f)
            foreach (AccionMus a in legales)
                if (a.Tipo == TipoAccionMus.QuieroRedoble)
                    return a;

        return accion;
    }

    public static double Valorar(ObservacionMus obs, IdMana id, int objetivo)
    {
        int[] r = obs.Evaluacion.RangosOrdenados;
        EvaluadorManoMus.TipoPares pares = obs.Evaluacion.Pares;
        int reyes = Contar(r, 8);
        int ases = Contar(r, 1);
        IdMana guardada = obs.Manas != null ? obs.Manas.Guardada : IdMana.Ninguna;

        switch (id)
        {
            case IdMana.Corona:
                return r[0] < 7 ? (reyes >= 2 ? 0.35 : 0.15) : 0.02;
            case IdMana.Pitos:
                int cuatros = Contar(r, 2);
                return cuatros > 0 ? 0.15 + 0.12 * (ases + cuatros) : 0.03;
            case IdMana.MediasCaras:
                return pares == EvaluadorManoMus.TipoPares.Medias ? 0.95 : pares == EvaluadorManoMus.TipoPares.Par ? 0.12 : 0.04;
            case IdMana.LaBendita:
                return obs.Evaluacion.PuntosJuego == 31 ? 0.9 : obs.Evaluacion.TieneJuego ? 0.08 : 0.12;
            case IdMana.OjoDeHalcon:
                return 0.25;
            case IdMana.Intercambio:
                return 0.3;
            case IdMana.Espia:
                return 0.2;
            case IdMana.DejeCaro:
                return 0.45;
            case IdMana.Redoble:
                return guardada == IdMana.Ninguna ? 0.35 : 0.1;
            case IdMana.ManoPrestada:
                return obs.PosicionRespectoMano == 0 ? 0.0 : 0.1 + 0.12 * obs.PosicionRespectoMano;
            case IdMana.LanceGordo:
                return FuerzaParaLanceGordo(obs, objetivo, reyes, ases);
            case IdMana.Escudo:
                return guardada == IdMana.Ninguna ? 0.12 : 0.0;
            default:
                return 0.0;
        }
    }

    private static double FuerzaParaLanceGordo(ObservacionMus obs, int lance, int reyes, int ases)
    {
        switch (lance)
        {
            case 0: return reyes >= 3 ? 0.8 : reyes == 2 ? 0.45 : 0.05;
            case 1: return ases >= 3 ? 0.7 : ases == 2 ? 0.4 : 0.05;
            case 2:
                switch (obs.Evaluacion.Pares)
                {
                    case EvaluadorManoMus.TipoPares.Duples: return 0.9;
                    case EvaluadorManoMus.TipoPares.Medias: return 0.75;
                    case EvaluadorManoMus.TipoPares.Par: return 0.2;
                    default: return 0.0;
                }
            default:
                return obs.Evaluacion.PuntosJuego == 31 ? 0.8 : obs.Evaluacion.TieneJuego ? 0.3 : 0.05;
        }
    }

    // La carta que menos aporta: no forma pareja, y mejor si es intermedia (ni rey ni as).
    public static int CartaParaDar(int[] cartas)
    {
        int mejor = 0;
        int mejorPrioridad = int.MinValue;

        for (int i = 0; i < cartas.Length; i++)
        {
            int rango = CartasMus.Rango(cartas[i]);
            int iguales = 0;

            foreach (int otra in cartas)
                if (CartasMus.Rango(otra) == rango)
                    iguales++;

            int prioridad = 0;
            if (iguales > 1) prioridad -= 10;
            if (rango >= 2 && rango <= 5) prioridad += 5;
            if (rango == 8 || rango == 1) prioridad -= 3;

            if (prioridad > mejorPrioridad)
            {
                mejorPrioridad = prioridad;
                mejor = i;
            }
        }

        return mejor;
    }

    private static int Contar(int[] rangos, int rango)
    {
        int n = 0;

        foreach (int r in rangos)
            if (r == rango)
                n++;

        return n;
    }
}
