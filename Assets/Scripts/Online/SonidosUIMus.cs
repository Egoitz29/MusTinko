using System.Collections.Generic;
using UnityEngine;

// SONIDOS DEL INTERFAZ (Docs/ESTILO_UI.md, apartado 7): pocos sonidos y todos de taberna.
// Cada sonido es una carpeta Resources/UI_Tinko/Sonidos/<nombre>/ con varias tomas (packs CC0 de Kenney,
// credito en CREDITOS_SONIDOS.txt). Cada vez suena una toma al azar, nunca la misma dos veces seguidas,
// y con el tono un poco cambiado (+-5 %) para que repetir el mismo boton no canse.
// Si falta una carpeta, ese sonido simplemente no suena.
public static class SonidosUIMus
{
    public enum Sonido { Madera, Carta, Moneda, Amarracos, Sordo, Exito, Turno, Reloj }

    private const string ClaveActivo = "MusTinko.SonidoUI";
    private const float VariacionTono = 0.05f;

    private static readonly Dictionary<Sonido, float> Volumenes = new()
    {
        { Sonido.Madera, 0.55f },
        { Sonido.Carta, 0.6f },
        { Sonido.Moneda, 0.5f },
        { Sonido.Amarracos, 0.7f },
        { Sonido.Sordo, 0.5f },
        { Sonido.Exito, 0.75f },
        { Sonido.Turno, 0.7f },
        { Sonido.Reloj, 0.55f }
    };

    private static readonly Dictionary<Sonido, AudioClip[]> clips = new();
    private static readonly Dictionary<Sonido, int> ultima = new();
    private static AudioSource fuente;

    public static bool Activo
    {
        get => PlayerPrefs.GetInt(ClaveActivo, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ClaveActivo, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // volumen: para bajar un sonido concreto respecto a su volumen de siempre (p. ej. las chapas de la mesa).
    public static void Tocar(Sonido s, float tono = 1f, float volumen = 1f)
    {
        if (!Activo)
            return;

        AudioClip clip = Toma(s);

        if (clip == null)
            return;

        AudioSource f = Fuente();
        f.pitch = tono * (1f + Random.Range(-VariacionTono, VariacionTono));
        f.PlayOneShot(clip, Volumenes[s] * volumen);
    }

    private static AudioClip Toma(Sonido s)
    {
        if (!clips.TryGetValue(s, out AudioClip[] tomas))
        {
            tomas = Resources.LoadAll<AudioClip>("UI_Tinko/Sonidos/" + s.ToString().ToLowerInvariant());
            clips[s] = tomas;   // tambien se guarda si falta, para no buscarlo en cada toque
        }

        if (tomas.Length == 0)
            return null;

        int anterior = ultima.TryGetValue(s, out int u) ? u : -1;
        int i = Random.Range(0, tomas.Length);

        if (tomas.Length > 1 && i == anterior)
            i = (i + 1 + Random.Range(0, tomas.Length - 1)) % tomas.Length;

        ultima[s] = i;
        return tomas[i];
    }

    private static AudioSource Fuente()
    {
        if (fuente != null)
            return fuente;

        GameObject go = new("SonidosUIMus");
        Object.DontDestroyOnLoad(go);
        fuente = go.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.ignoreListenerPause = true;   // el menu suena aunque el juego este en pausa
        return fuente;
    }
}
