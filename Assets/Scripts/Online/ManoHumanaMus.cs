using UnityEngine;

// MANO CON DEDOS (estilo dibujo animado: palma, cuatro dedos de dos falanges y pulgar, como un guante).
// Se pone encima de la manopla del modelo (que se deja de dibujar) y sigue todos sus movimientos.
// Quien la maneja le dice cada frame hacia donde apunta (Orientar) y cuanto cierra los dedos (Postura);
// si nadie le dice nada, se queda relajada como estaba.
//
// Ejes de la mano: +Z hacia donde apuntan los dedos, +Y el dorso, -Y la palma.
// Va despues de GestosMus (que mueve la manopla) para seguirla en el mismo frame.
[DefaultExecutionOrder(100)]
public class ManoHumanaMus : MonoBehaviour
{
    private Transform raiz;
    private readonly Transform[,] falanges = new Transform[5, 2];   // 0 = pulgar, 1..4 = indice..menique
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
    private readonly MaterialPropertyBlock bloque = new();

    public static ManoHumanaMus Poner(Transform manoplaModelo, Transform pulgar, bool esIzquierda)
    {
        if (manoplaModelo == null)
            return null;

        ManoHumanaMus m = manoplaModelo.GetComponent<ManoHumanaMus>();

        if (m == null)
        {
            m = manoplaModelo.gameObject.AddComponent<ManoHumanaMus>();
            m.Construir(pulgar, esIzquierda);
        }

        return m;
    }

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

    private void Construir(Transform pulgar, bool esIzquierda)
    {
        izquierda = esIzquierda;
        manopla = GetComponent<Renderer>();
        pulgarModelo = pulgar != null ? pulgar.GetComponent<Renderer>() : null;

        // Del tamano de la manopla (un pelin mas larga, que los dedos estiran la mano).
        largo = 0.05f;
        MeshFilter mf = GetComponent<MeshFilter>();

        if (mf != null && mf.sharedMesh != null)
        {
            Vector3 s = Vector3.Scale(mf.sharedMesh.bounds.size, transform.lossyScale);
            largo = Mathf.Max(s.x, s.y, s.z) * 1.15f;
        }
        else if (manopla != null)
        {
            largo = manopla.bounds.size.magnitude * 0.7f;
        }

        // Suelta (sin padre): la manopla puede ir escalada distinto en cada eje y deformaria los dedos.
        // Cada frame se pone en el centro de la manopla.
        centroLocal = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.center : Vector3.zero;
        raiz = new GameObject("ManoHumana_" + name).transform;
        raiz.SetPositionAndRotation(transform.TransformPoint(centroLocal), transform.rotation);
        giroLibre = Quaternion.identity;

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
            falanges[d + 1, 0] = nudillo;
            float largoDedo = largos[d] * L;
            Hueso(nudillo, largoDedo * 0.55f, 0.065f * L);
            Transform medio = Articulacion(nudillo, new Vector3(0f, 0f, largoDedo * 0.55f), Quaternion.identity);
            falanges[d + 1, 1] = medio;
            Hueso(medio, largoDedo * 0.45f, 0.06f * L);
        }

        // Pulgar: sale del lado de la palma, hacia delante y hacia fuera.
        Transform basePulgar = Articulacion(raiz, new Vector3(0.22f * L * lado, -0.03f * L, 0.02f * L), Quaternion.Euler(0f, 50f * lado, 0f));
        falanges[0, 0] = basePulgar;
        Hueso(basePulgar, 0.13f * L, 0.072f * L);
        Transform puntaPulgar = Articulacion(basePulgar, new Vector3(0f, 0f, 0.13f * L), Quaternion.identity);
        falanges[0, 1] = puntaPulgar;
        Hueso(puntaPulgar, 0.11f * L, 0.066f * L);

        propios = raiz.GetComponentsInChildren<Renderer>(true);
        CopiarColor();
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

    // Mismo material y color que la manopla (el traje de la taquilla tambien la tine).
    private void CopiarColor()
    {
        if (manopla == null || propios == null)
            return;

        Material m = manopla.sharedMaterial;
        manopla.GetPropertyBlock(bloque, 0);

        foreach (Renderer r in propios)
        {
            if (r == null)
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

        // Si se esconde la manopla (primera persona), la mano tambien.
        bool ver = manopla == null || manopla.enabled;

        foreach (Renderer r in propios)
            if (r != null && r.enabled != ver)
                r.enabled = ver;

        if (Time.time >= proximoColor)
        {
            proximoColor = Time.time + 0.5f;
            CopiarColor();
        }

        // Sin ordenes recientes: mano relajada, girada como la manopla.
        if (Time.time - ultimaOrden > 0.25f)
        {
            cerrarDedos = 0.3f;
            cerrarPulgar = 0.2f;
            hayGiro = false;
        }

        float k = 1f - Mathf.Exp(-Time.deltaTime * 12f);
        raiz.position = transform.TransformPoint(centroLocal);

        if (hayGiro)
        {
            giroAhora = Quaternion.Slerp(giroAhora, giroQuiero, k);
            raiz.rotation = giroAhora;
            // Por si deja de recibir ordenes: se queda girada asi respecto a la manopla.
            giroLibre = Quaternion.Inverse(transform.rotation) * giroAhora;
        }
        else
        {
            raiz.rotation = transform.rotation * giroLibre;
        }

        cerrarAhora = Mathf.Lerp(cerrarAhora, cerrarDedos, k);
        pulgarAhora = Mathf.Lerp(pulgarAhora, cerrarPulgar, k);

        // Cerrar = girar cada falange hacia la palma (-Y): en X positivo.
        for (int d = 1; d < 5; d++)
        {
            float extra = (d - 1) * 0.06f;   // el menique se cierra un poco mas
            CurvarFalange(falanges[d, 0], 70f * Mathf.Clamp01(cerrarAhora + extra));
            CurvarFalange(falanges[d, 1], 85f * Mathf.Clamp01(cerrarAhora + extra));
        }

        CurvarFalange(falanges[0, 0], 35f * pulgarAhora, 50f * (izquierda ? 1f : -1f) * (1f - pulgarAhora * 0.6f));
        CurvarFalange(falanges[0, 1], 55f * pulgarAhora);
    }

    private void CurvarFalange(Transform t, float grados, float abrir = float.NaN)
    {
        if (t == null)
            return;

        Vector3 e = t.localEulerAngles;
        float y = float.IsNaN(abrir) ? e.y : abrir;
        t.localRotation = Quaternion.Euler(grados, y, 0f);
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

        if (raiz != null)
            Destroy(raiz.gameObject);
    }
}
