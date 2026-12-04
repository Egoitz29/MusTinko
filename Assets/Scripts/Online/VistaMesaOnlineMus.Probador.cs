using TMPro;
using UnityEngine;
using UnityEngine.UI;

// PROBADOR DE LA TAQUILLA (a la derecha):
//  - CARTAS: un abanico de cartas con el reverso que toques.
//  - NOMBRE: tu nombre con el color que toques.
// En EXTRAS no sale: lo que te pruebas se ve en tu personaje (la camara del probador se pone delante de el).
public partial class VistaMesaOnlineMus
{
    private GameObject panelProbador, cartasProbador;
    private Image[] reversosProbador;
    private TextMeshProUGUI txtTituloProbador, txtNombreProbador;
    private int reversoProbador = -1;
    private int colorNombreProbador = -1;
    private int reversoPintado = -2;
    private readonly Sprite[] spritesReverso = new Sprite[TaquillaMus.Reversos.Length];

    private void CrearProbador(Transform padre)
    {
        panelProbador = Panel("Probador", padre, "panel_madera_oscura", new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(640, 760));

        GameObject titulo = new("Titulo", typeof(RectTransform));
        Rect(titulo, panelProbador.transform, new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(580, 70));
        txtTituloProbador = Texto(titulo.transform, "", 52, Oro, true);

        // Abanico de cartas (CARTAS).
        cartasProbador = new GameObject("Cartas", typeof(RectTransform));
        Rect(cartasProbador, panelProbador.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(600, 560));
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
        if (panelProbador == null)
            return;

        bool abierto = taquillaAbierta && panelTaquilla != null && panelTaquilla.activeSelf;
        bool verCartas = abierto && categoriaTaquilla == CategoriaTaquilla.Reverso;
        bool verNombre = abierto && categoriaTaquilla == CategoriaTaquilla.ColorNombre;

        panelProbador.SetActive(verCartas || verNombre);

        if (!verCartas && !verNombre)
            return;

        cartasProbador.SetActive(verCartas);
        txtNombreProbador.gameObject.SetActive(verNombre);
        txtTituloProbador.text = verCartas ? "TUS CARTAS" : "TU NOMBRE";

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
        else
        {
            int color = colorNombreProbador >= 0 ? colorNombreProbador : TaquillaMus.Equipado(CategoriaTaquilla.ColorNombre);
            string hex = TaquillaMus.ColoresNombre[Mathf.Clamp(color, 0, TaquillaMus.ColoresNombre.Length - 1)];
            txtNombreProbador.text = hex.Length == 0 ? NombreLocal : "<color=" + hex + ">" + NombreLocal + "</color>";
        }
    }
}
