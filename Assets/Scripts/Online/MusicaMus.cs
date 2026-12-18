#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using System.Collections.Generic;
using UnityEngine;

// MUSICA Y AMBIENTE (Docs/ESTILO_UI.md, apartado 8).
// Dos pistas en bucle (menu y mesa) que se pasan de una a otra con un fundido cruzado, el ambiente de la
// taberna por debajo y tres sintonias cortas (victoria, derrota y ordago) que bajan la musica mientras suenan.
// Los audios estan en Resources/UI_Tinko/Musica/ y se generan con Herramientas/AudioMus/generar.sh.
// Si falta uno, simplemente no suena.
//
// Reglas:
// - Se apaga con el chip "MUSICA" del Perfil (musica, ambiente y sintonias). Los efectos van aparte (SonidosUIMus).
// - Si el jugador ya esta escuchando su musica en el iPhone (Spotify, un podcast...), la nuestra no suena;
//   el ambiente y los efectos si.
// - Cuando alguien habla por el chat de voz, la musica baja un poco para que se le entienda.
// - Al volver a una pista sigue por donde iba, no empieza de cero.
public static class MusicaMus
{
    public enum Pista { Ninguna, Menu, Mesa }
    public enum Sintonia { Victoria, Derrota, Ordago }

    private const string ClaveActivo = "MusTinko.Musica";
    private const string Carpeta = "UI_Tinko/Musica/";

    // Volumen de cada pista y del ambiente que la acompana. En el menu el ambiente es solo un fondo lejano;
    // en la mesa estas dentro de la taberna y la musica se aparta para no tapar la partida.
    private static readonly Dictionary<Pista, (float musica, float ambiente)> Mezcla = new()
    {
        { Pista.Ninguna, (0f, 0f) },
        { Pista.Menu, (0.5f, 0.14f) },
        { Pista.Mesa, (0.3f, 0.34f) }
    };

    private static readonly Dictionary<Sintonia, float> VolumenSintonia = new()
    {
        { Sintonia.Victoria, 0.85f },
        { Sintonia.Derrota, 0.75f },
        { Sintonia.Ordago, 0.8f }
    };

    public const float SegundosFundido = 1.6f;   // cambio de pista
    public const float AtenuadoSintonia = 0.18f; // la musica se queda al 18 % mientras suena una sintonia
    public const float AtenuadoVoz = 0.5f;       // y a la mitad mientras alguien habla

    private static MotorMusicaMus motor;

    public static Pista Actual { get; private set; } = Pista.Ninguna;

    public static bool Activo
    {
        get => PlayerPrefs.GetInt(ClaveActivo, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ClaveActivo, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Se puede llamar cada fotograma: solo hace algo cuando cambia la pista.
    public static void Poner(Pista p)
    {
        if (p == Actual && motor != null)
            return;

        Actual = p;
        Motor().Cambiar(p);
    }

    public static void Tocar(Sintonia s)
    {
        if (!Activo)
            return;

        AudioClip clip = Cargar(s.ToString().ToLowerInvariant());

        if (clip != null)
            Motor().TocarSintonia(clip, VolumenSintonia[s]);
    }

    internal static (float musica, float ambiente) MezclaDe(Pista p) => Mezcla[p];

    internal static AudioClip ClipDe(Pista p) => p == Pista.Ninguna ? null : Cargar(p.ToString().ToLowerInvariant());

    internal static AudioClip ClipAmbiente() => Cargar("ambiente");

    private static readonly Dictionary<string, AudioClip> cache = new();

    private static AudioClip Cargar(string nombre)
    {
        if (!cache.TryGetValue(nombre, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(Carpeta + nombre);
            cache[nombre] = clip;   // tambien si falta, para no buscarlo cada vez
        }

        return clip;
    }

    private static MotorMusicaMus Motor()
    {
        if (motor != null)
            return motor;

        GameObject go = new("MusicaMus");
        Object.DontDestroyOnLoad(go);
        motor = go.AddComponent<MotorMusicaMus>();
        return motor;
    }

    // ------------------------------------------------------------------ musica de otras apps (iOS)

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern bool MusicaMus_OtraMusicaSonando();

    private static float siguienteConsulta;
    private static bool otraMusica;

    // Apple pide que un juego calle su banda sonora si el jugador ya oye otra cosa.
    // Se consulta como mucho cada dos segundos (puede darle al play con el juego abierto).
    public static bool OtraMusicaSonando
    {
        get
        {
            if (Time.unscaledTime >= siguienteConsulta)
            {
                siguienteConsulta = Time.unscaledTime + 2f;
                otraMusica = MusicaMus_OtraMusicaSonando();
            }

            return otraMusica;
        }
    }
#else
    public static bool OtraMusicaSonando => false;
#endif
}

// El que hace los fundidos cada fotograma (con tiempo sin escalar: el menu suena aunque el juego este en pausa).
public sealed class MotorMusicaMus : MonoBehaviour
{
    private sealed class Capa
    {
        public AudioSource Fuente;
        public MusicaMus.Pista Pista;
        public float Fundido;    // 0..1, sube o baja hacia Objetivo
        public float Objetivo;
    }

    private readonly Capa[] musica = new Capa[2];
    private readonly Dictionary<MusicaMus.Pista, float> posiciones = new();
    private AudioSource ambiente, sintonia;
    private float ambienteActual, ambienteObjetivo;
    private float atenuado = 1f;
    private float sintoniaHasta;

    private void Awake()
    {
        for (int i = 0; i < 2; i++)
            musica[i] = new Capa { Fuente = Fuente("Musica" + i, true, 0) };

        ambiente = Fuente("Ambiente", true, 10);
        sintonia = Fuente("Sintonia", false, 5);
    }

    private AudioSource Fuente(string nombre, bool bucle, int prioridad)
    {
        AudioSource f = gameObject.AddComponent<AudioSource>();
        f.name = nombre;
        f.playOnAwake = false;
        f.loop = bucle;
        f.spatialBlend = 0f;
        f.priority = prioridad;   // la musica nunca se la quitan los efectos
        f.ignoreListenerPause = true;
        f.bypassReverbZones = true;
        f.volume = 0f;
        return f;
    }

    public void Cambiar(MusicaMus.Pista p)
    {
        // La que suena se apaga despacio; la nueva entra por la otra capa, desde donde se quedo.
        foreach (Capa c in musica)
            c.Objetivo = 0f;

        AudioClip clip = MusicaMus.ClipDe(p);

        if (clip != null)
        {
            Capa libre = musica[0].Fundido <= musica[1].Fundido ? musica[0] : musica[1];
            Guardar(libre);
            libre.Pista = p;
            libre.Fuente.clip = clip;
            libre.Fuente.time = posiciones.TryGetValue(p, out float t) && t < clip.length - 1f ? t : 0f;
            libre.Fundido = 0f;
            libre.Objetivo = 1f;
            libre.Fuente.Play();
        }

        ambienteObjetivo = MusicaMus.MezclaDe(p).ambiente;

        if (ambienteObjetivo > 0f && ambiente.clip == null)
            ambiente.clip = MusicaMus.ClipAmbiente();

        if (ambiente.clip != null && !ambiente.isPlaying && ambienteObjetivo > 0f)
        {
            ambiente.time = Random.Range(0f, ambiente.clip.length * 0.9f);   // que no empiece siempre igual
            ambiente.Play();
        }
    }

    public void TocarSintonia(AudioClip clip, float volumen)
    {
        sintonia.Stop();
        sintonia.clip = clip;
        sintonia.volume = volumen;
        sintonia.Play();
        // La musica vuelve un poco antes de que acabe la cola de la sintonia.
        sintoniaHasta = Time.unscaledTime + Mathf.Max(0.5f, clip.length - 1.2f);
    }

    private void Guardar(Capa c)
    {
        if (c.Fuente.clip != null && c.Pista != MusicaMus.Pista.Ninguna)
            posiciones[c.Pista] = c.Fuente.time;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool activo = MusicaMus.Activo;
        bool otra = MusicaMus.OtraMusicaSonando;

        // Atenuacion: baja rapido (0,15 s) y vuelve despacio (1,5 s), como un tecnico de sonido.
        float objetivoAtenuado = 1f;

        if (Time.unscaledTime < sintoniaHasta)
            objetivoAtenuado = MusicaMus.AtenuadoSintonia;
        else if (VozMus.AlguienHabla)
            objetivoAtenuado = MusicaMus.AtenuadoVoz;

        float velocidad = objetivoAtenuado < atenuado ? 1f / 0.15f : 1f / 1.5f;
        atenuado = Mathf.MoveTowards(atenuado, objetivoAtenuado, velocidad * dt);

        foreach (Capa c in musica)
        {
            c.Fundido = Mathf.MoveTowards(c.Fundido, c.Objetivo, dt / MusicaMus.SegundosFundido);
            float base_ = MusicaMus.MezclaDe(c.Pista).musica;
            // Curva de potencia igual: en el cruce las dos pistas juntas no suben de volumen.
            float curva = Mathf.Sin(c.Fundido * Mathf.PI * 0.5f);
            c.Fuente.volume = activo && !otra ? base_ * curva * atenuado : 0f;

            if (c.Fundido <= 0f && c.Fuente.isPlaying)
            {
                Guardar(c);
                c.Fuente.Stop();
            }
        }

        // El ambiente tambien se aparta un poco con las sintonias, pero no se va.
        ambienteActual = Mathf.MoveTowards(ambienteActual, ambienteObjetivo, dt / MusicaMus.SegundosFundido * 0.4f);
        float ambienteAtenuado = Mathf.Lerp(0.6f, 1f, (atenuado - MusicaMus.AtenuadoSintonia) / (1f - MusicaMus.AtenuadoSintonia));
        ambiente.volume = activo ? ambienteActual * ambienteAtenuado : 0f;

        if (ambienteActual <= 0f && ambiente.isPlaying)
            ambiente.Stop();

        if (!activo && sintonia.isPlaying)
            sintonia.Stop();
    }
}
