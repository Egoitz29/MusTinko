using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// BOTON VIVO: que cada toque se sienta (Docs/ESTILO_UI.md, apartado 7).
//  - Al bajar el dedo el boton se hunde (0,94) y da un toque ligero de vibracion.
//  - Al pulsarlo de verdad rebota (1,04 -> 1), suena a madera (o a amarracos si es el dorado) y,
//    si es el dorado, vibra con mas cuerpo.
//  - Si arrastras fuera y sueltas, vuelve a su tamano sin hacer nada.
//  - Si esta desactivado, se menea de lado con un golpe sordo y vibracion de error (y avisa por AlTocarDesactivado).
// Se anade solo dentro de Boton(), asi que cualquier boton nuevo ya responde.
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class BotonVivoMus : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private const float EscalaHundido = 0.94f;
    private const float EscalaRebote = 1.04f;
    private const float TiempoHundir = 0.05f;
    private const float TiempoRebote = 0.12f;
    private const float TiempoVolver = 0.08f;
    private const float TiempoMeneo = 0.22f;
    private const float AmplitudMeneo = 10f;

    // Para que quien crea el boton explique por que no se puede pulsar (p. ej. "SIN MONEDAS").
    public System.Action AlTocarDesactivado;

    private Button boton;
    private Image imagen;
    private RectTransform rt;
    private Vector3 escalaBase = Vector3.one;
    private Coroutine anim;
    private bool hundido;

    // Mientras dura la animacion el pivote pasa al centro para que encoja sobre si mismo
    // (los botones del menu llevan el pivote arriba a la izquierda); al acabar se deja como estaba.
    private bool pivoteCambiado;
    private Vector2 pivoteOriginal;
    private Vector2 posicionOriginal;

    private void Awake()
    {
        boton = GetComponent<Button>();
        imagen = GetComponent<Image>();
        rt = (RectTransform)transform;
        escalaBase = rt.localScale;
        boton.onClick.AddListener(AlPulsar);
    }

    private void OnDisable()
    {
        // Si se oculta a mitad de animacion, que vuelva limpio.
        if (anim != null)
            StopCoroutine(anim);

        anim = null;
        hundido = false;
        Restaurar();
    }

    // Dorado = la accion principal de la pantalla: suena y vibra con mas cuerpo.
    private bool EsPrincipal => imagen != null && imagen.sprite != null && imagen.sprite.name.StartsWith("boton_dorado");

    private static bool SinMovimiento => VibracionMus.ReducirMovimiento;

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left)
            return;

        if (!boton.IsInteractable())
        {
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Sordo);
            VibracionMus.Aviso(VibracionMus.TipoAviso.Error);
            AlTocarDesactivado?.Invoke();

            if (!SinMovimiento)
                Animar(Menear());

            return;
        }

        hundido = true;
        VibracionMus.Impacto(VibracionMus.Fuerza.Ligera);

        if (!SinMovimiento)
            Animar(EscalarA(EscalaHundido, TiempoHundir, false));
    }

    public void OnPointerUp(PointerEventData e)
    {
        // Soltar fuera del boton (no hay clic): vuelve a su tamano sin mas.
        // Si hay clic, Button llama a onClick justo despues y AlPulsar pone el rebote.
        if (!hundido)
            return;

        hundido = false;

        if (!SinMovimiento && !e.eligibleForClick)
            Animar(EscalarA(1f, TiempoVolver, true));
        else if (!SinMovimiento && !RectTransformUtility.RectangleContainsScreenPoint(rt, e.position, e.pressEventCamera))
            Animar(EscalarA(1f, TiempoVolver, true));
    }

    private void AlPulsar()
    {
        bool principal = EsPrincipal;
        SonidosUIMus.Tocar(principal ? SonidosUIMus.Sonido.Amarracos : SonidosUIMus.Sonido.Madera);

        if (principal)
            VibracionMus.Impacto(VibracionMus.Fuerza.Media);

        // El boton puede haberse ocultado dentro del propio onClick (cambio de pantalla).
        if (!SinMovimiento && isActiveAndEnabled)
            Animar(Rebotar());
    }

    // ------------------------------------------------------------------ animaciones

    private void Animar(IEnumerator rutina)
    {
        if (!isActiveAndEnabled)
            return;

        if (anim != null)
            StopCoroutine(anim);

        PivoteAlCentro();
        anim = StartCoroutine(rutina);
    }

    private IEnumerator EscalarA(float destino, float duracion, bool restaurarAlAcabar)
    {
        float desde = rt.localScale.x / Mathf.Max(0.0001f, escalaBase.x);

        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            Poner(Mathf.Lerp(desde, destino, Suave(t / duracion)));
            yield return null;
        }

        Poner(destino);
        anim = null;

        if (restaurarAlAcabar)
            Restaurar();
    }

    private IEnumerator Rebotar()
    {
        // Del hundido (o de donde este) sube un poco por encima y se asienta.
        float desde = rt.localScale.x / Mathf.Max(0.0001f, escalaBase.x);
        float subida = TiempoRebote * 0.45f;

        for (float t = 0f; t < subida; t += Time.unscaledDeltaTime)
        {
            Poner(Mathf.Lerp(desde, EscalaRebote, Suave(t / subida)));
            yield return null;
        }

        float bajada = TiempoRebote - subida;

        for (float t = 0f; t < bajada; t += Time.unscaledDeltaTime)
        {
            Poner(Mathf.Lerp(EscalaRebote, 1f, Suave(t / bajada)));
            yield return null;
        }

        anim = null;
        Restaurar();
    }

    private IEnumerator Menear()
    {
        Vector2 centro = rt.anchoredPosition;

        for (float t = 0f; t < TiempoMeneo; t += Time.unscaledDeltaTime)
        {
            float k = t / TiempoMeneo;
            // Tres vaivenes que se van apagando.
            float x = Mathf.Sin(k * Mathf.PI * 6f) * AmplitudMeneo * (1f - k);
            rt.anchoredPosition = centro + new Vector2(x, 0f);
            yield return null;
        }

        rt.anchoredPosition = centro;
        anim = null;
        Restaurar();
    }

    private void Poner(float factor) => rt.localScale = escalaBase * factor;

    private static float Suave(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);   // sale rapido y frena al llegar
    }

    // ------------------------------------------------------------------ pivote

    private void PivoteAlCentro()
    {
        if (pivoteCambiado)
            return;

        Vector2 centro = new(0.5f, 0.5f);
        pivoteOriginal = rt.pivot;
        posicionOriginal = rt.anchoredPosition;

        if (pivoteOriginal == centro)
            return;

        Vector2 tam = rt.rect.size;
        rt.pivot = centro;
        rt.anchoredPosition = posicionOriginal + Vector2.Scale(centro - pivoteOriginal, tam);
        pivoteCambiado = true;
    }

    private void Restaurar()
    {
        if (rt == null)
            return;

        rt.localScale = escalaBase;

        if (!pivoteCambiado)
            return;

        rt.pivot = pivoteOriginal;
        rt.anchoredPosition = posicionOriginal;
        pivoteCambiado = false;
    }
}
