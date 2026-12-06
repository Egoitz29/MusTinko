using UnityEngine;

// Particulas pequenas para los complementos y la taquilla: destellos de oro, polvo y chispas.
// Todo se hace en codigo (texturas incluidas) y cada efecto mide su tamano con lo que adorna.
public static class EfectosMus
{
    private static Material materialSuave, materialEstrella;

    // Un destello en forma de estrella que aparece, gira un poco y se apaga.
    public static ParticleSystem CrearDestellos(Transform padre, Vector3 posicionLocal, float tamano)
    {
        ParticleSystem ps = Nuevo("Destellos", padre, posicionLocal, MaterialEstrella(), false);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = 0.55f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.8f, tamano * 1.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 0.5f);
        main.startColor = new Color(1f, 0.95f, 0.75f);
        main.maxParticles = 4;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;

        ParticleSystem.SizeOverLifetimeModule s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

        ParticleSystem.RotationOverLifetimeModule r = ps.rotationOverLifetime;
        r.enabled = true;
        r.z = 2.5f;

        ps.Play();
        return ps;
    }

    // Nubecilla de polvo (al ponerse un sombrero o la txapela).
    public static void Polvo(Vector3 posicion, float tamano)
    {
        ParticleSystem ps = Nuevo("Polvo", null, posicion, MaterialSuave(), true);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(tamano * 0.6f, tamano * 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.25f, tamano * 0.45f);
        main.startColor = new Color(0.86f, 0.8f, 0.7f, 0.6f);
        main.gravityModifier = -0.02f;

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = tamano * 0.45f;
        sh.rotation = new Vector3(90f, 0f, 0f);

        ParticleSystem.LimitVelocityOverLifetimeModule frena = ps.limitVelocityOverLifetime;
        frena.enabled = true;
        frena.dampen = 0.15f;
        frena.limit = 0f;

        Desvanecer(ps, 0.6f, 2.2f);
        ps.Emit(16);
    }

    // Chispas de oro que saltan y caen (al comprar algo).
    public static void Chispas(Vector3 posicion, float tamano)
    {
        ParticleSystem ps = Nuevo("Chispas", null, posicion, MaterialEstrella(), true);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(tamano * 1.5f, tamano * 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.08f, tamano * 0.16f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.97f, 0.8f));
        main.gravityModifier = 0.35f * tamano;

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Hemisphere;
        sh.radius = tamano * 0.2f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.RotationOverLifetimeModule r = ps.rotationOverLifetime;
        r.enabled = true;
        r.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

        Desvanecer(ps, 1f, 1f);
        ps.Emit(28);
    }

    private static void Desvanecer(ParticleSystem ps, float alfa, float crece)
    {
        ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
        c.enabled = true;
        Gradient g = new();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(alfa, 0f), new GradientAlphaKey(alfa * 0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        c.color = g;

        ParticleSystem.SizeOverLifetimeModule s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, crece));
    }

    private static ParticleSystem Nuevo(string nombre, Transform padre, Vector3 posicion, Material mat, bool deUnaVez)
    {
        GameObject go = new(nombre);

        if (padre != null)
        {
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posicion;
            Vector3 l = padre.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(1e-6f, l.x), 1f / Mathf.Max(1e-6f, l.y), 1f / Mathf.Max(1e-6f, l.z));
        }
        else
        {
            go.transform.position = posicion;
        }

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        if (deUnaVez)
            main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled = true;

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;

        if (deUnaVez)
            ps.Play();

        return ps;
    }

    public static Material MaterialSuave()
    {
        if (materialSuave == null)
            materialSuave = CrearMaterial("EfectoSuave", (dx, dy) =>
            {
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                return a * a * (3f - 2f * a);
            }, false);

        return materialSuave;
    }

    private static Material MaterialEstrella()
    {
        // Cruz de cuatro puntas con el centro brillante; se suma a lo de detras (brilla).
        if (materialEstrella == null)
            materialEstrella = CrearMaterial("EfectoEstrella", (dx, dy) =>
            {
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float rayo = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(dx) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dy)),
                                       Mathf.Clamp01(1f - Mathf.Abs(dy) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dx)));
                float nucleo = Mathf.Clamp01(1f - r * 3f);
                return Mathf.Clamp01(rayo * rayo + nucleo * nucleo);
            }, true);

        return materialEstrella;
    }

    private static Material CrearMaterial(string nombre, System.Func<float, float, float> alfa, bool aditivo)
    {
        const int lado = 64;
        Texture2D tex = new(lado, lado, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = nombre };
        Color[] px = new Color[lado * lado];

        for (int y = 0; y < lado; y++)
            for (int x = 0; x < lado; x++)
                px[y * lado + x] = new Color(1f, 1f, 1f, alfa((x + 0.5f) / lado * 2f - 1f, (y + 0.5f) / lado * 2f - 1f));

        tex.SetPixels(px);
        tex.Apply();

        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        Material m = new(s) { name = nombre, mainTexture = tex };

        if (s.name.StartsWith("Universal"))
        {
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", aditivo ? 2f : 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(aditivo ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        return m;
    }
}

// Destello de vez en cuando sobre una pieza (el aro del pendiente, el cristal de las gafas).
public class BrilloMus : MonoBehaviour
{
    private ParticleSystem destellos;
    private float proximo;
    private float cadaMin = 3f, cadaMax = 6f;

    public ParticleSystemRenderer Render { get; private set; }

    public void Preparar(Vector3 posicionLocal, float tamano, float minimo, float maximo)
    {
        cadaMin = minimo;
        cadaMax = maximo;
        destellos = EfectosMus.CrearDestellos(transform, posicionLocal, tamano);
        Render = destellos.GetComponent<ParticleSystemRenderer>();
        proximo = Time.time + Random.Range(0.5f, cadaMax);
    }

    private void Update()
    {
        if (destellos == null || Time.time < proximo)
            return;

        proximo = Time.time + Random.Range(cadaMin, cadaMax);
        destellos.Emit(1);
    }
}
