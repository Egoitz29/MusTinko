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
// Las animaciones son las comunes de AnimUIMus (crecen desde el centro y respetan "Reducir movimiento").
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
    private bool hundido;

    private void Awake()
    {
        boton = GetComponent<Button>();
        imagen = GetComponent<Image>();
        rt = (RectTransform)transform;
        boton.onClick.AddListener(AlPulsar);
    }

    private void OnDisable()
    {
        // Si se oculta a mitad de animacion, que vuelva limpio.
        hundido = false;
        AnimUIMus.Restaurar(rt);
    }

    // Dorado = la accion principal de la pantalla: suena y vibra con mas cuerpo.
    private bool EsPrincipal => imagen != null && imagen.sprite != null && imagen.sprite.name.StartsWith("boton_dorado");

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left)
            return;

        if (!boton.IsInteractable())
        {
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Sordo);
            VibracionMus.Aviso(VibracionMus.TipoAviso.Error);
            AlTocarDesactivado?.Invoke();
            AnimUIMus.Sacudir(rt, AmplitudMeneo, TiempoMeneo);
            return;
        }

        hundido = true;
        VibracionMus.Impacto(VibracionMus.Fuerza.Ligera);
        AnimUIMus.Escalar(rt, EscalaHundido, TiempoHundir);
    }

    public void OnPointerUp(PointerEventData e)
    {
        // Soltar fuera del boton (no hay clic): vuelve a su tamano sin mas.
        // Si hay clic, Button llama a onClick justo despues y AlPulsar pone el rebote.
        if (!hundido)
            return;

        hundido = false;

        if (!e.eligibleForClick || !RectTransformUtility.RectangleContainsScreenPoint(rt, e.position, e.pressEventCamera))
            AnimUIMus.Escalar(rt, 1f, TiempoVolver);
    }

    private void AlPulsar()
    {
        bool principal = EsPrincipal;
        SonidosUIMus.Tocar(principal ? SonidosUIMus.Sonido.Amarracos : SonidosUIMus.Sonido.Madera);

        if (principal)
            VibracionMus.Impacto(VibracionMus.Fuerza.Media);

        // El boton puede haberse ocultado dentro del propio onClick (cambio de pantalla).
        if (isActiveAndEnabled)
            AnimUIMus.Rebotar(rt, EscalaRebote, TiempoRebote);
    }
}
