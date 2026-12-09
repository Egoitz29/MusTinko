using UnityEngine;

// TUS MANOS CON POSE HECHA EN BLENDER (primera persona).
// En vez de doblar los dedos por código (ManoHumanaMus), se usa una pose fija que alguien ha colocado a mano en
// Blender sujetando un abanico de cartas de referencia: Resources/Manos/ManosCartas (FBX).
// Cómo se hace ese archivo: Docs/MANOS_BLENDER.md.
//
// El FBX trae, además de las mallas, cuatro vacíos que dicen cómo es el abanico con el que se hizo la pose:
//   Ref_Origen  = centro del borde de abajo de las cartas
//   Ref_Derecha = 1 "alto de carta" hacia tu derecha
//   Ref_Arriba  = 1 "alto de carta" hacia arriba, por donde suben las cartas
//   Ref_HaciaTi = 1 "alto de carta" hacia ti (hacia la cámara)
// Cada fotograma la pose se coloca para que ese abanico coincida con el tuyo de verdad. Como se mide con los
// vacíos, da igual cómo gire o escale el exportador de FBX (incluso si invierte izquierda y derecha).
// Las mallas con un material que se llame "Manga..." se pintan como tus mangas; el resto, como tus manoplas.
public class PoseManosMus : MonoBehaviour
{
    private const string Ruta = "Manos/ManosCartas";

    private static GameObject prefab;
    private static bool buscado;

    private Transform modelo;
    private Vector3 origenModelo, derechaModelo, arribaModelo, haciaTiModelo;
    private float unidadModelo = 1f;
    private bool valida;

    private Renderer fuentePiel, fuenteManga;
    private Renderer[] piel, mangas;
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

        foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        System.Collections.Generic.List<Renderer> p = new(), m = new();

        foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
            (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Manga") ? m : p).Add(r);

        piel = p.ToArray();
        mangas = m.ToArray();
        valida = true;
    }

    // Coloca la pose sobre tu abanico de cartas. Las direcciones van en el mundo; "alto" es el de una carta.
    public void Colocar(Vector3 origen, Vector3 derecha, Vector3 arriba, Vector3 haciaTi, float alto)
    {
        if (!valida)
            return;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        transform.SetPositionAndRotation(origen, Quaternion.LookRotation(haciaTi, arriba));

        // ¿La derecha del modelo cae a la derecha de tu abanico? Si no, se refleja (pasa según cómo exporte el FBX).
        bool espejoModelo = Vector3.Dot(Vector3.Cross(arribaModelo, haciaTiModelo), derechaModelo) < 0f;
        bool espejoJuego = Vector3.Dot(Vector3.Cross(arriba, haciaTi), derecha) < 0f;
        float k = alto / unidadModelo;
        transform.localScale = new Vector3(espejoModelo != espejoJuego ? -k : k, k, k);

        if (Time.time >= proximoColor)
        {
            proximoColor = Time.time + 0.5f;
            CopiarColor(fuentePiel, piel);
            CopiarColor(fuenteManga, mangas);
        }
    }

    public void Esconder()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    // Mismo material y color que las manoplas y mangas de tu personaje.
    private void CopiarColor(Renderer fuente, Renderer[] destino)
    {
        if (fuente == null || destino == null)
            return;

        fuente.GetPropertyBlock(bloque, 0);

        foreach (Renderer r in destino)
        {
            if (r == null)
                continue;

            if (fuente.sharedMaterial != null)
                r.sharedMaterial = fuente.sharedMaterial;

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
