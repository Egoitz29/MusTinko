using System;
using System.Collections.Generic;

// Modo "Mañas": en cada reparto cada jugador elige una mejora entre varias (ver Docs/ModoManas.md).
// Los valores numericos de los enums viajan por la red: anadir siempre al final.
public enum IdMana
{
    Ninguna,
    Corona,          // G1
    Pitos,           // C1
    MediasCaras,     // P1
    LaBendita,       // J1
    OjoDeHalcon,     // M1
    Intercambio,     // M4
    Espia,           // I1
    DejeCaro,        // E1
    Redoble,         // E5
    ManoPrestada,    // H2
    LanceGordo,      // X3
    Escudo           // D1
}

public enum RarezaMana
{
    Comun,
    Rara,
    Legendaria
}

public enum DuracionMana
{
    Mano,         // solo la mano en la que se elige
    Permanente,   // hasta que termina el juego
    Guardada      // se guarda y se gasta una vez
}

public enum ObjetivoMana
{
    Ninguno,
    Rival,        // el objetivo es un jugador rival (0..3)
    Lance         // el objetivo es un lance (0 Grande, 1 Chica, 2 Pares, 3 Juego/Punto)
}

public class DefinicionMana
{
    public IdMana Id;
    public string Codigo;          // G1, C1... como en el documento de diseno
    public string Nombre;
    public RarezaMana Rareza;
    public DuracionMana Duracion;
    public ObjetivoMana Objetivo;
    public bool Global;            // afecta a toda la mesa
    public int Dial;               // el numero que ajustan las simulaciones
    public string Descripcion;
}

public static class CatalogoManasMus
{
    private static readonly DefinicionMana[] definiciones =
    {
        new() { Id = IdMana.Ninguna, Codigo = "-", Nombre = "Nada", Descripcion = "No eliges ninguna maña." },
        new() { Id = IdMana.Corona, Codigo = "G1", Nombre = "Corona", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Mano, Dial = 7,
                Descripcion = "En la Grande, tu carta más baja cuenta como un Caballo." },
        new() { Id = IdMana.Pitos, Codigo = "C1", Nombre = "Pitos", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Mano, Dial = 2,
                Descripcion = "En la Chica, tus Cuatros cuentan como Ases." },
        new() { Id = IdMana.MediasCaras, Codigo = "P1", Nombre = "Medias Caras", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Mano, Dial = 1,
                Descripcion = "Tus medias cobran 3 en vez de 2." },
        new() { Id = IdMana.LaBendita, Codigo = "J1", Nombre = "La Bendita", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Mano, Dial = 1,
                Descripcion = "Tu 31 cobra 4 en vez de 3." },
        new() { Id = IdMana.OjoDeHalcon, Codigo = "M1", Nombre = "Ojo de Halcón", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Mano, Dial = 1,
                Descripcion = "En cada descarte, antes de elegir, ves la carta de arriba del mazo." },
        new() { Id = IdMana.Intercambio, Codigo = "M4", Nombre = "Intercambio", Rareza = RarezaMana.Rara, Duracion = DuracionMana.Mano, Dial = 1,
                Descripcion = "Antes del mus, tú y tu compañero os pasáis una carta boca abajo." },
        new() { Id = IdMana.Espia, Codigo = "I1", Nombre = "Espía", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Mano, Objetivo = ObjetivoMana.Rival, Dial = 1,
                Descripcion = "Ves una carta al azar del rival que elijas." },
        new() { Id = IdMana.DejeCaro, Codigo = "E1", Nombre = "Deje Caro", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Permanente, Dial = 1,
                Descripcion = "Cuando un rival no quiere un envite tuyo, cobras 1 tanto extra (una vez por mano)." },
        new() { Id = IdMana.Redoble, Codigo = "E5", Nombre = "Redoble", Rareza = RarezaMana.Rara, Duracion = DuracionMana.Guardada, Dial = 2,
                Descripcion = "Úsala al decir «quiero»: ese envite vale el doble. No vale para órdagos." },
        new() { Id = IdMana.ManoPrestada, Codigo = "H2", Nombre = "Mano Prestada", Rareza = RarezaMana.Rara, Duracion = DuracionMana.Mano,
                Descripcion = "Cuentas como mano en todos los empates de esta mano." },
        new() { Id = IdMana.LanceGordo, Codigo = "X3", Nombre = "Lance Gordo", Rareza = RarezaMana.Rara, Duracion = DuracionMana.Mano, Objetivo = ObjetivoMana.Lance, Global = true, Dial = 2,
                Descripcion = "Eliges un lance: esta mano vale el doble (en paso, deje y querido)." },
        new() { Id = IdMana.Escudo, Codigo = "D1", Nombre = "Escudo", Rareza = RarezaMana.Comun, Duracion = DuracionMana.Guardada,
                Descripcion = "Anula la próxima maña rival que te apunte. Se gasta sola." }
    };

    public static IReadOnlyList<DefinicionMana> Todas => definiciones;

    public static DefinicionMana Definicion(IdMana id)
    {
        int i = (int)id;
        return i >= 0 && i < definiciones.Length ? definiciones[i] : definiciones[0];
    }

    public static string Nombre(IdMana id) => Definicion(id).Nombre;

    public static IEnumerable<IdMana> Elegibles()
    {
        for (int i = 1; i < definiciones.Length; i++)
            yield return definiciones[i].Id;
    }
}

public class ConfigManasMus
{
    // Opciones que ve cada jugador en la Feria. 0 = no hay Feria (las manas solo se dan a mano, para pruebas).
    public int Opciones = 3;
    // Si tu pareja va estos tantos o mas por detras, ves OpcionesRemontada en vez de Opciones.
    public int UmbralRemontada = 10;
    public int OpcionesRemontada = 4;
    public int MaxPermanentes = 2;
    // Tantos extra que las manas pueden dar a una pareja en una mano (sin contar envites queridos).
    public int TopeExtraPorMano = 4;
    public int PesoComun = 65;
    public int PesoRara = 28;
    public int PesoLegendaria = 7;
    // null = todas las del catalogo.
    public List<IdMana> Permitidas;
    // Valores de dial que sustituyen a los del catalogo.
    public Dictionary<IdMana, int> Diales = new();

    public int Dial(IdMana id) => Diales != null && Diales.TryGetValue(id, out int v) ? v : CatalogoManasMus.Definicion(id).Dial;

    public bool Permitida(IdMana id) => id != IdMana.Ninguna && (Permitidas == null || Permitidas.Contains(id));

    public int Peso(RarezaMana rareza)
    {
        switch (rareza)
        {
            case RarezaMana.Comun: return PesoComun;
            case RarezaMana.Rara: return PesoRara;
            default: return PesoLegendaria;
        }
    }

    public ConfigManasMus Copia()
    {
        ConfigManasMus c = (ConfigManasMus)MemberwiseClone();
        c.Permitidas = Permitidas == null ? null : new List<IdMana>(Permitidas);
        c.Diales = Diales == null ? new Dictionary<IdMana, int>() : new Dictionary<IdMana, int>(Diales);
        return c;
    }
}

public readonly struct ManaActivaMus
{
    public readonly IdMana Id;
    public readonly int Jugador;
    public readonly int Objetivo;

    public ManaActivaMus(IdMana id, int jugador, int objetivo = 0)
    {
        Id = id;
        Jugador = jugador;
        Objetivo = objetivo;
    }

    public DefinicionMana Definicion => CatalogoManasMus.Definicion(Id);

    public override string ToString() => "J" + Jugador + " " + TextoSinJugador();

    public string TextoSinJugador()
    {
        string texto = CatalogoManasMus.Nombre(Id);

        switch (Definicion.Objetivo)
        {
            case ObjetivoMana.Rival: return texto + " -> J" + Objetivo;
            case ObjetivoMana.Lance: return texto + " -> " + ManasMus.NombreLance(Objetivo);
            default: return texto;
        }
    }
}

public readonly struct CartaVistaMus
{
    public readonly int Jugador;   // de quien es la carta
    public readonly int Carta;

    public CartaVistaMus(int jugador, int carta)
    {
        Jugador = jugador;
        Carta = carta;
    }
}

// Lo que un jugador sabe de las manas en un momento dado.
public class ObservacionManasMus
{
    // En la Feria: las opciones que te han salido (vacia fuera de la Feria o si ya has elegido).
    public readonly List<IdMana> Opciones = new();
    // Manas de todos los jugadores que estan en juego y son publicas: las de esta mano, las
    // permanentes y las guardadas. Lo elegido en la Feria en curso no aparece hasta que eligen todos.
    public readonly List<ManaActivaMus> EnMesa = new();
    // Cartas de otros jugadores que has visto con una mana (Espia).
    public readonly List<CartaVistaMus> CartasVistas = new();
    // Ojo de Halcon: cartas de arriba del mazo, solo en tu turno de descarte.
    public readonly List<int> CartasMazoVistas = new();
    public IdMana Guardada;

    public bool Tiene(int jugador, IdMana id) => EnMesa.Exists(m => m.Jugador == jugador && m.Id == id);

    // Para mandarlo por la red: [guardada, n, opciones..., n, (id, jugador, objetivo)..., n, (jugador, carta)..., n, cartas...]
    public int[] Empaquetar()
    {
        List<int> d = new() { (int)Guardada, Opciones.Count };

        foreach (IdMana id in Opciones)
            d.Add((int)id);

        d.Add(EnMesa.Count);
        foreach (ManaActivaMus m in EnMesa)
        {
            d.Add((int)m.Id);
            d.Add(m.Jugador);
            d.Add(m.Objetivo);
        }

        d.Add(CartasVistas.Count);
        foreach (CartaVistaMus c in CartasVistas)
        {
            d.Add(c.Jugador);
            d.Add(c.Carta);
        }

        d.Add(CartasMazoVistas.Count);
        d.AddRange(CartasMazoVistas);
        return d.ToArray();
    }

    public static ObservacionManasMus Desempaquetar(int[] d)
    {
        ObservacionManasMus o = new();

        if (d == null || d.Length < 2)
            return o;

        try
        {
            int i = 0;
            o.Guardada = (IdMana)d[i++];

            for (int n = d[i++]; n > 0; n--)
                o.Opciones.Add((IdMana)d[i++]);

            for (int n = d[i++]; n > 0; n--, i += 3)
                o.EnMesa.Add(new ManaActivaMus((IdMana)d[i], d[i + 1], d[i + 2]));

            for (int n = d[i++]; n > 0; n--, i += 2)
                o.CartasVistas.Add(new CartaVistaMus(d[i], d[i + 1]));

            for (int n = d[i++]; n > 0; n--)
                o.CartasMazoVistas.Add(d[i++]);
        }
        catch (IndexOutOfRangeException)
        {
            // Datos cortados: se queda con lo que se haya podido leer.
        }

        return o;
    }
}

public static class ManasMus
{
    // Una eleccion de la Feria viaja en el Valor de la accion: id + objetivo * 256.
    public static int Codificar(IdMana id, int objetivo) => (int)id + Math.Max(0, objetivo) * 256;
    public static IdMana Mana(AccionMus accion) => (IdMana)(accion.Valor % 256);
    public static int Objetivo(AccionMus accion) => accion.Valor / 256;

    public static string NombreLance(int lance)
    {
        switch (lance)
        {
            case 0: return "Grande";
            case 1: return "Chica";
            case 2: return "Pares";
            default: return "Juego/Punto";
        }
    }
}
