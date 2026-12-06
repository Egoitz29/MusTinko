using UnityEngine;

// Humo del puro: un hilo fino que sube ondulando desde la ceniza, una bocanada de vez en cuando
// y la brasa que respira (se aviva y se apaga un poco). Todo se mide con el tamano de la ceniza,
// asi que vale igual en la mesa que en el probador de la taquilla.
public class HumoPuroMus : MonoBehaviour
{
    private static Material materialHumo;

    private ParticleSystem humo;
    private Renderer brasa;
    private MaterialPropertyBlock bloque;
    private float proximaBocanada;
    private float fase;

    public ParticleSystemRenderer RenderHumo { get; private set; }

    private int bocanadaPendiente;
    private float soltarBocanada;

    // Una calada larga: la brasa se aviva un momento y luego sale una nube de 'cantidad' bolitas.
    public void Bocanada(int cantidad)
    {
        bocanadaPendiente = Mathf.Max(bocanadaPendiente, cantidad);
        soltarBocanada = Time.time + Random.Range(0.6f, 1.1f);
    }

    private static readonly Color BrasaApagada = new(0.85f, 0.25f, 0.05f);
    private static readonly Color BrasaViva = new(1f, 0.62f, 0.18f);

    public void Preparar(Renderer brasaDelPuro)
    {
        brasa = brasaDelPuro;
        bloque = new MaterialPropertyBlock();
        fase = Random.value * 10f;
        proximaBocanada = Time.time + Random.Range(2f, 5f);

        // Tamano de la ceniza en el mundo (con la malla: vale aunque el personaje este escondido).
        MeshFilter mf = GetComponent<MeshFilter>();
        float d = mf != null && mf.sharedMesh != null
            ? Mathf.Max(0.0005f, Vector3.Scale(mf.sharedMesh.bounds.size, transform.lossyScale).magnitude * 0.5f)
            : 0.01f;

        GameObject go = new("HumoPuro");
        go.transform.SetParent(transform, false);
        // Las particulas no deben heredar la escala de la pieza (el puro va muy escalado en el FBX).
        go.transform.localScale = new Vector3(1f / Mathf.Max(1e-6f, transform.lossyScale.x), 1f / Mathf.Max(1e-6f, transform.lossyScale.y),
            1f / Mathf.Max(1e-6f, transform.lossyScale.z));
        go.transform.rotation = Quaternion.LookRotation(Vector3.up);

        humo = go.AddComponent<ParticleSystem>();
        humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = humo.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(d * 1.2f, d * 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(d * 0.9f, d * 1.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.92f, 0.9f, 0.88f, 1f);
        main.gravityModifier = 0f;
        main.maxParticles = 60;

        ParticleSystem.EmissionModule emision = humo.emission;
        emision.rateOverTime = 4f;

        ParticleSystem.ShapeModule forma = humo.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 6f;
        forma.radius = d * 0.15f;

        // Sube y se va abriendo.
        ParticleSystem.SizeOverLifetimeModule tam = humo.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 4f)));

        ParticleSystem.ColorOverLifetimeModule color = humo.colorOverLifetime;
        color.enabled = true;
        Gradient g = new();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.95f, 0.93f, 0.9f), 0f), new GradientColorKey(new Color(0.75f, 0.74f, 0.74f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.12f), new GradientAlphaKey(0.2f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = g;

        // Ondula como el humo de verdad.
        ParticleSystem.NoiseModule ruido = humo.noise;
        ruido.enabled = true;
        ruido.strength = d * 1.2f;
        ruido.frequency = 0.6f;
        ruido.scrollSpeed = 0.4f;
        ruido.damping = true;

        ParticleSystem.RotationOverLifetimeModule giro = humo.rotationOverLifetime;
        giro.enabled = true;
        giro.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

        RenderHumo = go.GetComponent<ParticleSystemRenderer>();
        RenderHumo.sharedMaterial = MaterialHumo();
        RenderHumo.renderMode = ParticleSystemRenderMode.Billboard;
        RenderHumo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        RenderHumo.receiveShadows = false;
        RenderHumo.sortingFudge = 10f;

        humo.Play();
    }

    private void Update()
    {
        if (humo == null)
            return;

        float t = Time.time + fase;
        float viva = 0.5f + 0.5f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 0.63f);

        // De vez en cuando, una calada: la brasa se aviva y sale una bocanada.
        if (Time.time >= proximaBocanada)
        {
            proximaBocanada = Time.time + Random.Range(5f, 9f);
            humo.Emit(5);
        }

        // Justo antes de la bocanada la brasa se pone al rojo vivo.
        float calada = Mathf.Clamp01(1f - (proximaBocanada - Time.time) / 0.8f);
        viva = Mathf.Max(viva, calada);

        // Calada pedida desde fuera (un ordago): brasa al maximo y, al soltarla, una nube grande.
        if (bocanadaPendiente > 0)
        {
            viva = 1f;

            if (Time.time >= soltarBocanada)
            {
                humo.Emit(bocanadaPendiente);
                bocanadaPendiente = 0;
                proximaBocanada = Time.time + Random.Range(5f, 9f);
            }
        }

        if (brasa != null)
        {
            Color c = Color.Lerp(BrasaApagada, BrasaViva, viva);
            brasa.GetPropertyBlock(bloque, 0);   // por material, como al colorear (si no, aquel manda)
            bloque.SetColor("_BaseColor", c);
            bloque.SetColor("_Color", c);
            bloque.SetColor("_EmissionColor", c * 1.5f);
            brasa.SetPropertyBlock(bloque, 0);
        }
    }

    private static Material MaterialHumo()
    {
        if (materialHumo != null)
            return materialHumo;

        // Una bolita difuminada hecha aqui, sin depender de texturas del proyecto.
        const int lado = 64;
        Texture2D tex = new(lado, lado, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BolitaHumo" };
        Color[] px = new Color[lado * lado];

        for (int y = 0; y < lado; y++)
            for (int x = 0; x < lado; x++)
            {
                float dx = (x + 0.5f) / lado * 2f - 1f, dy = (y + 0.5f) / lado * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * lado + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
            }

        tex.SetPixels(px);
        tex.Apply();

        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        materialHumo = new Material(s) { name = "HumoPuro", mainTexture = tex };

        if (s.name.StartsWith("Universal"))
        {
            // Transparente con mezcla normal.
            materialHumo.SetFloat("_Surface", 1f);
            materialHumo.SetFloat("_Blend", 0f);
            materialHumo.SetFloat("_ZWrite", 0f);
            materialHumo.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            materialHumo.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            materialHumo.SetTexture("_BaseMap", tex);
            materialHumo.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            materialHumo.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        return materialHumo;
    }
}
