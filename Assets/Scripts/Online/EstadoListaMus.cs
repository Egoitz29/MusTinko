using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ESTADO DE UNA LISTA DEL MENÚ cuando no hay filas que enseñar (Docs/ESTILO_UI.md, apartado 7):
//  - Cargando: tres cartas boca abajo que se barajan (la de abajo sale por un lado y vuelve encima).
//  - Vacío: el icono de la pantalla, apagado, y una frase que dice qué hacer.
//  - Error: el mismo icono en color de aviso y el mensaje.
// Va en la caja del texto informativo de la lista; el dibujo se pone encima y el texto baja.
public enum EstadoLista { Nada, Cargando, Vacio, Error }

public class EstadoListaMus : MonoBehaviour
{
    private const float AltoDibujo = 104f, Hueco = 16f;
    private const float Vuelta = 0.55f;   // segundos que tarda en pasar una carta de abajo arriba

    private TextMeshProUGUI texto;
    private RectTransform dibujo, baraja;
    private Image icono;
    private readonly RectTransform[] cartas = new RectTransform[3];
    private EstadoLista estado = (EstadoLista)(-1);
    private float inicio;
    private int vueltaActual = -1;
    private RectTransform cartaQueSeMueve;
    private bool yaEncima;

    public static EstadoListaMus Crear(TextMeshProUGUI texto, IconoMus icono, Sprite dorso)
    {
        RectTransform caja = (RectTransform)texto.transform.parent;
        EstadoListaMus e = caja.gameObject.AddComponent<EstadoListaMus>();
        e.texto = texto;

        e.dibujo = Nuevo("Dibujo", caja, new Vector2(240f, AltoDibujo));
        e.dibujo.anchorMin = e.dibujo.anchorMax = e.dibujo.pivot = new Vector2(0.5f, 1f);
        e.dibujo.anchoredPosition = Vector2.zero;

        e.icono = Nuevo("Icono", e.dibujo, new Vector2(88f, 88f)).gameObject.AddComponent<Image>();
        e.icono.sprite = IconosMus.Sprite(icono);
        e.icono.raycastTarget = false;

        e.baraja = Nuevo("Baraja", e.dibujo, new Vector2(240f, AltoDibujo));

        for (int i = 0; i < e.cartas.Length; i++)
        {
            e.cartas[i] = Nuevo("Carta", e.baraja, new Vector2(62f, 90f));
            Image img = e.cartas[i].gameObject.AddComponent<Image>();
            img.sprite = dorso;
            img.preserveAspect = true;
            img.color = dorso != null ? Color.white : PaletaMus.CremaApagada;
            img.raycastTarget = false;
        }

        e.Poner(EstadoLista.Nada, "");
        return e;
    }

    // Se puede llamar cada vez que se refresca la lista: solo cambia el dibujo cuando cambia el estado.
    public void Poner(EstadoLista nuevo, string frase)
    {
        texto.text = frase;

        if (nuevo == estado)
            return;

        estado = nuevo;
        inicio = Time.unscaledTime;
        vueltaActual = -1;

        bool conDibujo = nuevo != EstadoLista.Nada;
        dibujo.gameObject.SetActive(conDibujo);
        icono.gameObject.SetActive(nuevo == EstadoLista.Vacio || nuevo == EstadoLista.Error);
        baraja.gameObject.SetActive(nuevo == EstadoLista.Cargando);
        icono.color = nuevo == EstadoLista.Error ? PaletaMus.Aviso : new Color(PaletaMus.CremaApagada.r, PaletaMus.CremaApagada.g, PaletaMus.CremaApagada.b, 0.7f);

        RectTransform rt = texto.rectTransform;
        rt.offsetMax = new Vector2(rt.offsetMax.x, conDibujo ? -(AltoDibujo + Hueco) : 0f);

        if (conDibujo)
        {
            AnimUIMus.Fundir(dibujo, 1f, AnimUIMus.Pantalla, 0f);
            ColocarCartas(0f);
        }
    }

    private void Update()
    {
        if (estado != EstadoLista.Cargando || AnimUIMus.SinMovimiento)
            return;

        float t = Time.unscaledTime - inicio;
        int vuelta = (int)(t / Vuelta);

        if (vuelta != vueltaActual)
        {
            vueltaActual = vuelta;
            cartaQueSeMueve = (RectTransform)baraja.GetChild(0);
            yaEncima = false;
        }

        float p = t / Vuelta - vuelta;

        // A mitad de camino, fuera del mazo, pasa a estar encima de las demás.
        if (!yaEncima && p >= 0.5f)
        {
            yaEncima = true;
            cartaQueSeMueve.SetAsLastSibling();
        }

        ColocarCartas(p);
    }

    // Cada carta se coloca según su altura en el mazo; la que se baraja sale por la derecha en arco.
    private void ColocarCartas(float p)
    {
        for (int i = 0; i < baraja.childCount; i++)
        {
            RectTransform c = (RectTransform)baraja.GetChild(i);
            float k = i - 1f;
            Vector2 pos = new(k * 5f, -AltoDibujo * 0.5f + k * 3f);
            float giro = k * -5f;

            if (c == cartaQueSeMueve && estado == EstadoLista.Cargando && !AnimUIMus.SinMovimiento)
            {
                float arco = Mathf.Sin(p * Mathf.PI);
                pos += new Vector2(arco * 74f, arco * 8f);
                giro += arco * -16f;
            }

            c.anchoredPosition = pos;
            c.localRotation = Quaternion.Euler(0f, 0f, giro);
        }
    }

    private static RectTransform Nuevo(string nombre, Transform padre, Vector2 tam)
    {
        RectTransform rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -tam.y * 0.5f);
        rt.sizeDelta = tam;
        return rt;
    }
}
