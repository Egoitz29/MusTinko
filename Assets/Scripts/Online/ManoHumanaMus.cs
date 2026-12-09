using UnityEngine;

// MANO CON DEDOS: la mano del asset "Stylized - Simple Hands" (Resources/Manos/WhiteHand), con sus huesos
// doblados por codigo, y un brazo de goma que sale de la manga hasta la muneca.
// Se pone encima de la manopla del modelo (que se deja de dibujar) y sigue todos sus movimientos.
// Quien la maneja le dice cada frame hacia donde apunta (Orientar) y cuanto cierra los dedos (Postura);
// si nadie le dice nada, se queda relajada como estaba.
// Si no encuentra el asset, se hace una mano de capsulas (la de antes).
//
// Ejes de la mano: +Z hacia donde apuntan los dedos, +Y el dorso, -Y la palma.
// Va despues de GestosMus (que mueve la manopla) para seguirla en el mismo frame.
[DefaultExecutionOrder(100)]
public class ManoHumanaMus : MonoBehaviour
{
    // Si las manos salen con la palma del reves (y el pulgar en el lado malo), poner a true:
    // significa que el asset trae una mano izquierda en vez de una derecha.
    public static bool assetEsManoIzquierda = false;

    private const string RutaMano = "Manos/WhiteHand";
    private const int LadosBrazo = 8, TramosBrazo = 10;
    private static readonly float[] CierreAsset = { 60f, 80f, 55f }, CierreDibujada = { 70f, 85f, 0f };

    private Transform raiz;
    private readonly Transform[,] falanges = new Transform[5, 3];   // 0 = pulgar, 1..4 = indice..menique
    private readonly Quaternion[,] reposo = new Quaternion[5, 3];
    private readonly Vector3[,] ejes = new Vector3[5, 3];           // eje (local del hueso) que lo cierra hacia la palma
    private bool conAsset;
    private Transform huesoMuneca;
    private Renderer[] propios;
    private Renderer manopla, pulgarModelo;
    private bool izquierda;
    private float largo;
    private Vector3 centroLocal;
    private Quaternion giroLibre = Quaternion.identity;   // giro respecto a la manopla cuando nadie la orienta

    private Quaternion giroQuiero, giroAhora;
    private bool hayGiro;
    private float cerrarDedos = 0.25f, cerrarPulgar = 0.2f, cerrarAhora = 0.25f, pulgarAhora = 0.2f;
    private float ultimaOrden = -10f;
    private float proximoColor;
    private MaterialPropertyBlock bloque;   // se crean en Construir: Unity no deja hacerlo en el constructor

    // Brazo de goma
    private Renderer manga;
    private Transform brazo;
    private MeshRenderer brazoRender;
    private Mesh brazoMalla;
    private Vector3[] brazoPuntos, brazoNormales;
    private MaterialPropertyBlock bloqueBrazo;

    // Mano suelta (tus manos en primera persona): no va encima de ninguna manopla, se coloca con Colocar.
    private bool suelta, verSuelta;
    private Renderer fuenteColor;
    private Transform referencia;
    private Vector3 posLocal, dedosLocal, dorsoLocal, hombroLocal;

    public static ManoHumanaMus Poner(Transform manoplaModelo, Transform pulgar, bool esIzquierda, Transform mangaModelo = null)
    {
        if (manoplaModelo == null)
            return null;

        ManoHumanaMus m = manoplaModelo.GetComponent<ManoHumanaMus>();

        if (m == null)
        {
            m = manoplaModelo.gameObject.AddComponent<ManoHumanaMus>();
            m.Construir(pulgar, esIzquierda, mangaModelo);
        }

        return m;
    }

    // Una mano que no sigue a ninguna manopla (la tuya en primera persona). Toma el color de colorMano
    // y, si hay colorBrazo, lleva brazo de ese color hasta el punto "hombro" que se le diga en Colocar.
    public static ManoHumanaMus CrearSuelta(string nombre, float largoMano, bool esIzquierda, Renderer colorMano, Renderer colorBrazo)
    {
        GameObject go = new(nombre);
        ManoHumanaMus m = go.AddComponent<ManoHumanaMus>();
        m.suelta = true;
        m.largo = largoMano;
        m.fuenteColor = colorMano;
        m.Construir(null, esIzquierda, colorBrazo != null ? colorBrazo.transform : null);
        return m;
    }

    // Pose de la mano suelta, en el espacio de "ref" (asi va pegada a lo que sujeta aunque se mueva).
    public void Colocar(Transform ref_, Vector3 posicion, Vector3 dedos, Vector3 dorso, Vector3 hombro)
    {
        referencia = ref_;
        posLocal = posicion;
        dedosLocal = dedos;
        dorsoLocal = dorso;
        hombroLocal = hombro;
        verSuelta = true;
        ultimaOrden = Time.time;
    }

    public void Esconder() => verSuelta = false;

    // Hacia donde apuntan los dedos y hacia donde mira el dorso, en el mundo.
    public void Orientar(Vector3 dedos, Vector3 dorso)
    {
        if (dedos.sqrMagnitude < 1e-6f || dorso.sqrMagnitude < 1e-6f)
            return;

        giroQuiero = Quaternion.LookRotation(dedos, dorso);
        ultimaOrden = Time.time;

        if (!hayGiro)
        {
            hayGiro = true;
            giroAhora = giroQuiero;
        }
    }

    // 0 = mano abierta, 1 = puno cerrado.
    public void Postura(float dedos, float pulgar)
    {
        cerrarDedos = Mathf.Clamp01(dedos);
        cerrarPulgar = Mathf.Clamp01(pulgar);
    }

    // Donde empieza la mano (donde acaba el brazo).
    public Vector3 Muneca => huesoMuneca != null ? huesoMuneca.position : raiz.TransformPoint(0f, 0f, -0.3f * largo);

    private void Construir(Transform pulgar, bool esIzquierda, Transform mangaModelo)
    {
        izquierda = esIzquierda;
        bloque = new MaterialPropertyBlock();
        bloqueBrazo = new MaterialPropertyBlock();
        manopla = suelta ? null : GetComponent<Renderer>();
        pulgarModelo = pulgar != null ? pulgar.GetComponent<Renderer>() : null;

        if (!suelta)
            fuenteColor = manopla;

        // Del tamano de la manopla (un pelin mas larga, que los dedos estiran la mano).
        MeshFilter mf = suelta ? null : GetComponent<MeshFilter>();

        if (!suelta)
            largo = 0.05f;

        if (mf != null && mf.sharedMesh != null)
        {
            Vector3 s = Vector3.Scale(mf.sharedMesh.bounds.size, transform.lossyScale);
            largo = Mathf.Max(s.x, s.y, s.z) * 1.15f;
        }
        else if (manopla != null && !suelta)
        {
            largo = manopla.bounds.size.magnitude * 0.7f;
        }

        // Suelta (sin padre): la manopla puede ir escalada distinto en cada eje y deformaria los dedos.
        // Se monta en el origen y luego cada frame se pone en el centro de la manopla.
        centroLocal = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.center : Vector3.zero;
        raiz = new GameObject("ManoHumana_" + name).transform;
        giroLibre = Quaternion.identity;

        conAsset = ConstruirConAsset();

        if (!conAsset)
            ConstruirDibujada();

        propios = raiz.GetComponentsInChildren<Renderer>(true);
        raiz.SetPositionAndRotation(transform.TransformPoint(centroLocal), transform.rotation);
        CopiarColor();

        if (mangaModelo != null)
        {
            manga = mangaModelo.GetComponent<Renderer>();

            if (manga != null)
                CrearBrazo();
        }
    }

    // ---------- Mano del asset ----------

    private bool ConstruirConAsset()
    {
        GameObject prefab = Resources.Load<GameObject>(RutaMano);

        if (prefab == null)
            return false;

        GameObject inst = Instantiate(prefab, raiz, false);
        inst.name = "Mano";
        Transform t = inst.transform;
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;

        string[,] nombres =
        {
            { "Thumb", "Thumb2", null },
            { "IndexFinger", "Index2", "Index3" },
            { "MiddleFinger", "Middle2", "Middle3" },
            { "RingFinger", "Ring2", "Ring3" },
            { "LittleFinger", "Little2", "Little3" },
        };

        for (int d = 0; d < 5; d++)
            for (int k = 0; k < 3; k++)
                falanges[d, k] = nombres[d, k] != null ? Buscar(t, nombres[d, k]) : null;

        Transform mano = Buscar(t, "Hand");
        Transform punta = Buscar(t, "Bone.009_end");

        if (mano == null || falanges[1, 0] == null || falanges[2, 0] == null || falanges[4, 0] == null)
        {
            Destroy(inst);
            return false;
        }

        huesoMuneca = mano;

        // Todo medido con la mano en el origen sin girar (asi mundo = espacio del prefab).
        Vector3 pMano = mano.position;
        Vector3 pMedio = falanges[2, 0].position;
        Vector3 pPunta = punta != null ? punta.position : (falanges[2, 2] != null ? falanges[2, 2].position : pMedio);
        Vector3 dedos = (pMedio - pMano).normalized;
        Vector3 costado = (falanges[4, 0].position - falanges[1, 0].position).normalized;   // del indice al menique
        Vector3 palma = Vector3.Cross(costado, dedos).normalized;                            // en una mano derecha

        if (assetEsManoIzquierda)
            palma = -palma;

        // Cada hueso se cierra girando hacia la palma.
        for (int d = 0; d < 5; d++)
        {
            for (int k = 0; k < 3; k++)
            {
                Transform b = falanges[d, k];

                if (b == null)
                    continue;

                reposo[d, k] = b.localRotation;
                Vector3 dir = b.childCount > 0 ? (b.GetChild(0).position - b.position).normalized : b.up;
                Vector3 eje = Vector3.Cross(dir, palma);

                if (eje.sqrMagnitude < 1e-6f)
                    eje = costado;

                eje.Normalize();

                if (Vector3.Dot(Quaternion.AngleAxis(20f, eje) * dir, palma) < Vector3.Dot(dir, palma))
                    eje = -eje;

                ejes[d, k] = Quaternion.Inverse(b.rotation) * eje;
            }
        }

        // Tamano, espejo para la otra mano y giro para que los dedos vayan a +Z y el dorso a +Y.
        float escala = largo / Mathf.Max(1e-5f, Vector3.Distance(pMano, pPunta));
        bool espejo = izquierda != assetEsManoIzquierda;
        Vector3 m = new(espejo ? -1f : 1f, 1f, 1f);
        Quaternion q = Quaternion.Inverse(Quaternion.LookRotation(Vector3.Scale(dedos, m), Vector3.Scale(-palma, m)));
        Vector3 centro = Vector3.Lerp(pMano, pPunta, 0.42f);

        t.localScale = m * escala;
        t.localRotation = q;
        t.localPosition = -(q * Vector3.Scale(centro, m * escala));

        foreach (SkinnedMeshRenderer smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        return true;
    }

    private static Transform Buscar(Transform t, string nombre)
    {
        if (t.name == nombre)
            return t;

        for (int i = 0; i < t.childCount; i++)
        {
            Transform r = Buscar(t.GetChild(i), nombre);

            if (r != null)
                return r;
        }

        return null;
    }

    // ---------- Mano de capsulas (si falta el asset) ----------

    private void ConstruirDibujada()
    {
        float L = largo;
        float lado = izquierda ? 1f : -1f;   // hacia donde queda el pulgar (en X)

        // Palma: un huevo aplastado; el centro un poco por detras de los nudillos.
        Pieza(raiz, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.05f * L), Quaternion.identity, new Vector3(0.5f, 0.22f, 0.55f) * L);

        // Cuatro dedos: un poco abiertos en abanico, el corazon el mas largo.
        float[] xs = { 0.15f, 0.05f, -0.05f, -0.15f };
        float[] largos = { 0.21f, 0.23f, 0.215f, 0.17f };

        for (int d = 0; d < 4; d++)
        {
            Transform nudillo = Articulacion(raiz, new Vector3(xs[d] * lado, 0.01f * L, 0.3f * L), Quaternion.Euler(0f, -xs[d] * lado * 25f, 0f));
            float largoDedo = largos[d] * L;
            Hueso(nudillo, largoDedo * 0.55f, 0.065f * L);
            Transform medio = Articulacion(nudillo, new Vector3(0f, 0f, largoDedo * 0.55f), Quaternion.identity);
            Hueso(medio, largoDedo * 0.45f, 0.06f * L);
            Dibujada(d + 1, 0, nudillo);
            Dibujada(d + 1, 1, medio);
        }

        // Pulgar: sale del lado de la palma, hacia delante y hacia fuera.
        Transform basePulgar = Articulacion(raiz, new Vector3(0.22f * L * lado, -0.03f * L, 0.02f * L), Quaternion.Euler(0f, 50f * lado, 0f));
        Hueso(basePulgar, 0.13f * L, 0.072f * L);
        Transform puntaPulgar = Articulacion(basePulgar, new Vector3(0f, 0f, 0.13f * L), Quaternion.identity);
        Hueso(puntaPulgar, 0.11f * L, 0.066f * L);
        Dibujada(0, 0, basePulgar);
        Dibujada(0, 1, puntaPulgar);
    }

    // Las articulaciones dibujadas apuntan a +Z y la palma es -Y: se cierran girando en +X.
    private void Dibujada(int d, int k, Transform t)
    {
        falanges[d, k] = t;
        reposo[d, k] = t.localRotation;
        ejes[d, k] = Vector3.right;
    }

    private static Transform Articulacion(Transform padre, Vector3 pos, Quaternion rot)
    {
        Transform t = new GameObject("Articulacion").transform;
        t.SetParent(padre, false);
        t.localPosition = pos;
        t.localRotation = rot;
        return t;
    }

    // Un trozo de dedo: capsula que va de la articulacion hacia +Z.
    private static void Hueso(Transform articulacion, float largo, float radio)
    {
        float alto = Mathf.Max(largo + radio * 2f * 0.6f, radio * 2f);
        Pieza(articulacion, PrimitiveType.Capsule, new Vector3(0f, 0f, largo * 0.5f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(radio * 2f, alto * 0.5f, radio * 2f));
    }

    private static void Pieza(Transform padre, PrimitiveType tipo, Vector3 pos, Quaternion rot, Vector3 escala)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = "TrozoMano";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }

    // ---------- Brazo de goma ----------

    private void CrearBrazo()
    {
        GameObject go = new("Brazo");
        brazo = go.transform;
        brazo.SetParent(raiz, false);

        brazoMalla = new Mesh { name = "BrazoGoma" };
        brazoMalla.MarkDynamic();
        int n = (TramosBrazo + 1) * LadosBrazo;
        brazoPuntos = new Vector3[n];
        brazoNormales = new Vector3[n];
        int[] tris = new int[TramosBrazo * LadosBrazo * 6];
        int w = 0;

        for (int i = 0; i < TramosBrazo; i++)
        {
            for (int j = 0; j < LadosBrazo; j++)
            {
                int a = i * LadosBrazo + j;
                int b = (i + 1) * LadosBrazo + j;
                int c = i * LadosBrazo + (j + 1) % LadosBrazo;
                int d = (i + 1) * LadosBrazo + (j + 1) % LadosBrazo;

                // Hacia fuera: (a, c, d) y (a, d, b).
                tris[w++] = a; tris[w++] = c; tris[w++] = d;
                tris[w++] = a; tris[w++] = d; tris[w++] = b;
            }
        }

        brazoMalla.vertices = brazoPuntos;
        brazoMalla.normals = brazoNormales;
        brazoMalla.triangles = tris;

        go.AddComponent<MeshFilter>().sharedMesh = brazoMalla;
        brazoRender = go.AddComponent<MeshRenderer>();
        brazoRender.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        // Puno en la muneca (lo coloca ActualizarBrazo).
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        p.name = "PunoManga";
        Destroy(p.GetComponent<Collider>());
        puno = p.transform;
        puno.SetParent(brazo, false);
        punoRender = p.GetComponent<MeshRenderer>();
        punoRender.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        CopiarColorBrazo();
    }

    // Tubo que sale de dentro de la manga, cuelga un poco (codo blando) y entra en la muneca.
    private void ActualizarBrazo(bool ver)
    {
        if (brazo == null)
            return;

        // La suelta lleva brazo aunque tu personaje este escondido (primera persona): solo coge el color de la manga.
        bool mostrar = ver && manga != null && (suelta ? referencia != null : manga.enabled && manga.gameObject.activeInHierarchy);

        if (brazoRender.enabled != mostrar)
            brazoRender.enabled = mostrar;

        if (punoRender != null && punoRender.enabled != mostrar)
            punoRender.enabled = mostrar;

        if (!mostrar)
            return;

        Bounds caja = manga.bounds;
        Vector3 fin = Muneca;
        Vector3 inicio = suelta ? referencia.TransformPoint(hombroLocal) : Vector3.Lerp(caja.center, caja.ClosestPoint(fin), 0.6f);
        float distancia = Vector3.Distance(inicio, fin);

        if (distancia < 1e-4f)
        {
            brazoRender.enabled = false;
            if (punoRender != null) punoRender.enabled = false;
            return;
        }

        Vector3 e = caja.extents;
        float rInicio = suelta ? 0.2f * largo : Mathf.Clamp(Mathf.Min(e.x, e.y, e.z) * 0.7f, 0.12f * largo, 0.28f * largo);
        float rFin = 0.14f * largo;
        Vector3 codo = (inicio + fin) * 0.5f + Vector3.down * distancia * 0.18f;

        // En los personajes el codo sale hacia fuera, por el lado de su hombro, y algo mas abajo: asi, al llevarse la
        // mano a la boca (el puro) o al otro lado, el brazo rodea el cuerpo y no le cruza la cara ni el pecho.
        if (!suelta)
        {
            Vector3 fuera = inicio - transform.root.position;
            fuera.y = 0f;

            if (fuera.sqrMagnitude > 1e-6f)
                codo += fuera.normalized * (distancia * 0.32f) + Vector3.down * (distancia * 0.1f);
        }

        // MUNECA: el ultimo tramo (el antebrazo) entra en la mano en la direccion de la mano, no en diagonal.
        // Asi la mano parece girar en la muneca en vez de estar pegada de cualquier manera al final del tubo.
        Vector3 haciaDedos = raiz.forward;
        Vector3 p1 = inicio + (codo - inicio) * 0.9f;
        Vector3 p2 = fin - haciaDedos * (distancia * 0.35f);
        Vector3 normalAntes = Vector3.zero;

        for (int i = 0; i <= TramosBrazo; i++)
        {
            float u = i / (float)TramosBrazo;
            float v = 1f - u;
            Vector3 p = v * v * v * inicio + 3f * v * v * u * p1 + 3f * v * u * u * p2 + u * u * u * fin;
            Vector3 tangente = (3f * v * v * (p1 - inicio) + 6f * v * u * (p2 - p1) + 3f * u * u * (fin - p2)).normalized;

            // Normal que va girando poco a poco con el tubo (sin retorcerse).
            Vector3 normal = i == 0 ? Vector3.Cross(tangente, Vector3.up) : Vector3.ProjectOnPlane(normalAntes, tangente);

            if (normal.sqrMagnitude < 1e-6f)
                normal = Vector3.Cross(tangente, Vector3.forward);

            normal.Normalize();
            normalAntes = normal;
            Vector3 binormal = Vector3.Cross(tangente, normal);

            // Mas gordo arriba, se estrecha hacia la muneca.
            float r = Mathf.Lerp(rInicio, rFin, Mathf.SmoothStep(0f, 1f, u));

            for (int j = 0; j < LadosBrazo; j++)
            {
                float ang = j * Mathf.PI * 2f / LadosBrazo;
                Vector3 radial = Mathf.Cos(ang) * normal + Mathf.Sin(ang) * binormal;
                int k = i * LadosBrazo + j;
                brazoPuntos[k] = brazo.InverseTransformPoint(p + radial * r);
                brazoNormales[k] = brazo.InverseTransformDirection(radial);
            }
        }

        brazoMalla.vertices = brazoPuntos;
        brazoMalla.normals = brazoNormales;
        brazoMalla.RecalculateBounds();

        // El puno de la manga: un rodete en la muneca que tapa la junta entre brazo y mano (como el elastico de
        // una manga o un guante).
        if (puno != null)
        {
            puno.SetPositionAndRotation(fin - haciaDedos * (rFin * 0.35f), Quaternion.LookRotation(haciaDedos, raiz.up));
            puno.localScale = new Vector3(rFin * 2.15f, rFin * 2.15f, rFin * 0.9f);
        }
    }

    private Transform puno;
    private MeshRenderer punoRender;

    // Mismo material y color que la manga.
    private void CopiarColorBrazo()
    {
        if (manga == null || brazoRender == null)
            return;

        if (manga.sharedMaterial != null)
            brazoRender.sharedMaterial = manga.sharedMaterial;

        manga.GetPropertyBlock(bloqueBrazo, 0);
        brazoRender.SetPropertyBlock(bloqueBrazo);

        if (punoRender != null)
        {
            punoRender.sharedMaterial = brazoRender.sharedMaterial;
            punoRender.SetPropertyBlock(bloqueBrazo);
        }
    }

    // Mismo material y color que la manopla (el traje de la taquilla tambien la tine).
    private void CopiarColor()
    {
        if (fuenteColor == null || propios == null)
            return;

        Material m = fuenteColor.sharedMaterial;
        fuenteColor.GetPropertyBlock(bloque, 0);

        foreach (Renderer r in propios)
        {
            if (r == null || r == brazoRender)
                continue;

            if (m != null)
                r.sharedMaterial = m;

            r.SetPropertyBlock(bloque);
        }
    }

    private void LateUpdate()
    {
        if (raiz == null)
            return;

        // La manopla y el pulgar del modelo no se dibujan (pero siguen ahi para moverse y esconderse).
        if (manopla != null) manopla.forceRenderingOff = true;
        if (pulgarModelo != null) pulgarModelo.forceRenderingOff = true;

        // Si se esconde la manopla (primera persona), la mano tambien. La suelta se ve mientras la colocan.
        if (suelta && Time.time - ultimaOrden > 0.1f)
            verSuelta = false;

        bool ver = suelta ? verSuelta && referencia != null : manopla == null || manopla.enabled;

        foreach (Renderer r in propios)
            if (r != null && r.enabled != ver)
                r.enabled = ver;

        if (Time.time >= proximoColor)
        {
            proximoColor = Time.time + 0.5f;
            CopiarColor();
            CopiarColorBrazo();
        }

        // Sin ordenes recientes: mano relajada, girada como la manopla.
        if (!ver && suelta)
        {
            ActualizarBrazo(false);
            return;
        }

        if (Time.time - ultimaOrden > 0.25f && !suelta)
        {
            cerrarDedos = 0.3f;
            cerrarPulgar = 0.2f;
            hayGiro = false;
        }

        float k = 1f - Mathf.Exp(-Time.deltaTime * 12f);
        if (suelta)
        {
            // Pegada a lo que sujeta (sin suavizar el sitio, que si no se queda atras al mover la cabeza).
            raiz.SetPositionAndRotation(referencia.TransformPoint(posLocal),
                Quaternion.LookRotation(referencia.TransformDirection(dedosLocal), referencia.TransformDirection(dorsoLocal)));
        }
        else
            raiz.position = transform.TransformPoint(centroLocal);

        if (!suelta && hayGiro)
        {
            giroAhora = Quaternion.Slerp(giroAhora, giroQuiero, k);
            raiz.rotation = giroAhora;
            // Por si deja de recibir ordenes: se queda girada asi respecto a la manopla.
            giroLibre = Quaternion.Inverse(transform.rotation) * giroAhora;
        }
        else if (!suelta)
        {
            raiz.rotation = transform.rotation * giroLibre;
        }

        cerrarAhora = Mathf.Lerp(cerrarAhora, cerrarDedos, k);
        pulgarAhora = Mathf.Lerp(pulgarAhora, cerrarPulgar, k);

        // Cerrar = girar cada falange hacia la palma; la punta se cierra algo menos que el nudillo.
        float[] maximo = conAsset ? CierreAsset : CierreDibujada;

        for (int d = 1; d < 5; d++)
        {
            float extra = (d - 1) * 0.06f;   // el menique se cierra un poco mas
            float c = Mathf.Clamp01(cerrarAhora + extra);

            for (int f = 0; f < 3; f++)
                Curvar(d, f, maximo[f] * c);
        }

        Curvar(0, 0, (conAsset ? 30f : 35f) * pulgarAhora);
        Curvar(0, 1, (conAsset ? 45f : 55f) * pulgarAhora);

        ActualizarBrazo(ver);
    }

    private void Curvar(int d, int f, float grados)
    {
        Transform t = falanges[d, f];

        if (t != null)
            t.localRotation = reposo[d, f] * Quaternion.AngleAxis(grados, ejes[d, f]);
    }

    // Si se apaga el personaje (cambio de silla, menu...), la mano se va con el.
    private void OnEnable()
    {
        if (raiz != null) raiz.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (raiz != null) raiz.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (manopla != null) manopla.forceRenderingOff = false;
        if (pulgarModelo != null) pulgarModelo.forceRenderingOff = false;

        if (brazoMalla != null)
            Destroy(brazoMalla);

        if (raiz != null)
            Destroy(raiz.gameObject);
    }
}
