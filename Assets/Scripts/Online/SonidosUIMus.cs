using System.Collections.Generic;
using UnityEngine;

// SONIDOS DEL INTERFAZ (Docs/ESTILO_UI.md, apartado 7): pocos sonidos y todos de taberna.
// Se cargan de Resources/UI_Tinko/Sonidos/<nombre>. Si un sonido aun no esta, simplemente no suena:
// asi el codigo puede usarlos ya y los audios se anaden despues (con licencia libre y su credito).
// Cada vez cambia un poco el tono (+-5 %) para que repetir el mismo boton no canse.
public static class SonidosUIMus
{
    public enum Sonido { Madera, Carta, Moneda, Amarracos, Sordo, Exito }

    private const string ClaveActivo = "MusTinko.SonidoUI";
    private const float VariacionTono = 0.05f;

    private static readonly Dictionary<Sonido, float> Volumenes = new()
    {
        { Sonido.Madera, 0.55f },
        { Sonido.Carta, 0.6f },
        { Sonido.Moneda, 0.5f },
        { Sonido.Amarracos, 0.7f },
        { Sonido.Sordo, 0.5f },
        { Sonido.Exito, 0.75f }
    };

    private static readonly Dictionary<Sonido, AudioClip> clips = new();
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

    public static void Tocar(Sonido s, float tono = 1f)
    {
        if (!Activo)
            return;

        AudioClip clip = Clip(s);

        if (clip == null)
            return;

        AudioSource f = Fuente();
        f.pitch = tono * (1f + Random.Range(-VariacionTono, VariacionTono));
        f.PlayOneShot(clip, Volumenes[s]);
    }

    private static AudioClip Clip(Sonido s)
    {
        if (clips.TryGetValue(s, out AudioClip c))
            return c;

        c = Resources.Load<AudioClip>("UI_Tinko/Sonidos/" + s.ToString().ToLowerInvariant());
        clips[s] = c;   // tambien se guarda si falta, para no buscarlo en cada toque
        return c;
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
