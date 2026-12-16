using System;
using System.Collections.Generic;

// BOTS TRAMPA: bots tontos a proposito para buscar agujeros en un bot bueno.
// Para el mus, el descarte y las senas juegan como el probabilista (asi llegan a los lances con manos
// normales); en los lances (grande, chica, pares, juego/punto) siguen siempre su "truco".
// Un bot bien hecho tiene que ganarles a todos con claridad: si alguno le gana o le saca mucho,
// ahi hay algo que un humano tambien puede aprovechar.
public enum TrucoTrampaMus
{
    SiempreOrdago,     // echa ordago siempre que puede y quiere todos los ordagos
    NuncaSeRaja,       // nunca dice "no quiero" (lo quiere todo), y si nadie envida, pasa
    SiempreSeRaja,     // no envida nunca y dice "no quiero" a todo
    EnvidaMaximo,      // envida y sube lo maximo posible sin echar ordago, y lo quiere todo
    Farolero,          // envida 2 siempre, pero ante cualquier subida se raja
    OrdagoDeFarol,     // juega normal, pero de vez en cuando echa un ordago sin mirar las cartas
}

public class BotTrampaMus : IBotMus
{
    private readonly TrucoTrampaMus truco;
    private readonly BotProbabilistaMus normal;

    public string Nombre { get; }

    public BotTrampaMus(TrucoTrampaMus truco, ParametrosProbabilistaMus parametros)
    {
        this.truco = truco;
        Nombre = truco.ToString();
        normal = new BotProbabilistaMus(Nombre + "_base", parametros);
    }

    public IEnumerable<TipoSenalMus> ElegirSenales(ObservacionMus obs, Random azar) => normal.ElegirSenales(obs, azar);

    public AccionMus Decidir(ObservacionMus obs, IReadOnlyList<AccionMus> legales, Random azar)
    {
        bool lance = obs.Fase == FaseMus.Grande || obs.Fase == FaseMus.Chica || obs.Fase == FaseMus.Pares || obs.Fase == FaseMus.JuegoPunto;

        if (!lance || obs.Manas != null)
            return normal.Decidir(obs, legales, azar);

        bool pendiente = Busca(legales, TipoAccionMus.Quiero, out _);
        AccionMus a;

        switch (truco)
        {
            case TrucoTrampaMus.OrdagoDeFarol:
                if (azar.NextDouble() < 0.15 && Busca(legales, TipoAccionMus.Ordago, out a)) return a;
                break;

            case TrucoTrampaMus.SiempreOrdago:
                if (Busca(legales, TipoAccionMus.Ordago, out a)) return a;
                if (Busca(legales, TipoAccionMus.Quiero, out a)) return a;
                break;

            case TrucoTrampaMus.NuncaSeRaja:
                if (Busca(legales, TipoAccionMus.Quiero, out a)) return a;
                if (Busca(legales, TipoAccionMus.Pasar, out a)) return a;
                break;

            case TrucoTrampaMus.SiempreSeRaja:
                if (Busca(legales, TipoAccionMus.NoQuiero, out a)) return a;
                if (Busca(legales, TipoAccionMus.Pasar, out a)) return a;
                break;

            case TrucoTrampaMus.EnvidaMaximo:
            {
                int limite = obs.Limite > 0 ? obs.Limite : 40;
                if (!pendiente && Busca(legales, TipoAccionMus.Envidar, out _))
                    return AccionMus.Envidar(Math.Max(2, limite - 1));
                if (pendiente && Busca(legales, TipoAccionMus.Reenvidar, out _) && limite - 1 - obs.TantosApostados >= 2)
                    return AccionMus.Reenvidar(limite - 1 - obs.TantosApostados);
                if (Busca(legales, TipoAccionMus.Quiero, out a)) return a;
                break;
            }

            case TrucoTrampaMus.Farolero:
                if (!pendiente && Busca(legales, TipoAccionMus.Envidar, out _)) return AccionMus.Envidar(2);
                if (Busca(legales, TipoAccionMus.NoQuiero, out a)) return a;
                if (Busca(legales, TipoAccionMus.Pasar, out a)) return a;
                break;
        }

        return normal.Decidir(obs, legales, azar);
    }

    private static bool Busca(IReadOnlyList<AccionMus> legales, TipoAccionMus tipo, out AccionMus encontrada)
    {
        foreach (AccionMus a in legales)
            if (a.Tipo == tipo)
            {
                encontrada = a;
                return true;
            }

        encontrada = default;
        return false;
    }
}
