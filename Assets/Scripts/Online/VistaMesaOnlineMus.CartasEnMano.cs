using UnityEngine;

// Cartas 3D en las manos de los personajes: un abanico de 4 cartas que ensena
// el reverso a los demas. Cuando el personaje mira sus cartas, las sube y las pone
// mas rectas; cuando no, las baja hacia la mesa.
public partial class VistaMesaOnlineMus
{
    [Header("Cartas en la mano (reverso)")]
    [SerializeField] private bool mostrarCartasEnMano = true;
    [SerializeField] private string rutaReverso = "Baraja/Reverso_Clasico";
    [Tooltip("Usa el reverso que el jugador lleva puesto en la taquilla (si no, siempre rutaReverso).")]
    [SerializeField] private bool usarReversoDeLaTaquilla = true;
    private string reversoCargado;
    [SerializeField] private Vector2 tamanoCartaEnMano = new(0.11f, 0.17f);
    [Tooltip("Grados de apertura entre carta y carta del abanico.")]
    [SerializeField] private float aperturaAbanico = 11f;
    [Tooltip("Altura sobre la silla si no se encuentran las manos del modelo.")]
    [SerializeField] private float alturaCartasEnMano = 0.22f;
    [Tooltip("Cuanto se adelantan las cartas hacia la mesa desde el personaje.")]
    [SerializeField] private float adelanteCartasEnMano = 0.28f;
    [SerializeField] private float inclinacionCartasBajadas = 58f;
    [SerializeField] private float inclinacionCartasMirando = 18f;
    [Tooltip("Cuanto suben las cartas al mirarlas (en altos de carta: 0.2 = una quinta parte de la carta).")]
    [SerializeField] private float subidaCartasAlMirar = 0.2f;
    [Tooltip("Cuanto se acercan a la cara al mirarlas (en altos de carta).")]
    [SerializeField] private float acercarCartasAlMirar = 0.35f;
    [Tooltip("A que distancia del cuerpo sujetan los Tinkos las cartas (comparado con su altura). Menos = brazos mas cortos.")]
    [UnityEngine.Range(0.2f, 0.5f)][SerializeField] private float distanciaCartasPecho = 0.33f;
    [Tooltip("Cuanto mas bajas que la barbilla van las cartas (en altos de carta).")]
    [UnityEngine.Range(0f, 0.5f)][SerializeField] private float bajadaCartasPecho = 0.2f;

    [Header("Tamano segun el personaje")]
    [Tooltip("Alto de la carta comparado con la distancia entre las dos manos del personaje.")]
    [SerializeField] private float altoCartaManos = 0.2f;
    [Tooltip("Cuanto se adelantan las cartas por delante de las manos (respecto a la distancia entre manos).")]
    [SerializeField] private float adelanteRespectoManos = 0.2f;
    [Tooltip("Si el modelo no tiene manos, se multiplica el tamano por esto.")]
    [SerializeField] private float escalaSinManos = 2.5f;

    // Multiplica el tamano de las cartas que sujetan los personajes (1 = como antes).
    private const float AumentoCartasEnMano = 1.5f;

    private sealed class AbanicoMano
    {
        public GameObject Raiz;
        public Transform ManoD, ManoI;
        public GameObject Modelo;
        public float Peso;

        // Manos y gestos (VistaMesaOnlineMus.ManosCartas)
        public readonly Transform[] Pivotes = new Transform[4];
        public readonly bool[] TiradaHecha = new bool[4];
        public GestoCartas Gesto;
        public float InicioGesto, InicioRecolocar, ProximoRecolocar;
        public bool GolpeDado;
        public int Descartadas, CartaRecolocar = -1;
        public Vector3 LibreD, LibreI;
        public Vector3 Frente;          // hacia donde mira su cuerpo (suavizado); cero = aun sin medir
        public Transform PulgarD, PulgarI, MangaD, MangaI;
        public ManoHumanaMus HumanaD, HumanaI;
    }

    private readonly AbanicoMano[] abanicos = new AbanicoMano[4];
    private Material materialReverso, materialAnverso;
    private bool cartasEnManoPreparadas;

    private void PrepararCartasEnMano()
    {
        cartasEnManoPreparadas = true;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            Debug.LogWarning("Cartas en la mano: no se encontro el shader URP/Lit.");
            mostrarCartasEnMano = false;
            return;
        }

        if (usarReversoDeLaTaquilla)
            rutaReverso = TaquillaMus.RutaReverso;

        reversoCargado = rutaReverso;
        Texture2D reverso = Resources.Load<Texture2D>(rutaReverso);
        materialReverso = new Material(shader);
        materialReverso.color = Color.white;

        if (reverso != null)
        {
            materialReverso.mainTexture = reverso;

            if (materialReverso.HasProperty("_BaseMap"))
                materialReverso.SetTexture("_BaseMap", reverso);
        }
        else
        {
            Debug.LogWarning("Cartas en la mano: no se encontro la textura " + rutaReverso);
            materialReverso.color = new Color(0.55f, 0.12f, 0.12f);
        }

        // Recorte por transparencia para las esquinas redondeadas del reverso.
        if (materialReverso.HasProperty("_AlphaClip"))
        {
            materialReverso.SetFloat("_AlphaClip", 1f);
            materialReverso.SetFloat("_Cutoff", 0.5f);
            materialReverso.EnableKeyword("_ALPHATEST_ON");
        }

        if (materialReverso.HasProperty("_Smoothness"))
            materialReverso.SetFloat("_Smoothness", 0.35f);

        materialAnverso = new Material(shader);
        materialAnverso.color = new Color(0.96f, 0.92f, 0.84f);

        if (materialAnverso.HasProperty("_Smoothness"))
            materialAnverso.SetFloat("_Smoothness", 0.2f);
    }

    private AbanicoMano CrearAbanico(int sitio)
    {
        GameObject modelo = ModeloEnSitio(sitio);

        if (modelo == null)
            return null;

        AbanicoMano a = new() { Modelo = modelo, Raiz = new GameObject("CartasEnMano_" + modelo.name) };

        foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.EndsWith("_Manopla_D")) a.ManoD = t;
            else if (t.name.EndsWith("_Manopla_I")) a.ManoI = t;
            else if (t.name.EndsWith("_Pulgar_D")) a.PulgarD = t;
            else if (t.name.EndsWith("_Pulgar_I")) a.PulgarI = t;
            else if (t.name.EndsWith("_Manga_D")) a.MangaD = t;
            else if (t.name.EndsWith("_Manga_I")) a.MangaI = t;
        }

        for (int c = 0; c < 4; c++)
        {
            // Cada carta gira desde abajo (como cuando se abren en abanico).
            GameObject pivote = new("Carta_" + c);
            pivote.transform.SetParent(a.Raiz.transform, false);
            pivote.transform.localRotation = Quaternion.Euler(0f, 0f, (1.5f - c) * aperturaAbanico);
            pivote.transform.localPosition = new Vector3(0f, 0f, -0.002f * c);
            a.Pivotes[c] = pivote.transform;

            // Carta 3D hecha en Blender (si esta): el reverso mira a la mesa para que lo vean los demas.
            GameObject carta3D = Cartas3DMus.Crear("Carta3D", pivote.transform, tamanoCartaEnMano.y, null);

            if (carta3D != null)
            {
                carta3D.transform.localPosition = new Vector3(0f, tamanoCartaEnMano.y * 0.42f, 0f);
                carta3D.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                continue;
            }

            GameObject atras = CrearCara(pivote.transform, materialReverso, "Reverso");
            atras.transform.localPosition = new Vector3(0f, tamanoCartaEnMano.y * 0.42f, -0.0006f);
            atras.transform.localRotation = Quaternion.identity;

            GameObject delante = CrearCara(pivote.transform, materialAnverso, "Anverso");
            delante.transform.localPosition = new Vector3(0f, tamanoCartaEnMano.y * 0.42f, 0.0006f);
            delante.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        a.Raiz.SetActive(false);
        return a;
    }

    private GameObject CrearCara(Transform padre, Material material, string nombre)
    {
        GameObject cara = GameObject.CreatePrimitive(PrimitiveType.Quad);
        cara.name = nombre;
        Collider col = cara.GetComponent<Collider>();

        if (col != null)
            Destroy(col);

        cara.transform.SetParent(padre, false);
        cara.transform.localScale = new Vector3(tamanoCartaEnMano.x, tamanoCartaEnMano.y, 1f);
        MeshRenderer r = cara.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return cara;
    }

    private void ActualizarCartasEnMano()
    {
        if (!mostrarCartasEnMano)
            return;

        if (!cartasEnManoPreparadas)
            PrepararCartasEnMano();

        if (!mostrarCartasEnMano)
            return;

        // Si ha cambiado el reverso en la taquilla, se cambia la textura.
        Cartas3DMus.RefrescarReverso();
        if (usarReversoDeLaTaquilla && TaquillaMus.RutaReverso != reversoCargado && materialReverso != null)
        {
            Texture2D nuevo = Resources.Load<Texture2D>(TaquillaMus.RutaReverso);
            reversoCargado = TaquillaMus.RutaReverso;

            if (nuevo != null)
            {
                materialReverso.mainTexture = nuevo;

                if (materialReverso.HasProperty("_BaseMap"))
                    materialReverso.SetTexture("_BaseMap", nuevo);
            }
        }

        bool hayMano = partida.IsSpawned && partida.Estado.EnCurso && !manosEnMesa && !enRevision;
        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;
        Vector3 centro = CentroMesa();

        for (int sitio = 0; sitio < 4; sitio++)
        {
            if (abanicos[sitio] == null && (hayMano || taquillaAbierta))
                abanicos[sitio] = CrearAbanico(sitio);

            AbanicoMano a = abanicos[sitio];

            if (a == null)
                continue;

            // La silla desde la que miras no necesita cartas 3D (ya las ves abajo),
            // salvo si la camara se ha ido lejos (camara de cine de la demo).
            Vector3 cabeza = CabezaDe(a.Modelo);
            bool camaraCerca = cam != null && (cam.transform.position - cabeza).sqrMagnitude < 0.7f * 0.7f;
            // En el probador ves tus cartas en la mano de tu personaje (con el reverso que lleves).
            bool probador = taquillaAbierta && a.Modelo == MiModelo();
            // Tu silla no se ve en primera persona (las tuyas ya las ves abajo).
            bool visible = probador || (hayMano && !(sitio == SillaCamara && PrimeraPersona) && !camaraCerca && cartasLlegadas[sitio] > 0);

            if (a.Raiz.activeSelf != visible)
                a.Raiz.SetActive(visible);

            if (!(sitio == SillaCamara && PrimeraPersona))
                ApoyarCodosEnLaMesa(a);

            if (!visible)
            {
                ManosLibres(a);
                continue;
            }

            int puesto = PuestoDeSitio(sitio);
            GestosMus g = puesto >= 0 ? GestosDePuesto(puesto) : null;
            bool mirando = g != null && g.MirandoCartas;
            a.Peso = Mathf.MoveTowards(a.Peso, mirando ? 1f : 0f, Time.deltaTime * 4f);
            float w = Mathf.SmoothStep(0f, 1f, a.Peso);

            Vector3 haciaCentro = centro - CuerpoDe(a.Modelo);
            haciaCentro.y = 0f;

            if (haciaCentro.sqrMagnitude < 0.0001f)
                haciaCentro = Vector3.forward;

            haciaCentro.Normalize();

            Vector3 ancla;
            float escala;

            if (a.ManoD != null && a.ManoI != null)
            {
                // Las cartas se miden con las manos: asi encajan con el tamano de cada modelo.
                // Con las manos "libres" (sin agarrar nada): si no, manos y cartas se perseguirian.
                a.LibreD = a.ManoD.position;
                a.LibreI = a.ManoI.position;

                if (g != null && g.ManoLibre(true, out Vector3 libreD) && g.ManoLibre(false, out Vector3 libreI))
                {
                    a.LibreD = libreD;
                    a.LibreI = libreI;
                }

                // Las cartas van delante de SU cuerpo, no hacia el centro de la mesa: si el Tinko se gira (a mirar
                // a alguien), las cartas y las manos se giran con el. Si no, se quedaban a un lado de la cara y con
                // un brazo estiradisimo. El frente sale de sus manos libres (de la izquierda a la derecha).
                Vector3 derechaCuerpo = a.LibreD - a.LibreI;
                derechaCuerpo.y = 0f;

                if (derechaCuerpo.sqrMagnitude > 1e-6f)
                {
                    Vector3 frente = Vector3.Cross(derechaCuerpo.normalized, Vector3.up);

                    if (Vector3.Dot(frente, haciaCentro) < 0f)   // por si las manos vinieran cambiadas
                        frente = -frente;

                    // Nunca mas de 60 grados lejos de la mesa (las cartas siguen siendo para jugar).
                    float angulo = Vector3.SignedAngle(haciaCentro, frente, Vector3.up);
                    frente = Quaternion.AngleAxis(Mathf.Clamp(angulo, -60f, 60f), Vector3.up) * haciaCentro;

                    a.Frente = a.Frente.sqrMagnitude < 0.5f ? frente
                        : Vector3.Slerp(a.Frente, frente, 1f - Mathf.Exp(-Time.deltaTime * 6f)).normalized;
                    haciaCentro = a.Frente;
                }

                float entreManos = Mathf.Max(0.05f, Vector3.Distance(a.LibreD, a.LibreI));
                escala = entreManos * altoCartaManos / tamanoCartaEnMano.y;
                ancla = (a.LibreD + a.LibreI) * 0.5f + haciaCentro * (entreManos * adelanteRespectoManos);
            }
            else
            {
                escala = escalaSinManos;
                ancla = CuerpoDe(a.Modelo) + Vector3.up * alturaCartasEnMano + haciaCentro * adelanteCartasEnMano;
            }

            // En el movil se veian pequenas: todas un poco mas grandes.
            escala *= AumentoCartasEnMano;

            // Al mirarlas suben un poco y se acercan a la cara, sin irse por encima de la cabeza.
            float altoCarta = tamanoCartaEnMano.y * escala;
            ancla += Vector3.up * (subidaCartasAlMirar * 0.5f * altoCarta * w) - haciaCentro * (acercarCartasAlMirar * 0.3f * altoCarta * w);

            // Nunca dentro de la cabeza: el abanico se queda siempre por delante de la cara
            // (con las cartas mas grandes, antes se las metian en la cabeza al mirarlas).
            float altoPersonaje = Mathf.Max(0.2f, cabeza.y - CuerpoDe(a.Modelo).y);
            float delante = Vector3.Dot(ancla - cabeza, haciaCentro);
            float minimo = altoPersonaje * 0.42f + altoCarta * 0.15f;

            if (delante < minimo)
                ancla += haciaCentro * (minimo - delante);

            // Y por debajo de la barbilla: se las ve mirar sin taparse la cara.
            float techo = cabeza.y - altoPersonaje * 0.18f - altoCarta * 0.5f;

            // Probándote extras, el abanico baja a la tripa: a la altura del pecho tapaba la pajarita y la bufanda.
            if (probador && (creadorAbierto || categoriaTaquilla == CategoriaTaquilla.Complemento))
                techo = cabeza.y - altoPersonaje * 0.52f - altoCarta * 0.5f;

            if (ancla.y > techo)
                ancla.y = techo;

            // Con manos: las cartas se sujetan contra el pecho, como se juega de verdad (no estiradas
            // hacia la mesa ni a la altura de la tripa), asi los brazos quedan cortos y doblados.
            if (manosConCartas && a.ManoD != null && a.ManoI != null && !probador)
            {
                // Mas cerca del cuerpo y algo mas bajas que la barbilla: con los brazos de goma, cuanto mas lejos, mas
                // largos se ven. Por debajo de la cabeza ya no hace falta separarlas tanto (la cabeza queda encima).
                Vector3 pecho = cabeza + haciaCentro * (altoPersonaje * distanciaCartasPecho + altoCarta * 0.1f);
                ancla.x = pecho.x;
                ancla.z = pecho.z;
                ancla.y = techo - altoCarta * bajadaCartasPecho;
            }

            a.Raiz.transform.localScale = Vector3.one * escala;

            // El reverso mira hacia la mesa; inclinado hacia atras para que se vea desde las otras sillas.
            // Contra el pecho van casi de pie (tumbadas parecia que las dejaban sobre la mesa).
            bool dePie = manosConCartas && a.ManoD != null && !probador;
            float inclinacion = Mathf.Lerp(dePie ? Mathf.Min(inclinacionCartasBajadas, 26f) : inclinacionCartasBajadas,
                                           dePie ? Mathf.Min(inclinacionCartasMirando, 12f) : inclinacionCartasMirando, w);
            Quaternion mirarMesa = Quaternion.LookRotation(-haciaCentro, Vector3.up);
            Quaternion rot = mirarMesa * Quaternion.Euler(inclinacion, 0f, 0f);

            PosarManosYCartas(a, sitio, g, ref ancla, ref rot, altoCarta, haciaCentro, w);
        }
    }

    private void ReiniciarAbanicos()
    {
        for (int i = 0; i < abanicos.Length; i++)
        {
            if (abanicos[i] != null && abanicos[i].Raiz != null)
                Destroy(abanicos[i].Raiz);

            abanicos[i] = null;
        }
    }

    private int PuestoDeSitio(int sitio)
    {
        int local = partida.PuestoLocal;
        return sitio;
    }
}
