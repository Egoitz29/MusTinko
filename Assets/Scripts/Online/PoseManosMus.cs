using UnityEngine;

// TUS MANOS CON POSE HECHA EN BLENDER (primera persona).
// En vez de doblar los dedos por código (ManoHumanaMus), se usa una pose fija sujetando tus cartas:
// Resources/Manos/ManosCartas (FBX), que genera Herramientas/Blender/manos_tinko_d.py (ver Docs/MANOS_BLENDER.md).
//
// El FBX trae, además de las mallas, cuatro vacíos que dicen cómo son las cartas con las que se hizo la pose:
//   Ref_Origen  = centro del borde de abajo de las cartas
//   Ref_Derecha = 1 "alto de carta" hacia tu derecha
//   Ref_Arriba  = 1 "alto de carta" hacia arriba, por donde suben las cartas
//   Ref_HaciaTi = 1 "alto de carta" hacia ti (hacia la cámara)
// Cada fotograma la pose se coloca para que esas cartas coincidan con las tuyas de verdad. Como se mide con los
// vacíos, da igual cómo gire o escale el exportador de FBX (incluso si invierte izquierda y derecha).
// Colores: las mallas con material "Manga..." van del color de tus mangas ("MangaRodete...", algo más oscuro, como
// en la maqueta); el resto es piel, del tono de tu personaje. La manga ya viene en el FBX y sale de la pantalla
// por las esquinas de abajo, así que no hace falta brazo hasta el hombro (cortado por la cámara quedaba con picos).
public class PoseManosMus : MonoBehaviour
{
    private const string Ruta = "Manos/ManosCartas";
    private const float OscuroRodete = 0.72f;

    private static GameObject prefab;
    private static bool buscado;

    private Transform modelo;
    private Vector3 origenModelo, derechaModelo, arribaModelo, haciaTiModelo;
    private float unidadModelo = 1f;
    private bool valida;

    private Renderer fuentePiel, fuenteManga;
    private Renderer[] piel, mangas, rodetes;
    private MaterialPropertyBlock bloque;
    private float proximoColor;

    public static bool Disponible
    {
        get
        {
            if (!buscado)
            {
                buscado = true;
                prefab = Resources.Load<GameObject>(Ruta);
            }

            return prefab != null;
        }
    }

    public static PoseManosMus Crear(Renderer colorManos, Renderer colorMangas)
    {
        if (!Disponible)
            return null;

        GameObject raiz = new("TusManosPose");
        PoseManosMus p = raiz.AddComponent<PoseManosMus>();
        p.fuentePiel = colorManos;
        p.fuenteManga = colorMangas ?? colorManos;
        p.bloque = new MaterialPropertyBlock();
        p.Preparar();
        raiz.SetActive(false);
        return p;
    }

    private void Preparar()
    {
        modelo = Instantiate(prefab).transform;
        modelo.name = "Pose";
        modelo.SetParent(transform, false);
        modelo.localPosition = Vector3.zero;
        modelo.localRotation = Quaternion.identity;
        modelo.localScale = Vector3.one;

        Transform o = Buscar(modelo, "Ref_Origen"), d = Buscar(modelo, "Ref_Derecha"), a = Buscar(modelo, "Ref_Arriba"), t = Buscar(modelo, "Ref_HaciaTi");

        if (o == null || d == null || a == null || t == null)
        {
            Debug.LogWarning("[MANOS] ManosCartas no trae los vacíos Ref_Origen, Ref_Derecha, Ref_Arriba y Ref_HaciaTi: se usan las manos de siempre.");
            return;
        }

        // Todo medido en el espacio del propio modelo (antes de colocarlo).
        origenModelo = modelo.InverseTransformPoint(o.position);
        derechaModelo = modelo.InverseTransformPoint(d.position) - origenModelo;
        arribaModelo = modelo.InverseTransformPoint(a.position) - origenModelo;
        haciaTiModelo = modelo.InverseTransformPoint(t.position) - origenModelo;
        unidadModelo = arribaModelo.magnitude;

        if (unidadModelo < 1e-5f)
            return;

        // Dentro del soporte, el modelo se gira para que su "arriba" y su "hacia ti" vayan por los ejes Y y Z del soporte,
        // y se mueve para que su origen quede en el del soporte. El soporte es el que se coloca en el mundo.
        Quaternion giroModelo = Quaternion.LookRotation(haciaTiModelo.normalized, arribaModelo.normalized);
        modelo.localRotation = Quaternion.Inverse(giroModelo);
        modelo.localPosition = -(modelo.localRotation * origenModelo);

        System.Collections.Generic.List<Renderer> p = new(), m = new(), r = new();

        foreach (Renderer rr in modelo.GetComponentsInChildren<Renderer>(true))
        {
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            string mat = rr.sharedMaterial != null ? rr.sharedMaterial.name : "";
            (mat.StartsWith("MangaRodete") ? r : mat.StartsWith("Manga") ? m : p).Add(rr);
        }

        piel = p.ToArray();
        mangas = m.ToArray();
        rodetes = r.ToArray();
        valida = true;
    }

    // Coloca la pose sobre tus cartas. Las direcciones van en el mundo; "alto" es el de una carta.
    public void Colocar(Vector3 origen, Vector3 derecha, Vector3 arriba, Vector3 haciaTi, float alto)
    {
        if (!valida)
            return;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        transform.SetPositionAndRotation(origen, Quaternion.LookRotation(haciaTi, arriba));

        // ¿La derecha del modelo cae a la derecha de tus cartas? Si no, se refleja (pasa según cómo exporte el FBX).
        bool espejoModelo = Vector3.Dot(Vector3.Cross(arribaModelo, haciaTiModelo), derechaModelo) < 0f;
        bool espejoJuego = Vector3.Dot(Vector3.Cross(arriba, haciaTi), derecha) < 0f;
        float k = alto / unidadModelo;
        transform.localScale = new Vector3(espejoModelo != espejoJuego ? -k : k, k, k);

        if (Time.time >= proximoColor)
        {
            proximoColor = Time.time + 0.5f;
            CopiarColor(fuentePiel, piel, 1f);
            CopiarColor(fuenteManga, mangas, 1f);
            CopiarColor(fuenteManga, rodetes, OscuroRodete);
        }
    }

    public void Esconder()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    // Mismo material y color que la piel y las mangas de tu personaje (multiplicado por "tono" para el rodete).
    private void CopiarColor(Renderer fuente, Renderer[] destino, float tono)
    {
        if (fuente == null || destino == null || destino.Length == 0)
            return;

        fuente.GetPropertyBlock(bloque, 0);
        Material mat = fuente.sharedMaterial;

        if (tono != 1f)
        {
            foreach (string prop in new[] { "_BaseColor", "_Color" })
            {
                Color c = bloque.HasColor(prop) ? bloque.GetColor(prop) : mat != null && mat.HasProperty(prop) ? mat.GetColor(prop) : Color.white;
                bloque.SetColor(prop, new Color(c.r * tono, c.g * tono, c.b * tono, c.a));
            }
        }

        foreach (Renderer r in destino)
        {
            if (r == null)
                continue;

            if (mat != null)
                r.sharedMaterial = mat;

            r.SetPropertyBlock(bloque);
        }
    }

    private static Transform Buscar(Transform raiz, string nombre)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            if (t.name == nombre)
                return t;

        return null;
    }
}
