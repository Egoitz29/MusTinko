using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// TU MANO EN 3D (lo que ves al mirar abajo)
//  - Tus cartas de la escena (ManoJugador3D) se quedan desactivadas pero sin borrar: siguen sirviendo para
//    tocarlas y descartar (sus colisionadores y su movimiento al seleccionarlas), y encima va la carta nueva de Blender.
//  - Al mirar tus cartas, se esconde lo que se ponga en medio (sillas, mesa, etc.) para que se vean limpias.
public partial class VistaMesaOnlineMus
{
    [Header("Tus cartas 3D (al mirar abajo)")]
    [Tooltip("Usa las cartas nuevas de Blender en tu mano. Si lo desmarcas, vuelven las de tu escena.")]
    [SerializeField] private bool usarCartasNuevasEnMano = false;
    [Tooltip("Al mirar tus cartas, esconde lo que haya entre la camara y ellas.")]
    [SerializeField] private bool despejarVistaCartas = true;
    [Tooltip("Cuanto reflejan la luz las cartas 3D (1 = normal). Mas alto = se ven mas vivas.")]
    [UnityEngine.Range(0.8f, 2.2f)][SerializeField] private float brilloCartas = 0.8f;
    [Tooltip("Luz suave encima de tus cartas cuando las miras (0 = sin luz).")]
    [UnityEngine.Range(0f, 4f)][SerializeField] private float luzLectura = 0.4f;

    private Light luzCartas;

    private bool manoPropiaPreparada;
    private float inclinacionVerCartas = 52f;
    private Transform[] cartasDeTuEscena;
    private GameObject[] cartasNuevasMano;
    private readonly List<Renderer> rendersManoVieja = new();
    private string firmaManoMostrada;
    private MonoBehaviour visibilidadVieja;
    private float cartasAbiertas;   // 0 = bajadas y juntas, 1 = levantadas y abiertas en abanico (al mirarlas)
    private bool miraTusCartas;     // mirando abajo a tus cartas (o aun subiendo/bajando): se esconden los bocadillos

    // Con las cartas de tu escena: se mueve ManoJugador3D entera (sube y se endereza) y cada carta gira hacia el centro.
    private bool cartasEscenaPreparadas;
    private bool[] rendersEscenaOriginal;
    private bool? cartasEscenaVisibles;
    private Quaternion[] giroReposoCartas;
    private readonly float[] angulosCartasEscena = new float[4];
    private bool hayReposoMano;
    private Vector3 reposoManoPos;     // donde va ManoJugador3D con las cartas levantadas (lo pone Personajes.cs)
    private Quaternion reposoManoRot;

    private Renderer[] rendersEscena;
    private float proximoRepasoEscena;
    private readonly HashSet<Renderer> estorbosOcultos = new();
    private readonly HashSet<Renderer> estorbosAhora = new();

    // ---------- Preparar (una vez) ----------

    private void PrepararManoPropia()
    {
        if (manoPropiaPreparada || manoJugador == null || !usarCartasNuevasEnMano || !Cartas3DMus.Disponible)
            return;

        manoPropiaPreparada = true;

        if (!BuscarTusCartasEscena())
            return;

        ApagarVisibilidadVieja();
        rendersManoVieja.AddRange(manoJugador.GetComponentsInChildren<Renderer>(true));
        cartasNuevasMano = new GameObject[4];

        for (int i = 0; i < 4; i++)
        {
            Transform vieja = cartasDeTuEscena[i];
            GameObject nueva = Cartas3DMus.Crear("CartaNueva", vieja, 1f, null);

            if (nueva == null)
                continue;

            // Tu carta es un cubo escalado (ancho, alto, grosor); la nueva ocupa el mismo alto, sin deformarse.
            Vector3 e = vieja.localScale;
            float alto = Mathf.Max(0.0001f, e.y);
            nueva.transform.localPosition = Vector3.zero;
            nueva.transform.localRotation = Quaternion.identity;
            nueva.transform.localScale = new Vector3(alto / Mathf.Max(0.0001f, e.x), 1f, alto / Mathf.Max(0.0001f, e.z));
            cartasNuevasMano[i] = nueva;
        }
    }

    // Con las cartas de tu escena (sin las nuevas de Blender): son esas las que suben y se abren al mirarlas.
    private void PrepararCartasEscena()
    {
        if (cartasEscenaPreparadas || manoJugador == null || usarCartasNuevasEnMano)
            return;

        cartasEscenaPreparadas = true;

        if (!BuscarTusCartasEscena())
            return;

        // La visibilidad la llevamos aqui para que se vean mientras bajan. Al apagarse, tu script deja cada pieza
        // como estaba: eso es lo que se apunta como su estado normal.
        ApagarVisibilidadVieja();
        rendersManoVieja.AddRange(manoJugador.GetComponentsInChildren<Renderer>(true));
        rendersEscenaOriginal = new bool[rendersManoVieja.Count];

        for (int i = 0; i < rendersManoVieja.Count; i++)
            rendersEscenaOriginal[i] = rendersManoVieja[i] != null && rendersManoVieja[i].enabled;

        giroReposoCartas = new Quaternion[4];

        for (int i = 0; i < 4; i++)
            giroReposoCartas[i] = cartasDeTuEscena[i].localRotation;

        if (!hayReposoMano)
        {
            reposoManoPos = manoJugador.position;
            reposoManoRot = manoJugador.rotation;
            hayReposoMano = true;
        }
    }

    private bool BuscarTusCartasEscena()
    {
        // Las cuatro cartas de tu escena, en el orden de la mano (las de CartasMano3D).
        MonoBehaviour cartasMano = manoJugador.GetComponent("CartasMano3D") as MonoBehaviour;
        cartasDeTuEscena = cartasMano != null ? Leer<Transform[]>(cartasMano, "cartas3D") : null;

        if (cartasDeTuEscena == null || cartasDeTuEscena.Length != 4)
        {
            List<Transform> encontradas = new();

            foreach (Transform t in manoJugador)
                if (t.GetComponent<Collider>() != null)
                    encontradas.Add(t);

            cartasDeTuEscena = encontradas.Count == 4 ? encontradas.ToArray() : null;
        }

        if (cartasDeTuEscena == null)
            Debug.LogWarning("[MANO 3D] No se encontraron tus 4 cartas en ManoJugador3D: se quedan las de siempre.");

        return cartasDeTuEscena != null;
    }

    private void ApagarVisibilidadVieja()
    {
        // Tu script de visibilidad se apaga (al apagarse deja todo como estaba) y la visibilidad la llevamos aqui.
        visibilidadVieja = manoJugador.GetComponent("VisibilidadMano3DMus") as MonoBehaviour;

        if (visibilidadVieja != null)
        {
            FieldInfo campo = visibilidadVieja.GetType().GetField("inclinacionMinima", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            if (campo != null && campo.GetValue(visibilidadVieja) is float valor)
                inclinacionVerCartas = valor;

            visibilidadVieja.enabled = false;
        }
    }

    // ---------- Cada frame ----------

    private void ActualizarManoPropia()
    {
        PrepararManoPropia();
        PrepararCartasEscena();

        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;
        float inclinacion = cam != null ? Mathf.Asin(Mathf.Clamp(-cam.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg : 0f;
        bool mirandoCartas = cam != null && PrimeraPersona && inclinacion >= inclinacionVerCartas;
        miraTusCartas = mirandoCartas || cartasAbiertas > 0.05f;

        if (manoPropiaPreparada && cartasDeTuEscena != null)
        {
            // Las de tu escena, siempre escondidas (siguen ahi para tocarlas).
            foreach (Renderer r in rendersManoVieja)
                if (r != null && r.enabled)
                    r.enabled = false;

            bool hayMano = cartasLocalesMostradas[0] >= 0;
            string firma = string.Join(",", cartasLocalesMostradas);

            if (firma != firmaManoMostrada)
            {
                firmaManoMostrada = firma;

                for (int i = 0; i < 4; i++)
                    if (cartasNuevasMano[i] != null)
                        Cartas3DMus.PonerCara(cartasNuevasMano[i], hayMano ? CartasMus.Texto(cartasLocalesMostradas[i]) : null);
            }

            for (int i = 0; i < 4; i++)
                if (cartasNuevasMano[i] != null)
                {
                    MeshRenderer r = cartasNuevasMano[i].GetComponent<MeshRenderer>();
                    bool ver = (mirandoCartas || cartasAbiertas > 0.01f) && hayMano && CartaPropiaLlegada(i);

                    if (r.enabled != ver)
                        r.enabled = ver;
                }

            AvanzarCartasAbiertas(mirandoCartas);
            AbrirCartasAlMirar();
        }
        else if (cartasEscenaPreparadas && cartasDeTuEscena != null)
        {
            // Se ven mientras las miras y mientras bajan al levantar la vista.
            bool ver = mirandoCartas || cartasAbiertas > 0.01f;

            if (cartasEscenaVisibles != ver)
            {
                cartasEscenaVisibles = ver;

                for (int i = 0; i < rendersManoVieja.Count; i++)
                    if (rendersManoVieja[i] != null)
                        rendersManoVieja[i].enabled = ver && rendersEscenaOriginal[i];
            }

            AvanzarCartasAbiertas(mirandoCartas);
            AbrirCartasEscena();
        }

        DespejarVistaCartas(cam, mirandoCartas && despejarVistaCartas);

        if (!Mathf.Approximately(Cartas3DMus.Brillo, brilloCartas))
            Cartas3DMus.PonerBrillo(brilloCartas);

        ActualizarLuzLectura(cam, mirandoCartas);
        AtenuarLuzMesa(mirandoCartas);
    }

    // AL MIRAR TUS CARTAS: suben desde abajo (de tu regazo) con las cartas juntas y, ya arriba, se abren en abanico
    // una detras de otra, como cuando miras tu mano de verdad. Al levantar la vista se cierran y bajan.
    // Solo se mueven las cartas que se ven (las nuevas); tus cartas de la escena se quedan quietas para tocarlas.
    // Tus manos siguen a las que se ven, asi que suben y bajan con ellas.
    private const float TiempoAbrirCartas = 0.9f, TiempoCerrarCartas = 0.5f;

    private void AvanzarCartasAbiertas(bool mirandoCartas)
    {
        if (VibracionMus.ReducirMovimiento)
            cartasAbiertas = mirandoCartas ? 1f : 0f;
        else
            cartasAbiertas = Mathf.MoveTowards(cartasAbiertas, mirandoCartas ? 1f : 0f,
                Time.deltaTime / (mirandoCartas ? TiempoAbrirCartas : TiempoCerrarCartas));
    }

    private void AbrirCartasAlMirar()
    {
        // Como es el abanico abierto: el punto de abajo del que salen, hacia donde suben y hacia donde miran.
        Vector3 pivote = Vector3.zero, arriba = Vector3.zero, normal = Vector3.zero;
        float alto = 0f;
        int n = 0;

        for (int i = 0; i < 4; i++)
        {
            Transform t = cartasDeTuEscena[i];

            if (t == null || cartasNuevasMano[i] == null)
                continue;

            float altoCarta = TamanoCarta(t).y;
            pivote += t.position - t.up * (altoCarta * 0.5f);
            arriba += t.up;
            normal += t.forward;
            alto += altoCarta;
            n++;
        }

        if (n == 0)
            return;

        pivote /= n;
        alto /= n;
        arriba = arriba.normalized;
        normal = Vector3.ProjectOnPlane(normal, arriba).normalized;
        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;
        Vector3 haciaTi = cam != null ? Vector3.ProjectOnPlane(cam.transform.position - pivote, arriba).normalized : -normal;
        Vector3 lado = Vector3.Cross(arriba, -haciaTi).normalized;   // girando sobre este eje, la punta se aleja de ti

        // Subir: los primeros dos tercios del tiempo. Abrir: desde la mitad, carta a carta.
        float subir = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cartasAbiertas * 1.5f));
        Quaternion inclinar = Quaternion.AngleAxis((1f - subir) * 35f, lado);   // abajo van algo tumbadas, con la punta lejos de ti
        Vector3 bajar = -arriba * (alto * 0.9f * (1f - subir));

        int k = 0;

        for (int i = 0; i < 4; i++)
        {
            Transform t = cartasDeTuEscena[i];
            GameObject nueva = cartasNuevasMano[i];

            if (t == null || nueva == null)
                continue;

            float abrir = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cartasAbiertas - 0.45f - k * 0.08f) / 0.35f));
            k++;

            // Cerrada, cada carta gira sobre el punto de abajo hasta quedar casi encima de la del medio.
            float angulo = Vector3.SignedAngle(arriba, Vector3.ProjectOnPlane(t.up, normal), normal);
            Quaternion juntar = Quaternion.AngleAxis(-angulo * 0.85f * (1f - abrir), normal);
            Quaternion giro = inclinar * juntar;

            nueva.transform.SetPositionAndRotation(pivote + bajar + giro * (t.position - pivote), giro * t.rotation);
        }
    }

    // Lo mismo con las cartas de tu escena. Sus posiciones son de CartasMano3D (las mueve al seleccionarlas), asi que
    // no se tocan: se mueve ManoJugador3D entera (baja y se tumba) y cada carta solo gira hacia la del medio.
    private void AbrirCartasEscena()
    {
        if (!hayReposoMano)
            return;

        for (int i = 0; i < 4; i++)
            if (cartasDeTuEscena[i] != null)
                cartasDeTuEscena[i].localRotation = giroReposoCartas[i];

        // El abanico tal y como queda con las cartas levantadas (ManoJugador3D en su sitio de reposo).
        Quaternion aReposo = reposoManoRot * Quaternion.Inverse(manoJugador.rotation);
        Vector3 posAhora = manoJugador.position;
        Vector3 Reposo(Vector3 mundo) => reposoManoPos + aReposo * (mundo - posAhora);

        Vector3 pivote = Vector3.zero, arriba = Vector3.zero, normal = Vector3.zero;
        float alto = 0f;
        int n = 0;
        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;

        // Como en tus manos: "arriba" es la parte de arriba de las cartas en tu pantalla (el eje Y puede ir al reves).
        Vector3 ejeCartas = Vector3.zero;

        foreach (Transform t in cartasDeTuEscena)
            if (t != null)
                ejeCartas += aReposo * t.up;

        float signo = cam == null || Vector3.Dot(ejeCartas, cam.transform.up) >= 0f ? 1f : -1f;

        foreach (Transform t in cartasDeTuEscena)
        {
            if (t == null)
                continue;

            float altoCarta = TamanoCarta(t).y;
            pivote += Reposo(t.position - t.up * (signo * altoCarta * 0.5f));
            arriba += aReposo * t.up * signo;
            normal += aReposo * t.forward;
            alto += altoCarta;
            n++;
        }

        if (n == 0)
            return;

        pivote /= n;
        alto /= n;
        arriba = arriba.normalized;
        normal = Vector3.ProjectOnPlane(normal, arriba).normalized;
        Vector3 haciaTi = cam != null ? Vector3.ProjectOnPlane(cam.transform.position - pivote, arriba).normalized : -normal;
        Vector3 lado = Vector3.Cross(arriba, -haciaTi).normalized;   // girando sobre este eje, la punta se aleja de ti

        float subir = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cartasAbiertas * 1.5f));
        Quaternion inclinar = Quaternion.AngleAxis((1f - subir) * 35f, lado);
        Vector3 bajar = -arriba * (alto * 0.9f * (1f - subir));

        // El angulo de cada carta en el abanico abierto, medido antes de mover nada.
        for (int i = 0; i < 4; i++)
        {
            Transform t = cartasDeTuEscena[i];
            angulosCartasEscena[i] = t != null ? Vector3.SignedAngle(arriba, Vector3.ProjectOnPlane(aReposo * t.up * signo, normal), normal) : 0f;
        }

        manoJugador.SetPositionAndRotation(pivote + bajar + inclinar * (reposoManoPos - pivote), inclinar * reposoManoRot);

        Vector3 normalAhora = inclinar * normal;
        int k = 0;

        for (int i = 0; i < 4; i++)
        {
            Transform t = cartasDeTuEscena[i];

            if (t == null)
                continue;

            float abrir = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cartasAbiertas - 0.45f - k * 0.08f) / 0.35f));
            k++;
            t.rotation = Quaternion.AngleAxis(-angulosCartasEscena[i] * 0.85f * (1f - abrir), normalAhora) * t.rotation;
        }
    }

    // La lampara de encima de la mesa (LuzSobreLaMesa) hacia una mancha amarilla justo detras de tus cartas:
    // mientras las miras se apaga poco a poco, y al levantar la vista vuelve.
    private Light luzMesa;
    private float intensidadLuzMesa = -1f;
    private bool luzMesaBuscada;

    private void AtenuarLuzMesa(bool mirandoCartas)
    {
        if (!luzMesaBuscada)
        {
            luzMesaBuscada = true;
            GameObject go = GameObject.Find("LuzSobreLaMesa");
            luzMesa = go != null ? go.GetComponent<Light>() : null;

            if (luzMesa != null)
                intensidadLuzMesa = luzMesa.intensity;
        }

        if (luzMesa == null)
            return;

        float objetivo = mirandoCartas ? 0f : intensidadLuzMesa;
        luzMesa.intensity = Mathf.MoveTowards(luzMesa.intensity, objetivo, Time.deltaTime * intensidadLuzMesa * 3f);
    }

    // Luz de lectura: como acercar las cartas a la lampara. Se enciende poco a poco al mirarlas.
    private void ActualizarLuzLectura(Camera cam, bool mirandoCartas)
    {
        if (luzCartas == null)
        {
            if (!mirandoCartas || luzLectura <= 0f || manoJugador == null)
                return;

            GameObject go = new("LuzDeLectura");
            luzCartas = go.AddComponent<Light>();
            luzCartas.type = LightType.Point;
            luzCartas.color = new Color(1f, 0.96f, 0.88f);
            luzCartas.shadows = LightShadows.None;
            luzCartas.intensity = 0f;
        }

        float objetivo = mirandoCartas && manoJugador != null ? luzLectura : 0f;
        luzCartas.intensity = Mathf.MoveTowards(luzCartas.intensity, objetivo, Time.deltaTime * luzLectura * 4f);
        luzCartas.enabled = luzCartas.intensity > 0.01f;

        if (!luzCartas.enabled || cam == null || manoJugador == null)
            return;

        // Entre tus ojos y las cartas, un poco por encima: alumbra las cartas y poco mas.
        Vector3 ojos = cam.transform.position;
        Vector3 cartas = hayReposoMano ? reposoManoPos : manoJugador.position;
        float distancia = Vector3.Distance(ojos, cartas);
        luzCartas.transform.position = Vector3.Lerp(ojos, cartas, 0.45f) + Vector3.up * (distancia * 0.25f);
        luzCartas.range = distancia * 1.3f;
    }

    // Esconde lo que se ponga entre la camara y tus cartas mientras las miras.
    private void DespejarVistaCartas(Camera cam, bool activo)
    {
        estorbosAhora.Clear();

        // La lista de lo que podria estorbar se hace MIENTRAS NO miras las cartas (buscar todos los objetos de la
        // escena es caro: si se hiciera al bajar la vista, daria un tiron justo al mover la camara).
        if (manoJugador != null && (rendersEscena == null || (!activo && Time.time > proximoRepasoEscena)))
        {
            rendersEscena = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            proximoRepasoEscena = Time.time + 15f;
            estorbosPosibles.Clear();

            foreach (Renderer r in rendersEscena)
                if (r != null && !(r is ParticleSystemRenderer) && !r.transform.IsChildOf(manoJugador) && !EsDeTusManos(r))
                    estorbosPosibles.Add(r);
        }

        if (activo && manoJugador != null)
        {
            Vector3 origen = cam.transform.position;
            puntosVista.Clear();

            foreach (Transform carta in PuntosDeLaMano())
                for (int esq = 0; esq < 5; esq++)
                {
                    Vector2 p = esq == 4 ? Vector2.zero : new Vector2(esq % 2 == 0 ? -0.6f : 0.6f, esq < 2 ? -0.6f : 0.6f);
                    puntosVista.Add(carta.TransformPoint(p.x, p.y, 0f));
                }

            // La caja que va de tu camara a tus cartas: solo lo que la toca puede taparlas (se descarta casi todo
            // sin lanzar ningun rayo).
            Bounds pasillo = new(origen, Vector3.zero);

            foreach (Vector3 punto in puntosVista)
                pasillo.Encapsulate(punto);

            foreach (Renderer r in estorbosPosibles)
            {
                if (r == null || (!r.enabled && !estorbosOcultos.Contains(r)))
                    continue;

                Bounds b = r.bounds;

                if (!b.Intersects(pasillo))
                    continue;

                foreach (Vector3 punto in puntosVista)
                {
                    Vector3 hacia = punto - origen;
                    float distancia = hacia.magnitude;

                    if (b.IntersectRay(new Ray(origen, hacia / distancia), out float d) && d < distancia - 0.03f)
                    {
                        estorbosAhora.Add(r);
                        break;
                    }
                }
            }
        }

        // Se vuelve a ensenar lo que ya no estorba, y se esconde lo nuevo.
        List<Renderer> volver = estorbosQueVuelven;
        volver.Clear();

        foreach (Renderer r in estorbosOcultos)
            if (!estorbosAhora.Contains(r))
                volver.Add(r);

        foreach (Renderer r in volver)
        {
            estorbosOcultos.Remove(r);

            if (r != null)
                r.enabled = true;
        }

        foreach (Renderer r in estorbosAhora)
            if (r.enabled)
            {
                r.enabled = false;
                estorbosOcultos.Add(r);
            }
    }

    private readonly List<Renderer> estorbosPosibles = new();
    private readonly List<Renderer> estorbosQueVuelven = new();
    private readonly List<Vector3> puntosVista = new();

    // Tus manos (las de Blender y las de antes) estan delante o detras de las cartas: nunca son un estorbo.
    private bool EsDeTusManos(Renderer r)
    {
        Transform t = r.transform;
        return (poseManos != null && t.IsChildOf(poseManos.transform)) || t.name.StartsWith("TusManos") ||
               (t.root != null && (t.root.name.StartsWith("TusManos") || t.root.name.StartsWith("ManoHumana"))) || r.GetComponentInParent<ManoHumanaMus>() != null;
    }

    private IEnumerable<Transform> PuntosDeLaMano()
    {
        if (cartasDeTuEscena != null)
        {
            foreach (Transform t in cartasDeTuEscena)
                if (t != null)
                    yield return t;
        }
        else
        {
            foreach (Transform t in manoJugador)
                yield return t;
        }
    }
}
