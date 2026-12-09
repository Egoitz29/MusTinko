using TMPro;
using UnityEngine;
using UnityEngine.UI;

// LO QUE DICE CADA JUGADOR ("2 MÁS", "PASO", "QUIERO"...), COMO EN UNA TABERNA:
//  - Chapas en la mesa: una plaquita de madera de pie en el borde de la mesa, delante de quien lo ha dicho, algo
//    echada hacia atrás y vuelta hacia ti. No flota por la pantalla ni tapa caras.
//  - Tira de arriba: mientras miras tus cartas las chapas no se ven, así que lo que digan los demás sale en una fila
//    de pastillasDichos pequeñas debajo de "LEVANTA LA CABEZA".
// Lo que se dice sigue guardado en los bocadillos (BocadilloUI): aquí solo se pinta de otra forma.
// Ver Docs/ESTILO_UI.md, "Chapas de la mesa".
public partial class VistaMesaOnlineMus
{
    [Header("Chapas en la mesa (lo que dice cada uno)")]
    [Tooltip("Lo que dice cada jugador va en una chapa de madera en la mesa. Si lo desmarcas, vuelven los bocadillos en pantalla.")]
    [SerializeField] private bool chapasEnLaMesa = true;
    [Tooltip("Alto de la chapa en metros.")]
    [UnityEngine.Range(0.05f, 0.2f)][SerializeField] private float altoChapas = 0.1f;
    [Tooltip("A qué distancia del centro va cada chapa (1 = el borde de la mesa).")]
    [UnityEngine.Range(0.3f, 1f)][SerializeField] private float radioChapas = 0.7f;
    [Tooltip("Cuánto se echa hacia atrás la chapa (0 = de pie, 90 = tumbada en la mesa).")]
    [UnityEngine.Range(0f, 80f)][SerializeField] private float inclinacionChapas = 30f;

    private const float AltoChapaUI = 96f;      // en unidades del lienzo de la chapa
    private const float AltoPastilla = 64f;

    private sealed class Chapa
    {
        public RectTransform Raiz;
        public TextMeshProUGUI Texto;
        public Image Punto;
        public float Giro;          // un poco torcida, como un naipe
        public bool Visible;
    }

    private readonly Chapa[] chapas = new Chapa[4];
    private readonly RectTransform[] pastillasDichos = new RectTransform[4];
    private readonly TextMeshProUGUI[] textosPastilla = new TextMeshProUGUI[4];
    private RectTransform tiraDichos;

    private void ActualizarChapas(bool mostrar)
    {
        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;
        bool hayAlguno = false;

        for (int sitio = 0; sitio < 4; sitio++)
        {
            BocadilloUI b = bocadillosUI[sitio];

            if (b == null)
                continue;

            if (Time.time > b.Hasta)
                b.Visible = false;

            // El bocadillo de pantalla ya no se usa.
            if (b.Raiz.gameObject.activeSelf)
                b.Raiz.gameObject.SetActive(false);

            bool dice = mostrar && b.Visible;
            Chapa c = chapas[sitio] ?? (chapas[sitio] = CrearChapa(sitio));
            bool verChapa = dice && !miraTusCartas && cam != null;
            ColocarChapa(c, sitio, b, verChapa, cam);

            // La tira solo con lo que dicen los demás (lo tuyo ya lo sabes).
            bool enTira = dice && miraTusCartas && sitio != SillaCamara;
            PonerPastilla(sitio, b, enTira);
            hayAlguno |= enTira;
        }

        if (tiraDichos != null && tiraDichos.gameObject.activeSelf != hayAlguno)
            tiraDichos.gameObject.SetActive(hayAlguno);
    }

    // ---------- Chapa de madera en la mesa ----------

    private Chapa CrearChapa(int sitio)
    {
        GameObject go = new("Chapa_" + sitio, typeof(RectTransform), typeof(Canvas), typeof(Image));
        Canvas lienzo = go.GetComponent<Canvas>();
        lienzo.renderMode = RenderMode.WorldSpace;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(240f, AltoChapaUI);
        rt.pivot = new Vector2(0.5f, 0f);   // se apoya en la mesa por abajo

        Image madera = go.GetComponent<Image>();
        madera.sprite = SpriteUI("panel_madera_oscura", 30);
        madera.type = Image.Type.Sliced;
        madera.raycastTarget = false;

        // Punto con el color de quien lo dice, a la izquierda.
        GameObject p = new("Punto", typeof(RectTransform), typeof(Image));
        RectTransform rp = p.GetComponent<RectTransform>();
        rp.SetParent(rt, false);
        rp.anchorMin = rp.anchorMax = new Vector2(0f, 0.5f);
        rp.pivot = new Vector2(0f, 0.5f);
        rp.anchoredPosition = new Vector2(24f, 0f);
        rp.sizeDelta = new Vector2(28f, 28f);
        Image punto = p.GetComponent<Image>();
        punto.sprite = SpriteUI("circulo", 0);
        punto.raycastTarget = false;

        TextMeshProUGUI t = Texto(rt, "", 44, PaletaMus.Crema, true);
        t.enableAutoSizing = false;
        t.rectTransform.offsetMin = new Vector2(64f, 10f);
        t.rectTransform.offsetMax = new Vector2(-24f, -10f);

        go.SetActive(false);
        System.Random azar = new(sitio * 7919 + 13);
        return new Chapa { Raiz = rt, Texto = t, Punto = punto, Giro = (float)(azar.NextDouble() * 2.4 - 1.2) };
    }

    private void ColocarChapa(Chapa c, int sitio, BocadilloUI b, bool ver, Camera cam)
    {
        if (!ver)
        {
            c.Visible = false;

            if (c.Raiz.gameObject.activeSelf)
                c.Raiz.gameObject.SetActive(false);

            return;
        }

        string texto = b.Texto.text.ToUpperInvariant();

        if (c.Texto.text != texto)
        {
            c.Texto.text = texto;
            float ancho = Mathf.Clamp(c.Texto.GetPreferredValues(texto).x + 64f + 24f + 8f, 160f, 520f);
            c.Raiz.sizeDelta = new Vector2(ancho, AltoChapaUI);
            c.Punto.color = ColoresJugadoresMus.ColorDe(PuestoDeSitio(sitio));
        }

        if (!c.Visible)
        {
            c.Visible = true;
            c.Raiz.gameObject.SetActive(true);
        }

        // De pie en el borde de la mesa, delante de quien lo dice, vuelta hacia ti y algo echada hacia atrás.
        Vector3 centro = CentroMesa();
        Vector3 sitioMesa = centro + DireccionSilla(sitio) * (RadioMesa() * radioChapas);
        Vector3 haciaTi = Plano(cam.transform.position - sitioMesa);

        if (haciaTi.sqrMagnitude < 1e-6f)
            haciaTi = -DireccionSilla(sitio);

        // Al aparecer cae sobre la mesa con un pequeño rebote (con "Reducir movimiento", solo aparece).
        float k = VibracionMus.ReducirMovimiento ? 1f : Mathf.Clamp01((Time.time - b.Inicio) / 0.22f);
        float caida = (1f - k) * altoChapas * 0.6f;
        float escala = (Mathf.Lerp(0.6f, 1f, k) + 0.08f * Mathf.Sin(k * Mathf.PI)) * altoChapas / AltoChapaUI;

        c.Raiz.SetPositionAndRotation(sitioMesa + Vector3.up * (0.002f + caida),
            Quaternion.LookRotation(-haciaTi.normalized, Vector3.up) * Quaternion.Euler(inclinacionChapas, 0f, c.Giro));
        c.Raiz.localScale = Vector3.one * escala;
    }

    // ---------- Tira de arriba (mientras miras tus cartas) ----------

    private void CrearTiraDichos()
    {
        GameObject go = new("TiraDichos", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        // Justo debajo del botón LEVANTA LA CABEZA (que acaba a 230 del borde de arriba), con un hueco de 16.
        tiraDichos = Rect(go, raizUI, new Vector2(0.5f, 1f), new Vector2(0f, -246f), new Vector2(0f, HudMovil ? 80f : AltoPastilla));
        HorizontalLayoutGroup h = go.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 16;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        ContentSizeFitter f = go.GetComponent<ContentSizeFitter>();
        f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        go.SetActive(false);
    }

    private void PonerPastilla(int sitio, BocadilloUI b, bool ver)
    {
        if (!ver)
        {
            if (pastillasDichos[sitio] != null && pastillasDichos[sitio].gameObject.activeSelf)
                pastillasDichos[sitio].gameObject.SetActive(false);

            return;
        }

        if (tiraDichos == null)
            CrearTiraDichos();

        if (pastillasDichos[sitio] == null)
        {
            GameObject go = Panel("Dicho_" + sitio, tiraDichos, "panel_madera_oscura", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, AltoPastilla));
            go.GetComponent<Image>().raycastTarget = false;
            go.AddComponent<LayoutElement>();
            pastillasDichos[sitio] = go.GetComponent<RectTransform>();
            float letra = HudMovil ? 40f : 28f;
            TextMeshProUGUI t = Texto(go.transform, "", letra, PaletaMus.Crema, true);
            t.enableAutoSizing = false;
            t.rectTransform.offsetMin = new Vector2(24f, 6f);
            t.rectTransform.offsetMax = new Vector2(-24f, -6f);
            textosPastilla[sitio] = t;
            pastillasDichos[sitio].SetSiblingIndex(Mathf.Min(sitio, tiraDichos.childCount - 1));   // siempre en el orden de la mesa
        }

        string texto = ColoresJugadoresMus.Nombre(PuestoDeSitio(sitio)) + "  " + b.Texto.text.ToUpperInvariant();
        TextMeshProUGUI tp = textosPastilla[sitio];

        if (tp.text != texto)
        {
            tp.text = texto;
            LayoutElement le = pastillasDichos[sitio].GetComponent<LayoutElement>();
            le.preferredWidth = tp.GetPreferredValues(texto).x + 48f;
            le.preferredHeight = HudMovil ? 80f : AltoPastilla;
        }

        if (!pastillasDichos[sitio].gameObject.activeSelf)
            pastillasDichos[sitio].gameObject.SetActive(true);
    }
}
