using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ZONA SEGURA (iPhone con notch, Android con camara en la pantalla):
//  - Todo el interfaz cuelga de un hijo del lienzo que se ajusta a Screen.safeArea, asi nada queda
//    debajo del notch, de las esquinas redondeadas o de la barra de inicio del iPhone.
//  - Los fondos que van a pantalla completa (estirados sin margen) se alargan otra vez hasta el borde
//    para que no queden franjas a los lados.
//  - En ordenador y en moviles sin notch la zona segura es toda la pantalla y no cambia nada.
public class ZonaSeguraMus : MonoBehaviour
{
    private RectTransform zona;
    private Canvas lienzo;
    private Rect ultimaZona;
    private Vector2Int ultimaPantalla;
    private float ultimaEscala;
    private Vector2 rellenoMin, rellenoMax;
    private readonly HashSet<RectTransform> fondos = new();

    public static RectTransform Crear(Canvas canvas)
    {
        GameObject go = new("ZonaSegura", typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        ZonaSeguraMus z = canvas.gameObject.AddComponent<ZonaSeguraMus>();
        z.zona = rt;
        z.lienzo = canvas;
        z.Aplicar(true);
        return rt;
    }

    private void LateUpdate() => Aplicar(false);

    private void Aplicar(bool forzar)
    {
        if (zona == null || lienzo == null)
            return;

        Rect segura = Screen.safeArea;
        Vector2Int pantalla = new(Screen.width, Screen.height);
        float escala = Mathf.Max(0.0001f, lienzo.scaleFactor);

        if (forzar || segura != ultimaZona || pantalla != ultimaPantalla || !Mathf.Approximately(escala, ultimaEscala))
        {
            ultimaZona = segura;
            ultimaPantalla = pantalla;
            ultimaEscala = escala;

            if (pantalla.x > 0 && pantalla.y > 0)
            {
                zona.anchorMin = new Vector2(segura.xMin / pantalla.x, segura.yMin / pantalla.y);
                zona.anchorMax = new Vector2(segura.xMax / pantalla.x, segura.yMax / pantalla.y);
                zona.offsetMin = zona.offsetMax = Vector2.zero;
            }

            // Lo que hay que salirse de la zona para llegar al borde, en unidades del lienzo.
            rellenoMin = new Vector2(-segura.xMin, -segura.yMin) / escala;
            rellenoMax = new Vector2(pantalla.x - segura.xMax, pantalla.y - segura.yMax) / escala;

            foreach (RectTransform f in fondos)
                if (f != null)
                    Rellenar(f);
        }

        // Los fondos a pantalla completa que se hayan creado despues (taquilla, creador, menus...).
        for (int i = 0; i < zona.childCount; i++)
        {
            if (zona.GetChild(i) is not RectTransform hijo || fondos.Contains(hijo))
                continue;

            // Solo los que pintan algo (un fondo con imagen); los contenedores vacios se quedan dentro de la zona
            // para que lo que lleven pegado a los bordes no se meta debajo del notch.
            if (hijo.anchorMin == Vector2.zero && hijo.anchorMax == Vector2.one &&
                hijo.offsetMin == Vector2.zero && hijo.offsetMax == Vector2.zero &&
                hijo.TryGetComponent(out Image img) && img.color.a > 0.01f)
            {
                fondos.Add(hijo);
                Rellenar(hijo);
            }
        }
    }

    private void Rellenar(RectTransform f)
    {
        f.offsetMin = rellenoMin;
        f.offsetMax = rellenoMax;
    }
}
