using System;
using System.Collections;
using UnityEngine;

// Lo que AnimUIMus pone en cada elemento que anima: guarda su tamaño y posición "de reposo"
// y junta lo que hace cada animación (escala, posición, meneo, giro, transparencia) sin que se pisen.
// No se añade a mano: lo pone AnimUIMus la primera vez que anima algo.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class AnimadoUIMus : MonoBehaviour
{
    public enum Canal { Escala, Posicion, Meneo, Giro, Alfa, Volteo }
    private const int NumCanales = 6;

    private RectTransform rt;
    private CanvasGroup grupo;

    private Vector3 escalaReposo = Vector3.one;
    private Vector2 posBase;
    private float factor = 1f;
    private float volteo = 1f; // ancho al voltear (1 → 0 → 1), solo en X
    private Vector2 meneo;

    private readonly Coroutine[] rutinas = new Coroutine[NumCanales];
    private readonly Action[] alCortar = new Action[NumCanales];

    public RectTransform Rt => rt;
    public float Factor => factor;
    public Vector2 PosBase => posBase;

    private void Awake() => Iniciar();

    // También se llama a mano: si el objeto aún no se ha activado nunca, Awake no ha corrido.
    private void Iniciar()
    {
        if (rt != null)
            return;

        rt = (RectTransform)transform;
        escalaReposo = rt.localScale;
        posBase = rt.anchoredPosition;
    }

    private void OnDisable()
    {
        // Si se oculta a mitad, cada animación salta a su final: nada se queda a medias.
        for (int i = 0; i < NumCanales; i++)
            Cortar((Canal)i);
    }

    private bool AlgoEnMarcha()
    {
        foreach (Coroutine c in rutinas)
            if (c != null)
                return true;

        return false;
    }

    // Si no hay nada animándose, la posición puede haberla cambiado el código o un layout: se coge la de ahora.
    public void Sincronizar()
    {
        Iniciar();

        if (AlgoEnMarcha())
            return;

        meneo = Vector2.zero;
        posBase = rt.anchoredPosition - Compensacion();
    }

    // Cuánto hay que mover el elemento para que crezca o encoja desde su centro y no desde su pivote.
    private Vector2 Compensacion()
    {
        Vector2 tam = Vector2.Scale(rt.rect.size, escalaReposo);
        Vector2 f = new(factor * volteo, factor);
        return Vector2.Scale(Vector2.Scale(new Vector2(0.5f, 0.5f) - rt.pivot, tam), Vector2.one - f);
    }

    private void Aplicar()
    {
        Vector3 escala = escalaReposo * factor;
        escala.x *= volteo;
        rt.localScale = escala;
        rt.anchoredPosition = posBase + Compensacion() + meneo;
    }

    // ------------------------------------------------------------------ lo que usa AnimUIMus

    public void PonerFactor(float f) { factor = f; Aplicar(); }
    public void PonerPosBase(Vector2 p) { posBase = p; Aplicar(); }
    public void PonerMeneo(Vector2 m) { meneo = m; Aplicar(); }
    public void PonerVolteo(float v) { volteo = v; Aplicar(); }
    public void PonerGiro(float grados) => rt.localEulerAngles = new Vector3(0f, 0f, grados);

    public CanvasGroup Grupo
    {
        get
        {
            if (grupo == null && !TryGetComponent(out grupo))
                grupo = gameObject.AddComponent<CanvasGroup>();

            return grupo;
        }
    }

    // Arranca una animación en un canal: la que hubiera en ese canal se para donde esté y sigue desde ahí.
    // "final" deja el elemento como al acabar, por si se oculta antes de tiempo.
    public void Lanzar(Canal canal, IEnumerator rutina, Action final)
    {
        Parar(canal);

        if (!isActiveAndEnabled)
        {
            final?.Invoke();
            return;
        }

        int i = (int)canal;
        alCortar[i] = final;
        rutinas[i] = StartCoroutine(Envolver(canal, rutina));
    }

    private IEnumerator Envolver(Canal canal, IEnumerator rutina)
    {
        while (rutina.MoveNext())
            yield return rutina.Current;

        // Al acabar por sí sola también se llama a su final (con el "alAcabar" de quien la lanzó).
        // Se limpia antes, por si ese final lanza otra animación en el mismo canal.
        int i = (int)canal;
        Action final = alCortar[i];
        rutinas[i] = null;
        alCortar[i] = null;
        final?.Invoke();
    }

    // Para la animación de un canal donde esté, sin saltar a su final (porque la sustituye otra).
    public void Parar(Canal canal)
    {
        int i = (int)canal;

        if (rutinas[i] != null)
            StopCoroutine(rutinas[i]);

        rutinas[i] = null;
        alCortar[i] = null;
    }

    // Para la animación de un canal y la deja como al final.
    public void Cortar(Canal canal)
    {
        int i = (int)canal;

        if (rutinas[i] != null)
            StopCoroutine(rutinas[i]);

        rutinas[i] = null;
        Action final = alCortar[i];
        alCortar[i] = null;
        final?.Invoke();
    }

    // Vuelve al tamaño y sitio de reposo, sin animar.
    public void Restaurar()
    {
        Iniciar();

        for (int i = 0; i < NumCanales; i++)
        {
            if (rutinas[i] != null)
                StopCoroutine(rutinas[i]);

            rutinas[i] = null;
            alCortar[i] = null;
        }

        factor = 1f;
        volteo = 1f;
        meneo = Vector2.zero;
        Aplicar();
    }
}
