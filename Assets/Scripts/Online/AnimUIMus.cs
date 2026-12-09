using System;
using System.Collections;
using UnityEngine;

// ANIMACIONES DE INTERFAZ comunes (Docs/ESTILO_UI.md, apartado 7): una sola forma de fundir, desplazar,
// crecer, rebotar, latir, menear y girar, para que todo el menú se mueva igual.
//  - Todo va con Time.unscaledDeltaTime: funciona aunque el juego esté en pausa.
//  - Nada bloquea: una animación nueva en el mismo elemento y canal sustituye a la anterior.
//  - Escalar crece y encoge desde el centro aunque el pivote esté en una esquina.
//  - Con "Reducir movimiento" de iOS, lo que se mueve o cambia de tamaño salta a su final; los fundidos sí se ven.
//  - Si el elemento se oculta a mitad, salta a su final (nunca se queda a medias).
// Uso: AnimUIMus.Pop(insignia); AnimUIMus.Entrar(pantalla, new Vector2(40, 0)); AnimUIMus.Sacudir(campo);
public static class AnimUIMus
{
    public enum Curva { Lineal, Suave, SuaveDoble, Rebote }

    // Duraciones de la guía.
    public const float Toque = 0.12f;      // botones: 0,08–0,2 s
    public const float Pantalla = 0.2f;    // cambio de pantalla: 0,15–0,25 s
    public const float Premio = 1f;        // solo los premios llegan a 1 s

    public static bool SinMovimiento => VibracionMus.ReducirMovimiento;

    // ------------------------------------------------------------------ tamaño

    // Lleva el tamaño a "factor" veces el de reposo (1 = su tamaño normal).
    public static void Escalar(RectTransform rt, float factor, float duracion = Toque, Curva curva = Curva.Suave, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        Action final = () => { a.PonerFactor(factor); alAcabar?.Invoke(); };

        if (SinMovimiento || duracion <= 0f)
        {
            a.Parar(AnimadoUIMus.Canal.Escala);
            final();
            return;
        }

        a.Lanzar(AnimadoUIMus.Canal.Escala, Tramo(duracion, curva, a.Factor, factor, a.PonerFactor), final);
    }

    // Sube un poco por encima de su tamaño y se asienta (al soltar un botón: 1,04 → 1).
    public static void Rebotar(RectTransform rt, float pico = 1.04f, float duracion = Toque, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        Action final = () => { a.PonerFactor(1f); alAcabar?.Invoke(); };

        if (SinMovimiento)
        {
            a.Parar(AnimadoUIMus.Canal.Escala);
            final();
            return;
        }

        float subida = duracion * 0.45f;
        a.Lanzar(AnimadoUIMus.Canal.Escala, Seguidos(
            Tramo(subida, Curva.Suave, a.Factor, pico, a.PonerFactor),
            Tramo(duracion - subida, Curva.Suave, pico, 1f, a.PonerFactor)), final);
    }

    // Aparece de la nada con un pequeño pasarse (insignias, sellos): 0 → 1,2 → 1.
    public static void Pop(RectTransform rt, float pico = 1.2f, float duracion = 0.25f, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        Action final = () => { a.PonerFactor(1f); alAcabar?.Invoke(); };

        if (SinMovimiento)
        {
            a.Parar(AnimadoUIMus.Canal.Escala);
            final();
            Fundir(rt, 1f, Toque, 0f);
            return;
        }

        float subida = duracion * 0.6f;
        a.Lanzar(AnimadoUIMus.Canal.Escala, Seguidos(
            Tramo(subida, Curva.Suave, 0f, pico, a.PonerFactor),
            Tramo(duracion - subida, Curva.SuaveDoble, pico, 1f, a.PonerFactor)), final);
    }

    // Un latido suave (1 → 1,05 → 1): para decir "empieza por aquí" sin escribirlo.
    public static void Latido(RectTransform rt, float pico = 1.05f, float duracion = 0.4f, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        if (SinMovimiento)
        {
            alAcabar?.Invoke();
            return;
        }

        Action final = () => { a.PonerFactor(1f); alAcabar?.Invoke(); };
        float mitad = duracion * 0.5f;
        a.Lanzar(AnimadoUIMus.Canal.Escala, Seguidos(
            Tramo(mitad, Curva.SuaveDoble, a.Factor, pico, a.PonerFactor),
            Tramo(mitad, Curva.SuaveDoble, pico, 1f, a.PonerFactor)), final);
    }

    // ------------------------------------------------------------------ posición

    // Lleva el elemento a una posición (anchoredPosition) y lo deja ahí.
    public static void Desplazar(RectTransform rt, Vector2 destino, float duracion = Pantalla, Curva curva = Curva.Suave, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        Action final = () => { a.PonerPosBase(destino); alAcabar?.Invoke(); };

        if (SinMovimiento || duracion <= 0f)
        {
            a.Parar(AnimadoUIMus.Canal.Posicion);
            final();
            return;
        }

        Vector2 desde = a.PosBase;
        a.Lanzar(AnimadoUIMus.Canal.Posicion, Tramo(duracion, curva, 0f, 1f, k => a.PonerPosBase(Vector2.LerpUnclamped(desde, destino, k))), final);
    }

    // Entra en pantalla: llega desde "desplazamiento" unidades más allá de su sitio mientras se funde (cambio de pantalla: 40).
    public static void Entrar(RectTransform rt, Vector2 desplazamiento, float duracion = Pantalla, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        // Su sitio es donde está ahora (si ya estaba entrando, donde iba a acabar).
        a.Cortar(AnimadoUIMus.Canal.Posicion);
        Vector2 sitio = a.PosBase;

        a.Grupo.alpha = 0f;
        a.Grupo.blocksRaycasts = true;
        Fundir(rt, 1f, duracion);

        if (SinMovimiento)
        {
            alAcabar?.Invoke();
            return;
        }

        a.PonerPosBase(sitio + desplazamiento);
        Desplazar(rt, sitio, duracion, Curva.Suave, alAcabar);
    }

    // Meneo lateral que se apaga (botón desactivado, campo con error).
    public static void Sacudir(RectTransform rt, float amplitud = 10f, float duracion = 0.22f, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        Action final = () => { a.PonerMeneo(Vector2.zero); alAcabar?.Invoke(); };

        if (SinMovimiento)
        {
            a.Parar(AnimadoUIMus.Canal.Meneo);
            final();
            return;
        }

        a.Lanzar(AnimadoUIMus.Canal.Meneo, Tramo(duracion, Curva.Lineal, 0f, 1f, k =>
        {
            // Tres vaivenes que se van apagando.
            float x = Mathf.Sin(k * Mathf.PI * 6f) * amplitud * (1f - k);
            a.PonerMeneo(new Vector2(x, 0f));
        }), final);
    }

    // ------------------------------------------------------------------ giro

    // Gira hasta "grados" en Z (enderezar un naipe: hasta 0).
    public static void Girar(RectTransform rt, float grados, float duracion = Toque, Curva curva = Curva.Suave, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        Action final = () => { a.PonerGiro(grados); alAcabar?.Invoke(); };

        if (SinMovimiento || duracion <= 0f)
        {
            a.Parar(AnimadoUIMus.Canal.Giro);
            final();
            return;
        }

        float desde = Mathf.DeltaAngle(0f, rt.localEulerAngles.z);
        a.Lanzar(AnimadoUIMus.Canal.Giro, Tramo(duracion, curva, desde, grados, a.PonerGiro), final);
    }

    // ------------------------------------------------------------------ volteo

    // Voltea como un naipe: se estrecha hasta el canto, "alMedio" cambia la cara que se ve y se abre de nuevo.
    // Con "Reducir movimiento" cambia de cara sin girar. alMedio y alAcabar se llaman siempre una sola vez.
    public static void Voltear(RectTransform rt, Action alMedio, float duracion = 0.26f, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);

        if (a == null)
        {
            alMedio?.Invoke();
            alAcabar?.Invoke();
            return;
        }

        bool girado = false;
        Action medio = () =>
        {
            if (girado) return;
            girado = true;
            alMedio?.Invoke();
        };
        Action final = () => { medio(); a.PonerVolteo(1f); alAcabar?.Invoke(); };

        if (SinMovimiento || duracion <= 0f)
        {
            a.Parar(AnimadoUIMus.Canal.Volteo);
            final();
            return;
        }

        a.Lanzar(AnimadoUIMus.Canal.Volteo, Seguidos(
            Tramo(duracion * 0.5f, Curva.Lineal, 1f, 0f, a.PonerVolteo),
            Llamar(medio),
            Tramo(duracion * 0.5f, Curva.Suave, 0f, 1f, a.PonerVolteo)), final);
    }

    private static IEnumerator Llamar(Action accion)
    {
        accion();
        yield break;
    }

    // ------------------------------------------------------------------ transparencia

    // Funde el elemento (y todo lo que tiene dentro) hasta "alfa". Con "desde" se fija el punto de partida.
    // Se ve siempre, también con "Reducir movimiento".
    public static void Fundir(RectTransform rt, float alfa, float duracion = Pantalla, float desde = -1f, Action alAcabar = null)
    {
        AnimadoUIMus a = Animado(rt);
        if (a == null) return;

        CanvasGroup g = a.Grupo;
        if (desde >= 0f)
            g.alpha = desde;

        Action final = () => { g.alpha = alfa; alAcabar?.Invoke(); };

        if (duracion <= 0f)
        {
            a.Parar(AnimadoUIMus.Canal.Alfa);
            final();
            return;
        }

        a.Lanzar(AnimadoUIMus.Canal.Alfa, Tramo(duracion, Curva.Lineal, g.alpha, alfa, v => g.alpha = v), final);
    }

    // Se funde y, al acabar, se desactiva (la pantalla que sale).
    public static void Salir(RectTransform rt, float duracion = Pantalla, Action alAcabar = null)
    {
        // Mientras se va, ya no se puede tocar: los toques pasan a lo que entra.
        AnimadoUIMus a = Animado(rt);
        if (a != null) a.Grupo.blocksRaycasts = false;

        Fundir(rt, 0f, duracion, -1f, () =>
        {
            rt.gameObject.SetActive(false);

            if (rt.TryGetComponent(out CanvasGroup g))
            {
                g.alpha = 1f;
                g.blocksRaycasts = true;
            }

            alAcabar?.Invoke();
        });
    }

    // ------------------------------------------------------------------ otros

    // Para todo y lo deja en su tamaño y sitio de reposo, sin animar.
    public static void Restaurar(RectTransform rt)
    {
        if (rt != null && rt.TryGetComponent(out AnimadoUIMus a))
            a.Restaurar();
    }

    public static float Evaluar(Curva curva, float t)
    {
        t = Mathf.Clamp01(t);

        switch (curva)
        {
            case Curva.Suave:
                return 1f - (1f - t) * (1f - t);                          // sale rápido y frena al llegar
            case Curva.SuaveDoble:
                return t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
            case Curva.Rebote:
                const float c = 1.7f;                                    // se pasa un poco y vuelve
                float u = t - 1f;
                return 1f + (c + 1f) * u * u * u + c * u * u;
            default:
                return t;
        }
    }

    private static AnimadoUIMus Animado(RectTransform rt)
    {
        if (rt == null)
            return null;

        AnimadoUIMus a = rt.TryGetComponent(out AnimadoUIMus hay) ? hay : rt.gameObject.AddComponent<AnimadoUIMus>();
        a.Sincronizar();
        return a;
    }

    // Un tramo de "desde" a "hasta" con su curva, llamando a poner() cada fotograma.
    private static IEnumerator Tramo(float duracion, Curva curva, float desde, float hasta, Action<float> poner)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            poner(Mathf.LerpUnclamped(desde, hasta, Evaluar(curva, t / duracion)));
            yield return null;
        }

        poner(hasta);
    }

    private static IEnumerator Seguidos(params IEnumerator[] tramos)
    {
        foreach (IEnumerator tramo in tramos)
            while (tramo.MoveNext())
                yield return tramo.Current;
    }
}
