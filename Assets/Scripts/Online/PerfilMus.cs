using System;
using System.Collections.Generic;
using UnityEngine;

// PERFIL DEL JUGADOR (guardado en este aparato, como las monedas)
//  - Copas y rangos (Bronce, Plata, Oro, Platino, Diamante): se ganan al ganar y se pierden al perder.
//    Con al menos otra persona en la mesa: +30 / -15. Solo contra bots: +10 / -5 (para practicar, no para subir).
//  - Estadisticas: partidas, victorias, ordagos, racha, lances ganados, monedas ganadas.
//  - Pareja favorita, ultimas partidas.
//  - Reto de la semana (ganar 5 partidas) y puntos para la clasificacion:
//    3 por victoria y 1 por partida, solo en partidas con al menos 2 personas (contra bots no cuenta).
public static class PerfilMus
{
    private const string Clave = "MusTinko_Perfil";
    public const int RetoVictorias = 5;
    public const int PremioReto = 300;

    [Serializable]
    public class PartidaGuardada
    {
        public bool Ganada;
        public bool Ordago;
        public string Con = "";
        public string Contra = "";
        public int Nos;
        public int Ellos;
        public int CopasCambio;
        public long Fecha;
    }

    [Serializable]
    public class Pareja
    {
        public string Nombre = "";
        public int Partidas;
        public int Ganadas;
    }

    [Serializable]
    private class Datos
    {
        public int Partidas, Ganadas, OrdagosGanados, Racha, MejorRacha, Xp, Copas, Senas, MonedasGanadas, Remontadas, PartidasLlenas;
        public int[] Lances = new int[5];
        public int Semana = -1, GanadasSemana, PuntosSemana, PuntosTotal;
        public bool RetoReclamado, Tuvo31, TuvoDuplesReyes;
        public List<PartidaGuardada> Ultimas = new();
        public List<Pareja> Parejas = new();
    }

    public class Rango
    {
        public string Nombre;
        public int Desde;      // copas que hacen falta para llegar
        public Color Color;
    }

    // Copas por partida.
    public const int CopasGanarConPersonas = 30, CopasPerderConPersonas = 15;
    public const int CopasGanarContraBots = 10, CopasPerderContraBots = 5;

    public static readonly Rango[] Rangos =
    {
        new() { Nombre = "Bronce", Desde = 0, Color = new Color(0.80f, 0.50f, 0.25f) },
        new() { Nombre = "Plata", Desde = 300, Color = new Color(0.78f, 0.80f, 0.84f) },
        new() { Nombre = "Oro", Desde = 800, Color = new Color(0.96f, 0.77f, 0.25f) },
        new() { Nombre = "Platino", Desde = 1500, Color = new Color(0.50f, 0.86f, 0.84f) },
        new() { Nombre = "Diamante", Desde = 2500, Color = new Color(0.55f, 0.76f, 1f) },
    };

    public static event Action Cambio;

    private static Datos datos;

    private static Datos D
    {
        get
        {
            if (datos != null)
                return datos;

            try
            {
                string json = PlayerPrefs.GetString(Clave, "");
                datos = string.IsNullOrEmpty(json) ? new Datos() : JsonUtility.FromJson<Datos>(json) ?? new Datos();
            }
            catch (Exception)
            {
                datos = new Datos();
            }

            if (datos.Lances == null || datos.Lances.Length != 5) datos.Lances = new int[5];
            datos.Ultimas ??= new List<PartidaGuardada>();
            datos.Parejas ??= new List<Pareja>();
            ComprobarSemana(datos);
            return datos;
        }
    }

    private static void Guardar()
    {
        try
        {
            PlayerPrefs.SetString(Clave, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }
        catch (Exception)
        {
        }

        Cambio?.Invoke();
    }

    // ---------------------------------------------------------------- semana

    public static int SemanaActual => (int)((DateTime.UtcNow.Date - new DateTime(2024, 1, 1)).TotalDays / 7);   // empieza en lunes

    private static void ComprobarSemana(Datos d)
    {
        int semana = SemanaActual;

        if (d.Semana == semana)
            return;

        d.Semana = semana;
        d.GanadasSemana = 0;
        d.PuntosSemana = 0;
        d.RetoReclamado = false;
    }

    public static TimeSpan QuedaSemana
    {
        get
        {
            DateTime inicio = new DateTime(2024, 1, 1).AddDays((SemanaActual + 1) * 7);
            return inicio - DateTime.UtcNow;
        }
    }

    // ---------------------------------------------------------------- lectura

    public static int Partidas => D.Partidas;
    public static int Ganadas => D.Ganadas;
    public static int PorcentajeVictorias => D.Partidas == 0 ? 0 : Mathf.RoundToInt(100f * D.Ganadas / D.Partidas);
    public static int OrdagosGanados => D.OrdagosGanados;
    public static int MejorRacha => D.MejorRacha;
    public static int MonedasGanadas => D.MonedasGanadas;
    public static int GanadasSemana { get { ComprobarSemana(D); return D.GanadasSemana; } }
    public static int PuntosSemana { get { ComprobarSemana(D); return D.PuntosSemana; } }
    public static int PuntosTotal => D.PuntosTotal;
    public static IReadOnlyList<PartidaGuardada> Ultimas => D.Ultimas;

    public static string LanceFavorito
    {
        get
        {
            string[] nombres = { "Grande", "Chica", "Pares", "Juego", "Punto" };
            int mejor = 0;

            for (int i = 1; i < 5; i++)
                if (D.Lances[i] > D.Lances[mejor])
                    mejor = i;

            return D.Lances[mejor] == 0 ? "-" : nombres[mejor];
        }
    }

    public static int Copas => D.Copas;

    public static int IndiceRango(int copas)
    {
        int i = 0;
        while (i + 1 < Rangos.Length && copas >= Rangos[i + 1].Desde) i++;
        return i;
    }

    public static Rango RangoActual => Rangos[IndiceRango(D.Copas)];

    // null si ya estas en el rango maximo.
    public static Rango RangoSiguiente
    {
        get
        {
            int i = IndiceRango(D.Copas);
            return i + 1 < Rangos.Length ? Rangos[i + 1] : null;
        }
    }

    // De 0 a 1: lo que llevas del rango actual hasta el siguiente.
    public static float ProgresoRango
    {
        get
        {
            Rango siguiente = RangoSiguiente;
            if (siguiente == null) return 1f;
            Rango actual = RangoActual;
            return Mathf.Clamp01((float)(D.Copas - actual.Desde) / (siguiente.Desde - actual.Desde));
        }
    }

    public static string TextoRango
    {
        get
        {
            Rango siguiente = RangoSiguiente;
            return MonederoMus.Formato(D.Copas) + " copas" +
                   (siguiente == null ? "  ·  ¡rango maximo!" : "  ·  faltan " + MonederoMus.Formato(siguiente.Desde - D.Copas) + " para " + siguiente.Nombre);
        }
    }

    public static string Titulo =>
        D.OrdagosGanados >= 10 ? "Rey del ordago" :
        D.Ganadas >= 50 ? "Veterano de la taberna" :
        D.Ganadas >= 10 ? "Buena mano" : "Aprendiz de mus";

    public static Pareja ParejaFavorita
    {
        get
        {
            Pareja mejor = null;

            foreach (Pareja p in D.Parejas)
                if (mejor == null || p.Partidas > mejor.Partidas)
                    mejor = p;

            return mejor;
        }
    }

    // ---------------------------------------------------------------- reto de la semana

    public static bool RetoCumplido => GanadasSemana >= RetoVictorias;
    public static bool RetoReclamado { get { ComprobarSemana(D); return D.RetoReclamado; } }

    public static bool ReclamarReto()
    {
        if (!RetoCumplido || RetoReclamado)
            return false;

        D.RetoReclamado = true;
        MonederoMus.Cobrar(PremioReto);
        Guardar();
        return true;
    }

    // ---------------------------------------------------------------- registrar

    public struct Resumen
    {
        public bool Ganada;
        public bool PorOrdago;
        public int Nos;
        public int Ellos;
        public string Companero;
        public bool CompaneroHumano;
        public string Rivales;
        public int Humanos;
        public int PeorDiferencia;   // lo maximo que se ha ido perdiendo durante la partida
        public int MonedasGanadas;
    }

    // Copas ganadas (o perdidas, en negativo) en la ultima partida registrada.
    public static int UltimoCambioCopas { get; private set; }

    public static void RegistrarPartida(Resumen r)
    {
        Datos d = D;
        ComprobarSemana(d);

        d.Partidas++;

        // Copas: con otra persona en la mesa cuentan mas que solo contra bots. Nunca bajan de 0.
        bool conPersonas = r.Humanos >= 2;
        int antes = d.Copas;
        d.Copas = Mathf.Max(0, d.Copas + (r.Ganada
            ? (conPersonas ? CopasGanarConPersonas : CopasGanarContraBots)
            : -(conPersonas ? CopasPerderConPersonas : CopasPerderContraBots)));
        UltimoCambioCopas = d.Copas - antes;

        if (r.Ganada)
        {
            d.Ganadas++;
            d.GanadasSemana++;
            d.Racha++;
            d.MejorRacha = Mathf.Max(d.MejorRacha, d.Racha);

            if (r.PorOrdago)
                d.OrdagosGanados++;

            if (r.PeorDiferencia >= 20)
                d.Remontadas++;
        }
        else
        {
            d.Racha = 0;
        }

        d.MonedasGanadas += Mathf.Max(0, r.MonedasGanadas);

        if (r.Humanos >= 4)
            d.PartidasLlenas++;

        // Clasificacion: solo cuenta si habia al menos 2 personas.
        if (r.Humanos >= 2)
        {
            int puntos = 1 + (r.Ganada ? 3 : 0);
            d.PuntosSemana += puntos;
            d.PuntosTotal += puntos;
        }

        if (r.CompaneroHumano && !string.IsNullOrEmpty(r.Companero))
        {
            Pareja p = d.Parejas.Find(x => x.Nombre == r.Companero);

            if (p == null)
            {
                p = new Pareja { Nombre = r.Companero };
                d.Parejas.Add(p);
            }

            p.Partidas++;
            if (r.Ganada) p.Ganadas++;
        }

        d.Ultimas.Insert(0, new PartidaGuardada
        {
            Ganada = r.Ganada,
            Ordago = r.PorOrdago,
            Con = "Con " + (r.CompaneroHumano ? r.Companero : "un bot"),
            Contra = "contra " + r.Rivales,
            Nos = r.Nos,
            Ellos = r.Ellos,
            CopasCambio = UltimoCambioCopas,
            Fecha = DateTime.UtcNow.Ticks
        });

        while (d.Ultimas.Count > 10)
            d.Ultimas.RemoveAt(d.Ultimas.Count - 1);

        Guardar();
    }

    // Al acabar cada mano: lances que ha ganado tu pareja con las cartas (0 grande ... 4 punto) y tu mano.
    public static void RegistrarMano(bool[] lancesGanados, EvaluadorManoMus.Resultado mia)
    {
        Datos d = D;

        for (int i = 0; i < 5 && lancesGanados != null && i < lancesGanados.Length; i++)
            if (lancesGanados[i])
                d.Lances[i]++;

        if (mia != null)
        {
            if (mia.PuntosJuego == 31)
                d.Tuvo31 = true;

            if (mia.Pares == EvaluadorManoMus.TipoPares.Duples && mia.RangosOrdenados != null && mia.RangosOrdenados.Length == 4 &&
                Array.TrueForAll(mia.RangosOrdenados, r => r == mia.RangosOrdenados[0]) && mia.RangosOrdenados[0] == 8)
                d.TuvoDuplesReyes = true;
        }

        Guardar();
    }

    public static void RegistrarSena()
    {
        D.Senas++;
        Guardar();
    }

    public static string Hace(long ticks)
    {
        if (ticks <= 0)
            return "";

        TimeSpan t = DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc);

        if (t.TotalMinutes < 60) return "hace " + Mathf.Max(1, (int)t.TotalMinutes) + " min";
        if (t.TotalHours < 24) return "hace " + (int)t.TotalHours + " h";
        if (t.TotalDays < 2) return "ayer";
        return "hace " + (int)t.TotalDays + " dias";
    }
}
