using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// MEDIDOR DE FPS: una pastilla pequeña arriba a la derecha (debajo del ojo) con
//   - los fotogramas por segundo de media (cada medio segundo),
//   - lo que tarda un fotograma en milisegundos,
//   - y el peor fotograma de ese medio segundo (los tirones se ven ahí aunque la media sea buena).
// Color del número: crema = va fluido, oro = justo, aviso = va mal.
// Se enciende y apaga con F3 (se recuerda). Sale encendido en el editor y en las versiones de desarrollo.
// Se crea solo al arrancar el juego: no hace falta ponerlo en ninguna escena.
public class MedidorFpsMus : MonoBehaviour
{
    private const string Clave = "VerFps";
    private const float Intervalo = 0.5f;

    private static MedidorFpsMus instancia;

    private GameObject pastilla;
    private TextMeshProUGUI texto;
    private RectTransform zona;
    private Rect zonaSeguraAplicada;

    private float tiempo, peor;
    private int fotogramas;

    public static bool Visible
    {
        get => PlayerPrefs.GetInt(Clave, Application.isEditor || Debug.isDebugBuild ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt(Clave, value ? 1 : 0);

            if (instancia != null && instancia.pastilla != null)
                instancia.pastilla.SetActive(value);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        if (instancia != null)
            return;

        GameObject go = new("MedidorFps");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<MedidorFpsMus>();
        instancia.Construir();
    }

    private void Construir()
    {
        Canvas lienzo = gameObject.AddComponent<Canvas>();
        lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
        lienzo.sortingOrder = 32000;   // por encima de todo
        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1880, 1000);
        escala.matchWidthOrHeight = 1f;

        // Zona segura (notch y gestos del iPhone).
        zona = new GameObject("ZonaSegura", typeof(RectTransform)).GetComponent<RectTransform>();
        zona.SetParent(transform, false);
        AplicarZonaSegura();

        pastilla = new GameObject("Pastilla", typeof(RectTransform), typeof(Image));
        RectTransform rt = pastilla.GetComponent<RectTransform>();
        rt.SetParent(zona, false);
        // Arriba a la izquierda, debajo del marcador (arriba a la derecha va el minimapa).
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -112f);
        rt.sizeDelta = new Vector2(330f, 48f);
        Image fondo = pastilla.GetComponent<Image>();
        fondo.color = new Color(PaletaMus.MaderaOscura.r, PaletaMus.MaderaOscura.g, PaletaMus.MaderaOscura.b, 0.85f);
        fondo.raycastTarget = false;

        texto = new GameObject("Texto", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform rtTexto = texto.rectTransform;
        rtTexto.SetParent(rt, false);
        rtTexto.anchorMin = Vector2.zero;
        rtTexto.anchorMax = Vector2.one;
        rtTexto.offsetMin = new Vector2(12f, 0f);
        rtTexto.offsetMax = new Vector2(-12f, 0f);
        texto.fontSize = 24f;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = PaletaMus.CremaApagada;
        texto.raycastTarget = false;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.richText = true;
        texto.text = "— FPS";

        TMP_FontAsset fuente = Fuente();
        if (fuente != null)
            texto.font = fuente;

        pastilla.SetActive(Visible);
    }

    private static TMP_FontAsset Fuente()
    {
        Font f = Resources.Load<Font>("UI_Tinko/Fuentes/Bitter-Regular");

        if (f == null)
            return null;

        try
        {
            return TMP_FontAsset.CreateFontAsset(f);
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    private void AplicarZonaSegura()
    {
        Rect s = Screen.safeArea;

        if (s == zonaSeguraAplicada || Screen.width <= 0 || Screen.height <= 0)
            return;

        zonaSeguraAplicada = s;
        zona.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
        zona.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        zona.offsetMin = zona.offsetMax = Vector2.zero;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            Visible = !Visible;

        if (pastilla == null || !pastilla.activeSelf)
            return;

        float dt = Time.unscaledDeltaTime;
        tiempo += dt;
        fotogramas++;
        peor = Mathf.Max(peor, dt);

        if (tiempo < Intervalo)
            return;

        float fps = fotogramas / tiempo;
        float ms = 1000f * tiempo / fotogramas;
        float msPeor = 1000f * peor;

        // Fluido a partir de 55, justo a partir de 30. El peor fotograma se marca si pasa de 50 ms (se nota el tirón).
        string colorFps = fps >= 55f ? PaletaMus.HexCrema : fps >= 30f ? PaletaMus.HexOro : PaletaMus.HexAviso;
        string colorPeor = msPeor > 50f ? PaletaMus.HexAviso : "#D9C4A1";
        texto.text = $"<color={colorFps}><b>{fps:0} FPS</b></color>  {ms:0.0} ms  <color={colorPeor}>peor {msPeor:0}</color>";

        tiempo = 0f;
        fotogramas = 0;
        peor = 0f;
        AplicarZonaSegura();
    }
}
