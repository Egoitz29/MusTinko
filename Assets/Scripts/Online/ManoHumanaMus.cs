using UnityEngine;

// MANO CON DEDOS: la mano Tinko (palma gorda, tres dedos y pulgar, de color piel; ver ConstruirTinko) o, con
// manoTinko = false, la del asset "Stylized - Simple Hands" (Resources/Manos/WhiteHand). Los dedos se doblan por
// codigo, y un brazo con codo sale de la manga hasta la muneca, con el rodete de la manga en la muneca.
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

    // Mano Tinko (variante D de Docs/Renders/brazos_v2.png): palma gorda, tres dedos y pulgar, de color piel.
    // A false vuelve la mano del asset Simple Hands.
    public static bool manoTinko = true;

    // La mano Tinko se medía con la manopla del modelo y salía el doble de grande que las cartas (las tapaba enteras).
    // En la maqueta la mano mide unos tres cuartos del alto de una carta.
    public const float TamanoTinko = 0.6f;

    // Largo de lo que se ve de la mano (la Tinko es más pequeña que la manopla a la que sustituye).
    private float LargoVisible => manoTinko && !conAsset ? largo * TamanoTinko : largo;

    private const string RutaMano = "Manos/WhiteHand";
    private const int LadosBrazo = 10, TramosBrazo = 18;
    private static readonly float[] CierreAsset = { 60f, 80f, 55f }, CierreDibujada = { 70f, 85f, 0f }, CierreTinko = { 55f, 60f, 40f };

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

    // Largo de la mano que se ve (de la muneca a la punta del dedo corazon, mas o menos).
    public float Largo => LargoVisible;

    // Medio grueso de la palma: lo que hay que separar su centro de lo que toca para que no lo atraviese.
    public float MedioGrueso => manoTinko && !conAsset ? 0.2f * LargoVisible : 0.11f * largo;

    // Donde empieza la mano (donde acaba el brazo).
    public Vector3 Muneca => huesoMuneca != null ? huesoMuneca.position : raiz.TransformPoint(0f, 0f, -(manoTinko && !conAsset ? 0.38f : 0.3f) * LargoVisible);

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

        conAsset = !manoTinko && ConstruirConAsset();

        if (!conAsset)
        {
            if (manoTinko)
                ConstruirTinko();
            else
                ConstruirDibujada();
        }

        // La mano Tinko va de piel: se copia el cuello del personaje, que lleva el tono elegido en la taquilla.
        if (manoTinko && !suelta)
        {
            foreach (Renderer r in transform.root.GetComponentsInChildren<Renderer>(true))
                if (r.name.EndsWith("_Cuello"))
                {
                    fuenteColor = r;
                    break;
                }
        }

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

    // ---------- Mano Tinko (variante D) ----------
    // Como la maqueta de Blender (Herramientas/Blender/maqueta_brazos_v2.py): una palma gorda y redonda, tres dedos
    // gordos (indice, corazon y anular, pegados) y un pulgar grueso. Los dedos se doblan igual que los de capsulas.
    private void ConstruirTinko()
    {
        float L = largo * TamanoTinko;
        float lado = izquierda ? 1f : -1f;   // hacia donde queda el pulgar (en X)

        // Palma: ancha y gorda, de la muneca a los nudillos.
        Pieza(raiz, PrimitiveType.Sphere, new Vector3(0f, 0f, -0.02f * L), Quaternion.identity, new Vector3(0.66f, 0.4f, 0.62f) * L);
        // Muneca: un poco mas estrecha, para que la mano no salga directamente del rodete.
        Pieza(raiz, PrimitiveType.Sphere, new Vector3(0f, 0f, -0.3f * L), Quaternion.identity, new Vector3(0.52f, 0.44f, 0.36f) * L);

        float[] xs = { 0.17f, 0f, -0.17f };   // gordos y juntos, como en la maqueta (separados parecian orejas de conejo)
        float[] largos = { 0.36f, 0.4f, 0.34f };

        for (int d = 0; d < 3; d++)
        {
            Transform nudillo = Articulacion(raiz, new Vector3(xs[d] * lado, 0.02f * L, 0.22f * L), Quaternion.Euler(0f, -xs[d] * lado * 6f, 0f));
            float l = largos[d] * L;
            Hueso(nudillo, l * 0.4f, 0.12f * L);
            Transform medio = Articulacion(nudillo, new Vector3(0f, 0f, l * 0.4f), Quaternion.identity);
            Hueso(medio, l * 0.33f, 0.115f * L);
            Transform punta = Articulacion(medio, new Vector3(0f, 0f, l * 0.33f), Quaternion.identity);
            Hueso(punta, l * 0.27f, 0.105f * L);
            Dibujada(d + 1, 0, nudillo);
            Dibujada(d + 1, 1, medio);
            Dibujada(d + 1, 2, punta);
        }

        // Pulgar gordo: sale del lado de la palma, hacia delante y hacia fuera.
        Transform basePulgar = Articulacion(raiz, new Vector3(0.27f * L * lado, -0.06f * L, -0.08f * L), Quaternion.Euler(0f, 45f * lado, 0f));
        Hueso(basePulgar, 0.16f * L, 0.12f * L);
        Transform puntaPulgar = Articulacion(basePulgar, new Vector3(0f, 0f, 0.16f * L), Quaternion.identity);
        Hueso(puntaPulgar, 0.13f * L, 0.11f * L);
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
        // Dos trozos: la manga (del hombro hasta pasado el codo) y, con la mano Tinko, el antebrazo de piel
        // (la manga va remangada, como en la variante D de la maqueta). Cada uno con su material.
        int corte = manoTinko && !conAsset ? AnilloRemangue : TramosBrazo;
        System.Collections.Generic.List<int> trisManga = new(), trisPiel = new();

        for (int i = 0; i < TramosBrazo; i++)
        {
            var tris = i < corte ? trisManga : trisPiel;

            for (int j = 0; j < LadosBrazo; j++)
            {
                int a = i * LadosBrazo + j;
                int b = (i + 1) * LadosBrazo + j;
                int c = i * LadosBrazo + (j + 1) % LadosBrazo;
                int d = (i + 1) * LadosBrazo + (j + 1) % LadosBrazo;

                // Hacia fuera: (a, c, d) y (a, d, b).
                tris.Add(a); tris.Add(c); tris.Add(d);
                tris.Add(a); tris.Add(d); tris.Add(b);
            }
        }

        brazoMalla.vertices = brazoPuntos;
        brazoMalla.normals = brazoNormales;
        brazoMalla.subMeshCount = trisPiel.Count > 0 ? 2 : 1;
        brazoMalla.SetTriangles(trisManga, 0);

        if (trisPiel.Count > 0)
            brazoMalla.SetTriangles(trisPiel, 1);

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

    // Brazo que sale de dentro de la manga, dobla el codo hacia fuera y entra en la muneca.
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

        // Brazo con CODO de verdad (hombro -> codo -> muneca), como el tuyo en primera persona:
        //  - Dos tramos iguales algo mas largos que la mitad: siempre queda doblado, con el mismo angulo.
        //  - El codo sale hacia fuera (por el lado de su hombro) y hacia abajo. Asi se ve el brazo contra el fondo:
        //    antes iba por delante de la barriga, del mismo color que la ropa, y parecia que las manos flotaban.
        //    Tambien hace que, al llevarse la mano a la boca (el puro), el brazo rodee el cuerpo y no cruce la cara.
        //  - Grosor de dibujo animado y un puno de manga algo mas oscuro en la muneca.
        Vector3 e = caja.extents;
        float rInicio = suelta ? 0.22f * largo : Mathf.Clamp(Mathf.Min(e.x, e.y, e.z) * 0.8f, 0.17f * largo, 0.3f * largo);
        bool remangado = manoTinko && !conAsset;
        // Con la mano Tinko, la muneca es tan ancha como la de la mano (la mano ya no tiene el tamano de la manopla).
        float rFin = remangado ? 0.26f * LargoVisible : 0.17f * largo;
        float rCodo = remangado ? Mathf.Max(rFin * 1.5f, Mathf.Lerp(rInicio, rFin, 0.4f)) : Mathf.Lerp(rInicio, rFin, 0.4f);
        float rPiel = rFin * 1.12f;   // el antebrazo de piel, al salir del rodete

        Vector3 eje = (fin - inicio) / distancia;
        Vector3 fuera = suelta ? Vector3.zero : inicio - transform.root.position;
        fuera.y = 0f;
        fuera = fuera.sqrMagnitude > 1e-6f ? fuera.normalized : Vector3.zero;

        float tramo = distancia * 0.62f;
        float salida = Mathf.Sqrt(Mathf.Max(0f, tramo * tramo - distancia * distancia * 0.25f));
        Vector3 polo = Vector3.ProjectOnPlane(Vector3.down * 0.8f + fuera, eje);
        polo = polo.sqrMagnitude > 1e-6f ? polo.normalized : Vector3.ProjectOnPlane(Vector3.down, eje).normalized;
        Vector3 codo = inicio + eje * (distancia * 0.5f) + polo * salida;

        // CODO EN LA MESA (como en una timba de verdad): si alguien dice donde apoyarlo, el codo se va alli.
        // Se levanta solo si la mano se aleja mucho (brazos en alto al celebrar) o baja de la mesa.
        float objetivoApoyo = 0f;
        Vector3 apoyo = apoyoCodo + Vector3.up * rCodo;

        if (!suelta && Time.time - momentoApoyo < 0.25f)
        {
            float brazoSuperior = Vector3.Distance(inicio, apoyo);
            float antebrazo = Vector3.Distance(apoyo, fin);
            objetivoApoyo = 1f - Mathf.InverseLerp(brazoSuperior * 1.5f, brazoSuperior * 2.2f, antebrazo);

            if (fin.y < apoyoCodo.y)   // solo si la mano baja de la mesa (a ras de ella, el antebrazo va tumbado)
                objetivoApoyo = 0f;
        }

        pesoApoyo = Mathf.MoveTowards(pesoApoyo, objetivoApoyo, Time.deltaTime * 3f);

        if (pesoApoyo > 0.001f)
            codo = Vector3.Lerp(codo, apoyo, Mathf.SmoothStep(0f, 1f, pesoApoyo));

        // MUNECA: el ultimo tramo (el antebrazo) entra en la mano en la direccion de la mano, no en diagonal.
        // Asi la mano parece girar en la muneca en vez de estar pegada de cualquier manera al final del tubo.
        Vector3 haciaDedos = raiz.forward;
        Vector3 dirBrazo = (codo - inicio).normalized;
        Vector3 dirAntebrazo = (fin - codo).normalized;
        float curva = Mathf.Min(tramo * 0.25f, Vector3.Distance(inicio, codo) * 0.4f, Vector3.Distance(codo, fin) * 0.4f);
        Vector3 antesCodo = codo - dirBrazo * curva;
        Vector3 despuesCodo = codo + dirAntebrazo * curva;
        float largoAntebrazo = Vector3.Distance(despuesCodo, fin);
        Vector3 c1 = despuesCodo + dirAntebrazo * (largoAntebrazo * 0.35f);
        Vector3 c2 = fin - haciaDedos * (largoAntebrazo * 0.35f);

        for (int i = 0; i <= TramosBrazo; i++)
        {
            float r;

            if (i <= AnillosBrazo)
            {
                float u = i / (float)AnillosBrazo;
                rutaBrazo[i] = Vector3.Lerp(inicio, antesCodo, u);
                r = Mathf.Lerp(rInicio, rCodo, u);
            }
            else if (i <= AnillosBrazo + AnillosCodo)
            {
                float u = (i - AnillosBrazo) / (float)AnillosCodo, v = 1f - u;
                rutaBrazo[i] = v * v * antesCodo + 2f * v * u * codo + u * u * despuesCodo;
                r = rCodo;
            }
            else
            {
                float u = (i - AnillosBrazo - AnillosCodo) / (float)(TramosBrazo - AnillosBrazo - AnillosCodo), v = 1f - u;
                rutaBrazo[i] = v * v * v * despuesCodo + 3f * v * v * u * c1 + 3f * v * u * u * c2 + u * u * u * fin;
                r = Mathf.Lerp(rCodo, rFin, Mathf.SmoothStep(0f, 1f, u));

                // Remangado: la manga acaba en el rodete y de ahi sale el antebrazo, mas fino, de piel.
                if (remangado && i >= AnilloRemangue)
                    r = Mathf.Lerp(rPiel, rFin, Mathf.InverseLerp(AnilloRemangue, TramosBrazo, i));
            }

            radiosBrazo[i] = r;
        }

        Vector3 normalAntes = Vector3.zero;

        for (int i = 0; i <= TramosBrazo; i++)
        {
            Vector3 p = rutaBrazo[i];
            Vector3 tangente = (rutaBrazo[Mathf.Min(i + 1, TramosBrazo)] - rutaBrazo[Mathf.Max(i - 1, 0)]).normalized;

            // Normal que va girando poco a poco con el tubo (sin retorcerse).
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
                int k = i * LadosBrazo + j;
                brazoPuntos[k] = brazo.InverseTransformPoint(p + radial * radiosBrazo[i]);
                brazoNormales[k] = brazo.InverseTransformDirection(radial);
            }
        }

        brazoMalla.vertices = brazoPuntos;
        brazoMalla.normals = brazoNormales;
        brazoMalla.RecalculateBounds();

        // El puno de la manga: un rodete en la muneca que tapa la junta entre brazo y mano (como el elastico de
        // una manga o un guante). Va un poco mas oscuro que la manga para que se lea donde acaba el brazo.
        // Con la manga remangada (mano Tinko), el rodete va donde acaba la manga, pasado el codo.
        if (puno != null && remangado)
        {
            int k = AnilloRemangue;
            Vector3 ejeRodete = (rutaBrazo[k + 1] - rutaBrazo[k - 1]).normalized;
            float rr = Mathf.Max(radiosBrazo[k - 1], rPiel);
            puno.SetPositionAndRotation(rutaBrazo[k], Quaternion.LookRotation(ejeRodete, raiz.up));
            puno.localScale = new Vector3(rr * 2.5f, rr * 2.5f, rr * 1.2f);
        }
        else if (puno != null)
        {
            puno.SetPositionAndRotation(fin - haciaDedos * (rFin * 0.4f), Quaternion.LookRotation(haciaDedos, raiz.up));
            puno.localScale = new Vector3(rFin * 2.5f, rFin * 2.5f, rFin * 1.1f);
        }
    }

    private const int AnillosBrazo = 5, AnillosCodo = 4;   // el resto es el antebrazo
    private const int AnilloRemangue = AnillosBrazo + AnillosCodo + 2;   // donde acaba la manga remangada

    // Donde apoya el codo (un punto de la superficie de la mesa). Hay que decirlo cada frame.
    private Vector3 apoyoCodo;
    private float momentoApoyo = -10f, pesoApoyo;
    public float PesoApoyo => pesoApoyo;

    public void ApoyarCodo(Vector3 puntoEnLaMesa)
    {
        apoyoCodo = puntoEnLaMesa;
        momentoApoyo = Time.time;
    }
    private readonly Vector3[] rutaBrazo = new Vector3[TramosBrazo + 1];
    private readonly float[] radiosBrazo = new float[TramosBrazo + 1];

    private Transform puno;
    private MeshRenderer punoRender;
    private MaterialPropertyBlock bloquePuno, bloquePiel;

    // Mismo material y color que la manga.
    private void CopiarColorBrazo()
    {
        if (manga == null || brazoRender == null)
            return;

        manga.GetPropertyBlock(bloqueBrazo, 0);

        if (brazoMalla.subMeshCount > 1 && fuenteColor != null)
        {
            // Manga y antebrazo de piel (del color de la mano).
            if (manga.sharedMaterial != null && fuenteColor.sharedMaterial != null)
                brazoRender.sharedMaterials = new[] { manga.sharedMaterial, fuenteColor.sharedMaterial };

            bloquePiel ??= new MaterialPropertyBlock();
            fuenteColor.GetPropertyBlock(bloquePiel, 0);
            brazoRender.SetPropertyBlock(bloqueBrazo, 0);
            brazoRender.SetPropertyBlock(bloquePiel, 1);
        }
        else
        {
            if (manga.sharedMaterial != null)
                brazoRender.sharedMaterial = manga.sharedMaterial;

            brazoRender.SetPropertyBlock(bloqueBrazo);
        }

        if (punoRender != null)
        {
            punoRender.sharedMaterial = brazoRender.sharedMaterial;
            Material mat = brazoRender.sharedMaterial;
            Color baseColor = bloqueBrazo.HasColor("_BaseColor") ? bloqueBrazo.GetColor("_BaseColor")
                : mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            bloquePuno ??= new MaterialPropertyBlock();
            manga.GetPropertyBlock(bloquePuno, 0);   // con el mismo brillo que la manga (sin el, el rodete salia casi negro)
            Color oscuro = new(baseColor.r * 0.72f, baseColor.g * 0.72f, baseColor.b * 0.72f, baseColor.a);
            bloquePuno.SetColor("_BaseColor", oscuro);
            bloquePuno.SetColor("_Color", oscuro);
            punoRender.SetPropertyBlock(bloquePuno);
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
        float[] maximo = conAsset ? CierreAsset : manoTinko ? CierreTinko : CierreDibujada;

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
