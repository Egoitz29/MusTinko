using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// PROBADOR DE LA TAQUILLA: a la derecha de la taquilla (sobre el fondo liso) se ve lo que estas mirando.
//  - EXTRAS: tu personaje en directo, con lo que te estas probando (una camara aparte lo saca solo a el).
//  - CARTAS: un abanico de cartas con el reverso que toques.
//  - NOMBRE: tu nombre con el color que toques.
public partial class VistaMesaOnlineMus
{
    private GameObject panelProbador, cartasProbador;
    private RawImage vistaPersonajeProbador;
    private RenderTexture texturaProbador;
    private Camera camaraProbadorTaquilla;
    private Image[] reversosProbador;
    private TextMeshProUGUI txtTituloProbador, txtNombreProbador;
    private int reversoProbador = -1;
    private int colorNombreProbador = -1;
    private int reversoPintado = -2;
    private readonly Sprite[] spritesReverso = new Sprite[TaquillaMus.Reversos.Length];

    private static readonly Color FondoProbador = new(0.16f, 0.1f, 0.06f, 1f);

    private void CrearProbador(Transform padre)
    {
        panelProbador = Panel("Probador", padre, "panel_madera_oscura", new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(640, 1020));

        GameObject titulo = new("Titulo", typeof(RectTransform));
        Rect(titulo, panelProbador.transform, new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(580, 70));
        txtTituloProbador = Texto(titulo.transform, "PROBADOR", 52, Oro, true);

        // Tu personaje (EXTRAS).
        GameObject vista = new("Personaje", typeof(RectTransform), typeof(RawImage));
        Rect(vista, panelProbador.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(570, 760));
        vistaPersonajeProbador = vista.GetComponent<RawImage>();
        vistaPersonajeProbador.raycastTarget = false;
        texturaProbador = new RenderTexture(570, 760, 16) { name = "Probador" };
        vistaPersonajeProbador.texture = texturaProbador;

        // Abanico de cartas (CARTAS).
        cartasProbador = new GameObject("Cartas", typeof(RectTransform));
        Rect(cartasProbador, panelProbador.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(600, 600));
        reversosProbador = new Image[5];

        for (int i = 0; i < reversosProbador.Length; i++)
        {
            float giro = (i - 2) * 11f;
            GameObject c = new("Carta", typeof(RectTransform), typeof(Image));
            RectTransform rc = Rect(c, cartasProbador.transform, new Vector2(0.5f, 0f), new Vector2((i - 2) * 70f, 40f + (2 - Mathf.Abs(i - 2)) * 14f),
                new Vector2(200, 314));
            rc.pivot = new Vector2(0.5f, 0f);
            rc.localEulerAngles = new Vector3(0f, 0f, -giro);
            reversosProbador[i] = c.GetComponent<Image>();
            reversosProbador[i].preserveAspect = true;
            reversosProbador[i].raycastTarget = false;
        }

        // Tu nombre (NOMBRE).
        GameObject nombre = new("Nombre", typeof(RectTransform));
        Rect(nombre, panelProbador.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(580, 300));
        txtNombreProbador = Texto(nombre.transform, "", 70, Color.white, true);
    }

    private Sprite SpriteReverso(int indice)
    {
        indice = Mathf.Clamp(indice, 0, TaquillaMus.Reversos.Length - 1);

        if (spritesReverso[indice] != null)
            return spritesReverso[indice];

        Texture2D tex = Resources.Load<Texture2D>(TaquillaMus.Reversos[indice]);

        if (tex != null)
            spritesReverso[indice] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

        return spritesReverso[indice];
    }

    private void ReiniciarProbador()
    {
        reversoProbador = -1;
        colorNombreProbador = -1;
        reversoPintado = -2;
    }

    // Cada frame con la taquilla abierta: lo que toca ensenar segun la pestana.
    private void ActualizarProbador()
    {
        bool abierto = taquillaAbierta && panelTaquilla != null && panelTaquilla.activeSelf && panelProbador != null;
        bool verPersonaje = abierto && categoriaTaquilla == CategoriaTaquilla.Complemento;
        bool verCartas = abierto && categoriaTaquilla == CategoriaTaquilla.Reverso;
        bool verNombre = abierto && categoriaTaquilla == CategoriaTaquilla.ColorNombre;

        if (!verPersonaje && camaraProbadorTaquilla != null)
            camaraProbadorTaquilla.enabled = false;

        if (!abierto)
            return;

        vistaPersonajeProbador.gameObject.SetActive(verPersonaje);
        cartasProbador.SetActive(verCartas);
        txtNombreProbador.gameObject.SetActive(verNombre);
        txtTituloProbador.text = verCartas ? "TUS CARTAS" : verNombre ? "TU NOMBRE" : "PROBADOR";

        if (verCartas)
        {
            int reverso = reversoProbador >= 0 ? reversoProbador : TaquillaMus.Equipado(CategoriaTaquilla.Reverso);

            if (reverso != reversoPintado)
            {
                reversoPintado = reverso;
                Sprite s = SpriteReverso(reverso);

                foreach (Image img in reversosProbador)
                    img.sprite = s;
            }
        }

        if (verNombre)
        {
            int color = colorNombreProbador >= 0 ? colorNombreProbador : TaquillaMus.Equipado(CategoriaTaquilla.ColorNombre);
            string hex = TaquillaMus.ColoresNombre[Mathf.Clamp(color, 0, TaquillaMus.ColoresNombre.Length - 1)];
            txtNombreProbador.text = hex.Length == 0 ? NombreLocal : "<color=" + hex + ">" + NombreLocal + "</color>";
        }

        if (verPersonaje)
            EncuadrarPersonajeProbador();
    }

    // Una camara aparte que solo ve a tu personaje (lo de detras queda fuera y se ve el fondo liso).
    private void EncuadrarPersonajeProbador()
    {
        GameObject modelo = MiModelo();

        if (modelo == null)
        {
            if (camaraProbadorTaquilla != null)
                camaraProbadorTaquilla.enabled = false;
            return;
        }

        if (camaraProbadorTaquilla == null)
        {
            GameObject go = new("CamaraProbadorTaquilla");
            camaraProbadorTaquilla = go.AddComponent<Camera>();
            camaraProbadorTaquilla.clearFlags = CameraClearFlags.SolidColor;
            camaraProbadorTaquilla.backgroundColor = FondoProbador;
            camaraProbadorTaquilla.fieldOfView = 24f;
            camaraProbadorTaquilla.allowHDR = false;
            camaraProbadorTaquilla.depth = -25f;
            camaraProbadorTaquilla.targetTexture = texturaProbador;

            Camera principal = camaraJugador != null ? camaraJugador : Camera.main;

            if (principal != null)
                camaraProbadorTaquilla.cullingMask = principal.cullingMask;

            UniversalAdditionalCameraData datos = camaraProbadorTaquilla.GetUniversalAdditionalCameraData();

            if (datos != null)
                datos.renderPostProcessing = false;
        }

        Vector3 pie = CuerpoDe(modelo);
        Vector3 cabeza = CabezaDe(modelo);
        float alto = Mathf.Max(0.3f, cabeza.y - pie.y);
        Vector3 haciaMesa = Plano(CentroMesa() - pie);

        // Se ve de la cintura para arriba (donde van los extras), un poco desde arriba.
        Vector3 mirar = cabeza - Vector3.up * (alto * 0.3f);
        float visible = alto * 1.15f;
        float distancia = visible * 0.5f / Mathf.Tan(camaraProbadorTaquilla.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 posicion = mirar + haciaMesa * distancia + Vector3.up * (distancia * 0.12f);

        Transform t = camaraProbadorTaquilla.transform;
        t.SetPositionAndRotation(posicion, Quaternion.LookRotation(mirar - posicion, Vector3.up));
        camaraProbadorTaquilla.nearClipPlane = Mathf.Max(0.02f, distancia * 0.4f);
        camaraProbadorTaquilla.farClipPlane = distancia + alto * 0.8f;
        camaraProbadorTaquilla.enabled = true;
    }
}
