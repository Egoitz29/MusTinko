using UnityEngine;
using UnityEngine.UI;

// FONDO DE TABERNA para los menús: en vez de un color liso, detrás del menú se ve la taberna de verdad.
//  1. Una cámara propia mira la taberna desde el otro lado de la mesa, hacia la barra, y se mece muy despacio.
//     Pinta a poca resolución (288 px de alto): sale desenfocada sola y apenas gasta en el móvil.
//  2. Encima, un tinte cálido y oscuro para que el menú se lea bien.
//  3. Un haz de luz en diagonal con motas de polvo flotando dentro.
//  4. Una viñeta que oscurece los bordes.
// Cubre toda la pantalla (también fuera de la zona segura) y solo trabaja mientras el menú está a la vista.
// Si la escena no tiene taberna, no se crea y se queda el color liso de siempre.
public class FondoTabernaMus : MonoBehaviour
{
    private const int AltoImagen = 288;
    private const int NumMotas = 16;
    private const float PeriodoMecer = 26f;   // segundos de un vaivén completo de la cámara
    private const float GradosMecer = 3.5f;

    // Tinte que multiplica la taberna: oscura y cálida, para que el texto crema y el oro destaquen encima.
    private static readonly Color Tinte = new(0.6f, 0.5f, 0.42f);
    private static readonly Color ColorHaz = new(1f, 0.85f, 0.6f, 0.07f);
    private static readonly Color ColorMota = new(1f, 0.9f, 0.7f, 0.5f);

    private GameObject menu;
    private GameObject contenido;
    private Camera cam;
    private RenderTexture imagen;
    private Vector3 posCamara;
    private Quaternion rotCamara;
    private RectTransform haz;
    private Mota[] motas;
    private bool visible;

    private struct Mota
    {
        public Image Img;
        public Vector2 Pos, Vel;
        public float Fase, Alfa;
    }

    // Crea el fondo detrás de "raiz" (la zona segura de la interfaz) y lo enseña cuando "menu" está activo.
    public static FondoTabernaMus Crear(Canvas lienzo, RectTransform raiz, GameObject menu)
    {
        if (!BuscarEncuadre(out Vector3 pos, out Quaternion rot))
            return null;

        GameObject go = new("FondoTaberna", typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(lienzo.transform, false);
        rt.SetSiblingIndex(raiz.GetSiblingIndex());
        Estirar(rt);

        FondoTabernaMus f = go.AddComponent<FondoTabernaMus>();
        f.menu = menu;
        f.posCamara = pos;
        f.rotCamara = rot;
        f.Montar(rt);
        return f;
    }

    // ------------------------------------------------------------------ encuadre

    // Desde el otro lado de la mesa, un poco por encima, mirando hacia la barra (o hacia delante si no hay barra).
    private static bool BuscarEncuadre(out Vector3 pos, out Quaternion rot)
    {
        pos = Vector3.zero;
        rot = Quaternion.identity;

        Transform barra = null;
        GameObject mesa = GameObject.Find("MesaRedondaMus");

        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (t.name.StartsWith("Bar Counter"))
            {
                barra = t;
                break;
            }
        }

        if (mesa == null && barra == null)
            return false;

        Vector3 centro = new(0f, 0.865f, 0f);
        float tam = 1.2f;

        if (mesa != null && Limites(mesa, out Bounds b))
        {
            centro = new Vector3(b.center.x, b.max.y, b.center.z);
            tam = Mathf.Max(0.6f, Mathf.Max(b.size.x, b.size.z));
        }

        Vector3 dir = barra != null ? barra.position - centro : Vector3.forward;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;

        float distancia = tam * 2.4f;
        float altura = tam * 0.9f;
        Vector3 ojo = centro + Vector3.up * altura;
        pos = ojo - dir * distancia;

        // Que no se meta dentro de una pared: si hay algo entre la mesa y la cámara, se queda delante.
        if (Physics.Raycast(ojo, -dir, out RaycastHit choque, distancia, ~0, QueryTriggerInteraction.Ignore))
            pos = ojo - dir * Mathf.Max(tam * 0.8f, choque.distance - 0.25f);

        Vector3 mira = centro + dir * distancia * 0.6f + Vector3.up * altura * 0.25f;
        rot = Quaternion.LookRotation(mira - pos, Vector3.up);
        return true;
    }

    private static bool Limites(GameObject go, out Bounds b)
    {
        b = default;
        bool hay = false;

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!hay) b = r.bounds;
            else b.Encapsulate(r.bounds);
            hay = true;
        }

        return hay;
    }

    // ------------------------------------------------------------------ montaje

    private void Montar(RectTransform rt)
    {
        // Color liso debajo de todo, por si la imagen tarda un fotograma.
        contenido = new GameObject("Contenido", typeof(RectTransform), typeof(Image));
        RectTransform c = (RectTransform)contenido.transform;
        c.SetParent(rt, false);
        Estirar(c);
        Image liso = contenido.GetComponent<Image>();
        liso.color = PaletaMus.FondoMenus;
        liso.raycastTarget = false;

        // 1. La taberna, cubriendo toda la pantalla sin deformarse.
        float aspecto = Mathf.Max(1f, (float)Screen.width / Mathf.Max(1, Screen.height));
        imagen = new RenderTexture(Mathf.RoundToInt(AltoImagen * aspecto), AltoImagen, 16)
            { name = "FondoTaberna", filterMode = FilterMode.Bilinear, antiAliasing = 1 };

        GameObject goCam = new("CamaraFondoMenu");
        goCam.transform.SetPositionAndRotation(posCamara, rotCamara);
        cam = goCam.AddComponent<Camera>();
        cam.targetTexture = imagen;
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = PaletaMus.FondoMenus;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        cam.depth = -50f;
        int capaUI = LayerMask.NameToLayer("UI");
        cam.cullingMask = (Camera.main != null ? Camera.main.cullingMask : ~0) & (capaUI >= 0 ? ~(1 << capaUI) : ~0);
        cam.enabled = false;

        GameObject goImg = new("Taberna", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        RectTransform ri = (RectTransform)goImg.transform;
        ri.SetParent(c, false);
        Estirar(ri);
        RawImage raw = goImg.GetComponent<RawImage>();
        raw.texture = imagen;
        raw.color = Tinte;
        raw.raycastTarget = false;
        AspectRatioFitter ajuste = goImg.GetComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        ajuste.aspectRatio = (float)imagen.width / imagen.height;

        // 2 y 3. Haz de luz que entra en diagonal desde arriba a la derecha, con motas dentro.
        Sprite spriteHaz = ParticulasUIMus.Dibujar("HazDeLuz", (dx, dy) =>
        {
            float ancho = Mathf.Exp(-dx * dx * 4f);            // suave a los lados
            float largo = Mathf.Clamp01((dy + 1f) * 0.5f);      // más fuerte arriba
            return ancho * largo * largo;
        }, 32, 128);

        GameObject goHaz = new("HazDeLuz", typeof(RectTransform), typeof(Image));
        haz = (RectTransform)goHaz.transform;
        haz.SetParent(c, false);
        haz.anchorMin = haz.anchorMax = new Vector2(0.72f, 1f);
        haz.pivot = new Vector2(0.5f, 1f);
        // Medido con la resolución de referencia del Canvas (el rectángulo aún puede valer cero al crearlo).
        CanvasScaler escalador = GetComponentInParent<CanvasScaler>();
        float altoRef = escalador != null ? escalador.referenceResolution.y : 1080f;
        haz.sizeDelta = new Vector2(altoRef * 0.6f, altoRef * 1.9f);
        haz.localEulerAngles = new Vector3(0f, 0f, 28f);
        Image imgHaz = goHaz.GetComponent<Image>();
        imgHaz.sprite = spriteHaz;
        imgHaz.color = ColorHaz;
        imgHaz.raycastTarget = false;

        Sprite spriteMota = ParticulasUIMus.Dibujar("Mota", (dx, dy) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            return a * a;
        }, 16, 16);

        motas = new Mota[NumMotas];

        for (int i = 0; i < NumMotas; i++)
        {
            GameObject m = new("Mota", typeof(RectTransform), typeof(Image));
            RectTransform mr = (RectTransform)m.transform;
            mr.SetParent(haz, false);
            mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 1f);
            float tam = Random.Range(5f, 12f);
            mr.sizeDelta = new Vector2(tam, tam);
            Image img = m.GetComponent<Image>();
            img.sprite = spriteMota;
            img.raycastTarget = false;

            motas[i] = new Mota
            {
                Img = img,
                Pos = PuntoEnHaz(),
                Vel = new Vector2(Random.Range(-6f, 6f), Random.Range(-10f, 4f)),
                Fase = Random.Range(0f, Mathf.PI * 2f),
                Alfa = Random.Range(0.4f, 1f)
            };
        }

        // 4. Viñeta: los bordes se van a oscuro para que la vista vaya al centro.
        Sprite spriteVineta = ParticulasUIMus.Dibujar("Vineta", (dx, dy) =>
        {
            float r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
            float a = Mathf.Clamp01((r - 0.45f) / 0.75f);
            return a * a * (3f - 2f * a) * 0.92f;
        }, 128, 128);

        GameObject goVin = new("Vineta", typeof(RectTransform), typeof(Image));
        RectTransform vr = (RectTransform)goVin.transform;
        vr.SetParent(c, false);
        Estirar(vr);
        Image vin = goVin.GetComponent<Image>();
        vin.sprite = spriteVineta;
        vin.color = PaletaMus.FondoMenus;
        vin.raycastTarget = false;

        contenido.SetActive(false);
    }

    private Vector2 PuntoEnHaz()
    {
        Vector2 t = haz.sizeDelta;
        return new Vector2(Random.Range(-0.3f, 0.3f) * t.x, -Random.Range(0.05f, 0.75f) * t.y);
    }

    private static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    // ------------------------------------------------------------------ cada fotograma

    private void LateUpdate()
    {
        bool ver = menu != null && menu.activeInHierarchy;

        if (ver != visible)
        {
            visible = ver;
            contenido.SetActive(ver);
            cam.enabled = ver;
        }

        if (!ver)
            return;

        float t = Time.unscaledTime;

        // La cámara se mece muy despacio, como quien mira la taberna con calma.
        if (!VibracionMus.ReducirMovimiento)
        {
            float k = t * Mathf.PI * 2f / PeriodoMecer;
            cam.transform.SetPositionAndRotation(
                posCamara + rotCamara * new Vector3(Mathf.Sin(k) * 0.08f, Mathf.Sin(k * 0.7f) * 0.03f, 0f),
                rotCamara * Quaternion.Euler(Mathf.Sin(k * 0.5f) * 0.8f, Mathf.Sin(k) * GradosMecer, 0f));
        }

        // Las motas flotan dentro del haz, titilan y, si salen, vuelven a entrar por otro sitio.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        Vector2 tam = haz.sizeDelta;

        for (int i = 0; i < motas.Length; i++)
        {
            Mota m = motas[i];
            m.Pos += m.Vel * dt + new Vector2(Mathf.Sin(t * 0.6f + m.Fase) * 4f * dt, 0f);

            if (Mathf.Abs(m.Pos.x) > tam.x * 0.32f || m.Pos.y < -tam.y * 0.8f || m.Pos.y > -tam.y * 0.02f)
                m.Pos = PuntoEnHaz();

            float brillo = 0.55f + 0.45f * Mathf.Sin(t * 0.9f + m.Fase);
            // Más visibles cerca del centro del haz.
            float centrado = 1f - Mathf.Clamp01(Mathf.Abs(m.Pos.x) / (tam.x * 0.32f));
            m.Img.rectTransform.anchoredPosition = m.Pos;
            m.Img.color = new Color(ColorMota.r, ColorMota.g, ColorMota.b, ColorMota.a * m.Alfa * brillo * centrado);
            motas[i] = m;
        }
    }

    private void OnDestroy()
    {
        if (cam != null)
        {
            cam.targetTexture = null;
            Destroy(cam.gameObject);
        }

        if (imagen != null)
        {
            imagen.Release();
            Destroy(imagen);
        }
    }
}
