#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

// VIBRACION FINA (Docs/ESTILO_UI.md, apartado 7).
// En iPhone usa el motor de vibracion de Apple (Assets/Plugins/iOS/VibracionMus.mm): toques cortos y suaves.
// En el resto no hace nada: Handheld.Vibrate es un zumbido largo y brusco, y no se usa.
// Tambien dice si el jugador ha pedido "Reducir movimiento" en iOS, para quitar rebotes y vuelos.
public static class VibracionMus
{
    public enum Fuerza { Ligera = 0, Media = 1, Fuerte = 2 }
    public enum TipoAviso { Exito = 0, Atencion = 1, Error = 2 }

    private const string ClaveActivo = "MusTinko.VibracionUI";

    public static bool Activo
    {
        get => PlayerPrefs.GetInt(ClaveActivo, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ClaveActivo, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void VibracionMus_Impacto(int fuerza);
    [DllImport("__Internal")] private static extern void VibracionMus_Aviso(int tipo);
    [DllImport("__Internal")] private static extern void VibracionMus_Seleccion();
    [DllImport("__Internal")] private static extern bool VibracionMus_ReducirMovimiento();

    private static float siguienteConsulta;
    private static bool reducir;

    // Se consulta como mucho una vez por segundo (el jugador puede cambiarlo con el juego abierto).
    public static bool ReducirMovimiento
    {
        get
        {
            if (Time.unscaledTime >= siguienteConsulta)
            {
                siguienteConsulta = Time.unscaledTime + 1f;
                reducir = VibracionMus_ReducirMovimiento();
            }

            return reducir;
        }
    }

    public static void Impacto(Fuerza f)
    {
        if (Activo) VibracionMus_Impacto((int)f);
    }

    public static void Aviso(TipoAviso t)
    {
        if (Activo) VibracionMus_Aviso((int)t);
    }

    // Golpecito minimo, para cosas que cambian de una en una (chips, monedas que llegan).
    public static void Seleccion()
    {
        if (Activo) VibracionMus_Seleccion();
    }
#else
    public static bool ReducirMovimiento => false;
    public static void Impacto(Fuerza f) { }
    public static void Aviso(TipoAviso t) { }
    public static void Seleccion() { }
#endif
}
