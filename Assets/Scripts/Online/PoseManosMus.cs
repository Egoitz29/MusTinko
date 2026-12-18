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
        PrepararBrazos(m);
        valida = true;
    }

    // ---------- Brazos que salen de tus hombros ----------
    // Las mangas del FBX son cilindros fijos pegados a cada mano: al subir y bajar las cartas parecian brazos flotando.
    // Se esconden y en su lugar va un brazo con codo desde un hombro fijo, por debajo de la camara, hasta la muneca.
    // Cerca de la muneca sigue la direccion de la manga que posaste en Blender, asi que la mano y el brazo encajan.
    private const int LadosBrazo = 12, TramosBrazo = 24;
    private const int AnillosBrazo = 6, AnillosCodo = 5;   // el resto (13) es el antebrazo, que es lo que mas se ve

    private sealed class Brazo
    {
        public Vector3 Muneca;       // en el espacio del modelo: el extremo de la manga que toca la mano
        public Vector3 HaciaCodo;    // en el espacio del modelo: de la muneca hacia el otro extremo de la manga
        public float Radio;          // en el espacio del modelo
        public Transform T;
        public Mesh Malla;
        public Vector3[] Puntos, Normales;
        public Vector3 HombroSuave;
        public bool HayHombro;
        public readonly Vector3[] Ruta = new Vector3[TramosBrazo + 1];
        public readonly float[] Radios = new float[TramosBrazo + 1];
    }

    private Brazo[] brazos = new Brazo[0];

    private void PrepararBrazos(System.Collections.Generic.List<Renderer> mangasFbx)
    {
        System.Collections.Generic.List<Brazo> lista = new();
        System.Collections.Generic.List<Renderer> pintar = new();
        Vector3 centroPiel = Vector3.zero;
        int nPiel = 0;

        foreach (Renderer r in piel)
        {
            centroPiel += modelo.InverseTransformPoint(r.bounds.center);
            nPiel++;
        }

        foreach (Renderer r in mangasFbx)
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();

            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable)
            {
                pintar.Add(r);   // no se puede medir: se queda la manga de Blender tal cual
                continue;
            }

            // Los puntos de la manga en el espacio del modelo.
            Vector3[] v = mf.sharedMesh.vertices;
            Vector3 centro = Vector3.zero;

            for (int i = 0; i < v.Length; i++)
            {
                v[i] = modelo.InverseTransformPoint(r.transform.TransformPoint(v[i]));
                centro += v[i];
            }

            centro /= Mathf.Max(1, v.Length);

            // La mano mas cercana a esta manga, para saber que extremo es la muneca.
            Vector3 mano = centroPiel / Mathf.Max(1, nPiel);
            float mejor = float.MaxValue;

            foreach (Renderer pr in piel)
            {
                Vector3 c = modelo.InverseTransformPoint(pr.bounds.center);
                float d = (c - centro).sqrMagnitude;

                if (d < mejor)
                {
                    mejor = d;
                    mano = c;
                }
            }

            // El eje largo de la manga, orientado hacia la mano.
            Vector3 eje = EjeLargo(v, centro);

            if (Vector3.Dot(eje, mano - centro) < 0f)
                eje = -eje;

            float max = float.MinValue, min = float.MaxValue, radio = 0f;

            foreach (Vector3 p in v)
            {
                float s = Vector3.Dot(p - centro, eje);
                max = Mathf.Max(max, s);
                min = Mathf.Min(min, s);
                radio += Vector3.ProjectOnPlane(p - centro, eje).magnitude;
            }

            radio /= Mathf.Max(1, v.Length);

            GameObject go = new("Brazo", typeof(MeshFilter), typeof(MeshRenderer));
            Brazo b = new()
            {
                Muneca = centro + eje * max,
                HaciaCodo = -eje,
                Radio = radio,
                T = go.transform,
                Malla = CrearMallaBrazo(out Vector3[] puntos, out Vector3[] normales),
                Puntos = puntos,
                Normales = normales
            };

            b.T.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = b.Malla;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = r.sharedMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pintar.Add(mr);
            lista.Add(b);
            r.enabled = false;   // la manga fija de Blender ya no se ve
        }

        brazos = lista.ToArray();
        mangas = pintar.ToArray();
    }

    // Direccion en la que la manga es mas larga (se prueba con los ejes y sus diagonales: basta para un cilindro).
    private static Vector3 EjeLargo(Vector3[] v, Vector3 centro)
    {
        Vector3 mejorEje = Vector3.up;
        float mejorLargo = -1f;
        Vector3 masLejos = centro;
        float lejos = -1f;

        foreach (Vector3 p in v)
        {
            float d = (p - centro).sqrMagnitude;

            if (d > lejos)
            {
                lejos = d;
                masLejos = p;
            }
        }

        // El punto mas alejado del centro esta en un borde de una tapa: su direccion, sin la parte del radio, es el eje.
        Vector3 candidato = (masLejos - centro).normalized;

        foreach (Vector3 eje in new[] { candidato, Vector3.right, Vector3.up, Vector3.forward })
        {
            float min = float.MaxValue, max = float.MinValue;

            foreach (Vector3 p in v)
            {
                float s = Vector3.Dot(p - centro, eje);
                min = Mathf.Min(min, s);
                max = Mathf.Max(max, s);
            }

            if (max - min > mejorLargo)
            {
                mejorLargo = max - min;
                mejorEje = eje;
            }
        }

        // Se afina: media de las direcciones de los puntos de cada tapa.
        Vector3 arriba = Vector3.zero, abajo = Vector3.zero;
        int na = 0, nb = 0;

        foreach (Vector3 p in v)
        {
            float s = Vector3.Dot(p - centro, mejorEje);

            if (s > mejorLargo * 0.3f) { arriba += p; na++; }
            else if (s < -mejorLargo * 0.3f) { abajo += p; nb++; }
        }

        if (na > 0 && nb > 0)
        {
            Vector3 afinado = arriba / na - abajo / nb;

            if (afinado.sqrMagnitude > 1e-8f)
                return afinado.normalized;
        }

        return mejorEje;
    }

    private static Mesh CrearMallaBrazo(out Vector3[] puntos, out Vector3[] normales)
    {
        Mesh malla = new() { name = "BrazoPose" };
        malla.MarkDynamic();
        int n = (TramosBrazo + 1) * LadosBrazo;
        puntos = new Vector3[n];
        normales = new Vector3[n];
        int[] tris = new int[TramosBrazo * LadosBrazo * 6];
        int w = 0;

        for (int i = 0; i < TramosBrazo; i++)
            for (int j = 0; j < LadosBrazo; j++)
            {
                int a = i * LadosBrazo + j;
                int b = (i + 1) * LadosBrazo + j;
                int c = i * LadosBrazo + (j + 1) % LadosBrazo;
                int d = (i + 1) * LadosBrazo + (j + 1) % LadosBrazo;
                tris[w++] = a; tris[w++] = c; tris[w++] = d;
                tris[w++] = a; tris[w++] = d; tris[w++] = b;
            }

        malla.vertices = puntos;
        malla.normals = normales;
        malla.triangles = tris;
        return malla;
    }

    // Cada brazo es un brazo de verdad: HOMBRO -> CODO -> MUNECA, con dos tramos del mismo largo.
    //  - El codo cae hacia abajo y hacia fuera (como al sujetar unas cartas con los codos abiertos) y se
    //    redondea para que no haga pico.
    //  - El antebrazo entra en la mano por donde iba la manga posada en Blender, asi la junta no se ve.
    //  - Grosor de dibujo animado: mas gordo en el hombro, algo menos en el codo, y al final el RODETE de la manga
    //    remangada; de ahi a la mano sigue el antebrazo de piel, que va en la malla del FBX.
    private void ActualizarBrazos(Transform cabeza, Vector3 derecha, float alto)
    {
        if (brazos.Length == 0)
            return;

        Vector3 escala = transform.localScale;
        Vector3 adelante = Vector3.ProjectOnPlane(cabeza.forward, Vector3.up).normalized;

        foreach (Brazo b in brazos)
        {
            // El brazo no hereda la escala (ni el reflejo) del soporte: sus puntos van en metros, tal cual.
            b.T.localScale = new Vector3(1f / escala.x, 1f / escala.y, 1f / escala.z);
            Vector3 muneca = modelo.TransformPoint(b.Muneca);
            Vector3 haciaCodo = modelo.TransformDirection(b.HaciaCodo).normalized;
            float radio = b.Radio * Mathf.Abs(modelo.lossyScale.y);

            // De que lado de tu cuerpo esta esta mano (en el mundo, por si el modelo va reflejado).
            float lado = Vector3.Dot(muneca - cabeza.position, derecha) >= 0f ? 1f : -1f;
            Vector3 fuera = derecha * lado;

            // El hombro: por debajo de los ojos, hacia un lado y un poco hacia atras. Se suaviza para que los
            // giros de cabeza no lo hagan saltar.
            Vector3 hombro = cabeza.position - Vector3.up * (alto * 1.15f) + fuera * (alto * 1.0f) - adelante * (alto * 0.3f);

            if (!b.HayHombro)
            {
                b.HombroSuave = hombro;
                b.HayHombro = true;
            }

            b.HombroSuave = Vector3.Lerp(b.HombroSuave, hombro, 1f - Mathf.Exp(-Time.deltaTime * 12f));
            hombro = b.HombroSuave;

            Vector3 eje = muneca - hombro;
            float distancia = eje.magnitude;

            if (distancia < 1e-4f)
                continue;

            eje /= distancia;

            // Dos tramos iguales algo mas largos que la mitad: el codo siempre queda doblado, con el mismo angulo.
            float tramo = distancia * 0.6f;
            float salida = Mathf.Sqrt(Mathf.Max(0f, tramo * tramo - distancia * distancia * 0.25f));
            Vector3 polo = Vector3.ProjectOnPlane(Vector3.down + fuera * 0.7f - adelante * 0.15f, eje);
            polo = polo.sqrMagnitude > 1e-6f ? polo.normalized : Vector3.ProjectOnPlane(Vector3.down, eje).normalized;
            Vector3 codo = hombro + eje * (distancia * 0.5f) + polo * salida;

            // Un poco dentro del antebrazo de piel, para que el rodete lo abrace.
            Vector3 fin = muneca - haciaCodo * (radio * 0.5f);

            Vector3 dirBrazo = (codo - hombro).normalized;
            Vector3 dirAntebrazo = (fin - codo).normalized;
            float curva = tramo * 0.22f;                       // cuanto se redondea el codo
            Vector3 antesCodo = codo - dirBrazo * curva;
            Vector3 despuesCodo = codo + dirAntebrazo * curva;
            float largoAntebrazo = Vector3.Distance(despuesCodo, fin);
            Vector3 c1 = despuesCodo + dirAntebrazo * (largoAntebrazo * 0.35f);
            Vector3 c2 = fin + haciaCodo * (largoAntebrazo * 0.35f);

            float rHombro = radio * 1.35f, rCodo = radio * 1.15f, rMuneca = radio, rPuno = radio * 1.3f;
            Vector3 normalAntes = Vector3.zero;

            for (int i = 0; i <= TramosBrazo; i++)
            {
                Vector3 p;
                float r;

                if (i <= AnillosBrazo)
                {
                    // Brazo (recto) del hombro hasta poco antes del codo.
                    float u = i / (float)AnillosBrazo;
                    p = Vector3.Lerp(hombro, antesCodo, u);
                    r = Mathf.Lerp(rHombro, rCodo, u);
                }
                else if (i <= AnillosBrazo + AnillosCodo)
                {
                    // Codo redondeado (curva de tres puntos).
                    float u = (i - AnillosBrazo) / (float)AnillosCodo, v = 1f - u;
                    p = v * v * antesCodo + 2f * v * u * codo + u * u * despuesCodo;
                    r = rCodo;
                }
                else
                {
                    // Antebrazo: sale del codo y entra en la mano por donde iba la manga.
                    float u = (i - AnillosBrazo - AnillosCodo) / (float)(TramosBrazo - AnillosBrazo - AnillosCodo), v = 1f - u;
                    p = v * v * v * despuesCodo + 3f * v * v * u * c1 + 3f * v * u * u * c2 + u * u * u * fin;
                    r = Mathf.Lerp(rCodo, rMuneca, Mathf.SmoothStep(0f, 1f, u));

                    // El rodete de la manga remangada: un anillo gordo que sube y vuelve a cerrarse sobre la piel
                    // del antebrazo (que va en la malla de la mano, Herramientas/Blender/manos_tinko_d.py).
                    if (u > 0.8f)
                    {
                        float t = Mathf.InverseLerp(0.8f, 1f, u);
                        r = Mathf.Lerp(r, rMuneca, t) * (1f + (rPuno / rMuneca - 1f) * Mathf.Sin(Mathf.Min(1f, t * 1.15f) * Mathf.PI));
                        r = Mathf.Max(r, rMuneca * 0.95f);
                    }
                }

                b.Ruta[i] = p;
                b.Radios[i] = r;
            }

            for (int i = 0; i <= TramosBrazo; i++)
            {
                Vector3 tangente = (b.Ruta[Mathf.Min(i + 1, TramosBrazo)] - b.Ruta[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 normal = i == 0 ? Vector3.Cross(tangente, Vector3.up) : Vector3.ProjectOnPlane(normalAntes, tangente);

                if (normal.sqrMagnitude < 1e-6f)
                    normal = Vector3.Cross(tangente, Vector3.forward);

                normal.Normalize();
                normalAntes = normal;
                Vector3 binormal = Vector3.Cross(tangente, normal);

                for (int j = 0; j < LadosBrazo; j++)
                {
                    float ang = j * Mathf.PI * 2f / LadosBrazo;
                    Vector3 radial = Mathf.Cos(ang) * normal + Mathf.Sin(ang) * binormal;
                    int idx = i * LadosBrazo + j;
                    b.Puntos[idx] = b.T.InverseTransformPoint(b.Ruta[i] + radial * b.Radios[i]);
                    b.Normales[idx] = b.T.InverseTransformDirection(radial);
                }
            }

            b.Malla.vertices = b.Puntos;
            b.Malla.normals = b.Normales;
            b.Malla.RecalculateBounds();
        }
    }

    // Coloca la pose sobre tu abanico de cartas. Las direcciones van en el mundo; "alto" es el de una carta.
    public void Colocar(Vector3 origen, Vector3 derecha, Vector3 arriba, Vector3 haciaTi, float alto, Transform cabeza = null)
    {
        ColocarPose(origen, derecha, arriba, haciaTi, alto);

        if (valida && cabeza != null)
            ActualizarBrazos(cabeza, Vector3.ProjectOnPlane(cabeza.right, Vector3.up).normalized, alto);
    }

    private void ColocarPose(Vector3 origen, Vector3 derecha, Vector3 arriba, Vector3 haciaTi, float alto)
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
