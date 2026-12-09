using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Avisa al bajar y al soltar el dedo sobre un elemento, para animar algo que no es el propio botón
// (por ejemplo, el naipe que lo contiene). Convive con Button y BotonVivoMus en el mismo objeto.
public class AlTocarMus : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public Action AlBajar, AlSoltar;

    public void OnPointerDown(PointerEventData e) => AlBajar?.Invoke();
    public void OnPointerUp(PointerEventData e) => AlSoltar?.Invoke();
}
