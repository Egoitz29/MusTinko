using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Cada jugador se viste a su gusto (colores, traje y complementos): el modelo 3D de cada silla se colorea
// con lo que lleva quien se sienta ahi, y se le ponen sus complementos (bigote, gafas, sombrero...).
// Ademas, con la taquilla abierta la camara se pone delante de tu personaje (probador).
public partial class VistaMesaOnlineMus
{
    [Header("Personajes y complementos")]
    [SerializeField] private string rutaComplementos = "Modelos/Complementos_Tinko";
    [Tooltip("Si esta marcado, cada jugador lleva su personaje a su silla (los modelos se cambian de sitio).")]
    [SerializeField] private bool cambiarPersonajesDeSilla = true;
    [Header("Tamano de los personajes y sitio de la camara")]
    [Tooltip("Tamano de los personajes (1 = el de los de los lados en tu escena). Mas pequeno = la mesa se ve mas.")]
    [UnityEngine.Range(0.6f, 1.2f)][SerializeField] private float escalaPersonajes = 0.88f;
    [Tooltip("Cuanto se echa hacia atras la camara de tu silla (metros). 0 = donde la pusiste en la escena.")]
    [SerializeField] private float alejarCamara = 0.35f;
    [Tooltip("Cuanto sube la camara de tu silla (metros).")]
    [SerializeField] private float subirCamara = 0.1f;
    [Tooltip("Distancia de la camara del probador (en alturas de cabeza).")]
    [SerializeField] private float distanciaProbador = 1.25f;
    [Tooltip("Cuanto se ensancha la mesa redonda (solo a lo ancho: la altura no cambia). 1 = la del pack de la taberna, "
             + "que para unos personajes cabezones se quedaba pequena (unos 0,66 m de radio con los jugadores a 1,3 m).")]
    [UnityEngine.Range(1f, 1.6f)][SerializeField] private float anchoMesa = 1.35f;

    private GameObject[] modeloDePersonaje;
    private Vector3[] anclaPosicion;      // cadera del que estaba sentado en cada silla al empezar
    private Vector3[] anclaMirada;        // desde esa cadera, hacia donde esta la mesa (en horizontal)
    private Quaternion[] giroOriginal;    // giro de la raiz de cada modelo al empezar
    private Vector3[] miradaLocal;        // hacia donde mira cada modelo (hacia la mesa), respecto a su raiz
    private Vector3[] caderaLocal;        // cadera respecto a la raiz de cada modelo
    private float alturaObjetivo;         // todos del mismo tamano (ahora se ven desde todos los lados)
    private float[] alturaOriginal;       // tamano de cada modelo al empezar
    private Vector3[] escalaOriginal;     // escala de la raiz de cada modelo al empezar
    private readonly Dictionary<GameObject, Transform> cuerpos = new();
    private readonly Dictionary<GameObject, Transform> cabezas = new();
    private readonly Dictionary<GameObject, List<Renderer>> rendersComplementos = new();

    // La mesa del pack se escalo entera para que su altura casara con la de las cartas (0,865 m), y asi quedo
    // estrecha. Aqui se ensancha solo en horizontal, antes de que nada mida su radio (chapas, arco del turno...).
    private void EnsancharMesa()
    {
        GameObject mesa = GameObject.Find("MesaRedondaMus");

        if (mesa == null || Mathf.Approximately(anchoMesa, 1f))
            return;

        Vector3 e = mesa.transform.localScale;
        mesa.transform.localScale = new Vector3(e.x * anchoMesa, e.y, e.z * anchoMesa);
        radioMesaMedido = 0f;
    }

    // En tus modelos la raiz (LILA_Posicion...) no tiene giro: el giro y la escala estan en el modelo hijo,
    // y cada uno es distinto. Por eso se trabaja siempre con el cuerpo (CONTROL_RAIZ) y la cabeza (CONTROL_CABEZA).
    private Transform Buscar(GameObject modelo, string final, Dictionary<GameObject, Transform> cache)
    {
        if (modelo == null)
            return null;

        if (cache.TryGetValue(modelo, out Transform t) && t != null)
            return t;

        t = null;

        foreach (Transform h in modelo.GetComponentsInChildren<Transform>(true))
            if (h.name.EndsWith(final))
            {
                t = h;
                break;
            }

        cache[modelo] = t;
        return t;
    }

    private Vector3 CuerpoDe(GameObject modelo)
    {
        Transform t = Buscar(modelo, "_CONTROL_RAIZ", cuerpos);
        return t != null ? t.position : modelo != null ? modelo.transform.position : Vector3.zero;
    }

    private Vector3 CabezaDe(GameObject modelo)
    {
        Transform t = Buscar(modelo, "_CONTROL_CABEZA", cabezas);
        return t != null ? t.position : CuerpoDe(modelo) + Vector3.up * alturaCabezas;
    }

    // La cadera (donde se apoya en la silla): un tercio del camino de los pies a la cabeza.
    private Vector3 CaderaDe(GameObject modelo) => Vector3.Lerp(CuerpoDe(modelo), CabezaDe(modelo), 0.32f);

    private static Vector3 Plano(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.000001f ? v.normalized : Vector3.forward;
    }
    private string claveColocacion;
    private string claveComplementos;
    private bool necesitaColorear;

    private GameObject plantillaComplementos;
    private bool plantillaCargada;
    private readonly Dictionary<GameObject, List<GameObject>> complementosPuestos = new();
    private readonly Dictionary<GameObject, List<Renderer>> piezasEscondidas = new();

    private int complementoProbador = -1;

    // ---------- Quien soy y que llevo ----------

    // Mi silla: en partida la de la partida; en la sala la que he elegido; en el menu la 0.
    private int MiPuesto()
    {
        if (partida.PuestoLocal >= 0)
            return partida.PuestoLocal;

        NetworkManager red = NetworkManager.Singleton;

        if (red == null || !red.IsListening || !partida.IsSpawned)
            return 0;

        for (int p = 0; p < 4; p++)
            if (partida.ClienteEnSitio(p) == red.LocalClientId)
                return p;

        return -1;
    }

    private bool EnLaRed => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && partida.IsSpawned;

    // Aspecto (personaje, traje, complementos) de quien esta en esa silla.
    private int AspectoDePuesto(int puesto)
    {
        if (!EnLaRed)
            return puesto == 0 ? TaquillaMus.AspectoPropio : 0;

        return partida.AspectoEnSitio(puesto);
    }

    // ---------- Cada frame ----------

    private void ActualizarPersonajes()
    {
        // Sin conexion: yo en la silla 0 con mi personaje, el resto los que sobran.
        if (!EnLaRed)
        {
            ColoresJugadoresMus.PonerPersonajes(0, 1, 2, 3);
            ColoresJugadoresMus.PonerAspectos(TaquillaMus.AspectoPropio, 0, 0, 0);
        }

        ColocarPersonajes();
        ColocarCamaraSiCambiaDeSilla();
        PonerComplementosEnLaMesa();
        EsconderMiSilla();
    }

    // ---------- Sillas fijas: la camara va a la tuya ----------

    // Las sillas son sitios fijos de la mesa: la 0 abajo (donde estaba la camara), 1 derecha, 2 enfrente, 3 izquierda.
    // Cada jugador se sienta en la suya y la camara se pone detras de TU silla.
    private int SillaCamara
    {
        get
        {
            int p = MiPuesto();
            return p >= 0 ? p : 0;
        }
    }

    // Vista en primera persona (desde tu silla): tu personaje y tu silla no se ven.
    private bool PrimeraPersona => !taquillaAbierta && !enRevision && !(DemoActiva && !vistaJugadorDemo);

    private readonly GameObject[] sillas = new GameObject[4];
    private Transform manoJugador;          // tus cartas en 3D (ManoJugador3D): van siempre delante de tu camara
    private Vector3 manoRelPos;
    private Quaternion manoRelRot;
    private Vector3 camaraPosSilla0;
    private Quaternion camaraGiroSilla0;
    private int sillaCamaraColocada = -1;
    private GameObject modeloOculto, sillaOculta;
    private readonly List<Renderer> rendersOcultos = new();

    private void PrepararSillas(Vector3 centro)
    {
        // Las tres sillas de tu escena se asignan al sitio que tienen mas cerca.
        foreach (string nombre in new[] { "Silla_AsientoDerecha", "Silla_AsientoFrente", "Silla_AsientoIzquierda" })
        {
            GameObject silla = GameObject.Find(nombre);

            if (silla == null)
                continue;

            int mejor = -1;
            float mejorDistancia = float.MaxValue;

            for (int s = 1; s < 4; s++)
            {
                float d = (Plano3(silla.transform.position) - Plano3(anclaPosicion[s])).sqrMagnitude;

                if (d < mejorDistancia)
                {
                    mejorDistancia = d;
                    mejor = s;
                }
            }

            if (mejor >= 0)
                sillas[mejor] = silla;
        }

        // Tu sitio no tenia silla (eras la camara): se pone una igual que la de enfrente, al otro lado de la mesa.
        GameObject modelo = sillas[2];

        // La caja que hacia de asiento en tu sitio se esconde: ahora hay una silla de verdad.
        GameObject caja = GameObject.Find("AsientoJugador");

        if (caja != null && modelo != null)
            foreach (Renderer r in caja.GetComponentsInChildren<Renderer>())
                r.enabled = false;

        if (sillas[0] == null && modelo != null)
        {
            Vector3 p = modelo.transform.position;
            Vector3 espejo = new(2f * centro.x - p.x, p.y, 2f * centro.z - p.z);
            GameObject copia = Instantiate(modelo, modelo.transform.parent);
            copia.name = "Silla_AsientoAbajo";
            copia.transform.SetPositionAndRotation(espejo, Quaternion.AngleAxis(180f, Vector3.up) * modelo.transform.rotation);
            sillas[0] = copia;
        }
    }

    private static Vector3 Plano3(Vector3 v) => new(v.x, 0f, v.z);

    private void ColocarCamaraSiCambiaDeSilla()
    {
        if (modeloDePersonaje == null || anclaMirada == null)
            return;

        int silla = SillaCamara;

        if (silla == sillaCamaraColocada)
            return;

        sillaCamaraColocada = silla;
        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;

        if (cam == null)
            return;

        // La misma vista de siempre, girada alrededor de la mesa hasta quedar detras de tu silla.
        float angulo = Vector3.SignedAngle(anclaMirada[0], anclaMirada[silla], Vector3.up);
        Quaternion giro = Quaternion.AngleAxis(angulo, Vector3.up);
        Vector3 centro = CentroMesa();
        Vector3 pos = centro + giro * (camaraPosSilla0 - centro);
        Quaternion rot = giro * camaraGiroSilla0;

        // Tus cartas 3D van delante de la camara de tu silla.
        if (manoJugador != null)
        {
            manoJugador.SetPositionAndRotation(pos + rot * manoRelPos, rot * manoRelRot);
            reposoManoPos = manoJugador.position;   // ManoPropia.cs la sube y baja desde aqui al mirar tus cartas
            reposoManoRot = manoJugador.rotation;
            hayReposoMano = true;
        }

        // Si ahora mismo manda otra camara (revision, probador, demo), se cambia el sitio al que vuelve.
        if (camaraMovida)
        {
            posicionCamaraGuardada = pos;
            rotacionCamaraGuardada = rot;
        }
        else if (camaraProbadorActiva)
        {
            posAntesProbador = pos;
            rotAntesProbador = rot;
        }
        else if (DemoActiva && camaraDemoIniciada)
        {
            posCamOriginal = pos;
            rotCamOriginal = rot;
        }
        else
        {
            cam.transform.SetPositionAndRotation(pos, rot);
        }

        // La mirada libre y la camara de 4 vistas parten de la nueva silla.
        if (!miradaIniciada)
            fovBase = cam.fieldOfView;
        else
            cam.fieldOfView = fovBase;

        Vector3 e = rot.eulerAngles;
        yawBase = yawActual = yawObjetivo = e.y;
        pitchBase = pitchActual = pitchObjetivo = Mathf.DeltaAngle(0f, e.x);
        miradaIniciada = true;

        if (controlCamaraJugador != null)
            controlCamaraJugador.PonerVistaBase(rot);
    }

    // En primera persona se esconden tu personaje y tu silla (si no, los tendrias delante de la camara).
    private void EsconderMiSilla()
    {
        bool ocultar = PrimeraPersona && modelosPorSitio != null;
        GameObject modelo = ocultar ? ModeloEnSitio(SillaCamara) : null;
        GameObject silla = ocultar ? sillas[SillaCamara] : null;

        if (modelo != modeloOculto || silla != sillaOculta)
        {
            // Se vuelve a ensenar lo que se habia escondido (menos el gorro que tapa un sombrero).
            List<Renderer> tapados = modeloOculto != null && piezasEscondidas.TryGetValue(modeloOculto, out List<Renderer> l) ? l : null;

            foreach (Renderer r in rendersOcultos)
                if (r != null && (tapados == null || !tapados.Contains(r)))
                    r.enabled = true;

            rendersOcultos.Clear();
            modeloOculto = modelo;
            sillaOculta = silla;
            proximoRepasoOcultos = 0f;   // al cambiar de silla se esconde ya, sin esperar
        }

        // Por si han aparecido piezas nuevas (complementos, cartas...): dos veces por segundo basta, y recorrer todas
        // las piezas en cada fotograma costaba (y llenaba la memoria de basura, que luego da tirones).
        if (Time.unscaledTime < proximoRepasoOcultos)
            return;

        proximoRepasoOcultos = Time.unscaledTime + 0.5f;
        Ocultar(modeloOculto);
        Ocultar(sillaOculta);
    }

    private float proximoRepasoOcultos;
    private readonly List<Renderer> piezasParaOcultar = new();

    private void Ocultar(GameObject objeto)
    {
        if (objeto == null)
            return;

        objeto.GetComponentsInChildren(true, piezasParaOcultar);

        foreach (Renderer r in piezasParaOcultar)
        {
            if (!r.enabled)
                continue;

            r.enabled = false;
            rendersOcultos.Add(r);
        }
    }

    private bool sillasPreparadas = true;

    private void ColocarPersonajes()
    {
        if (!sillasPreparadas)
            return;

        // Se espera a que las animaciones ya hayan colocado a todos (la pose del primer frame no vale).
        if (modeloDePersonaje == null && Time.frameCount < 5)
            return;

        if (modeloDePersonaje == null)
        {
            modeloDePersonaje = new GameObject[4];
            anclaPosicion = new Vector3[4];
            anclaMirada = new Vector3[4];
            giroOriginal = new Quaternion[4];
            miradaLocal = new Vector3[4];
            caderaLocal = new Vector3[4];
            alturaOriginal = new float[4];
            escalaOriginal = new Vector3[4];

            // Centro de la mesa (tu silla esta mas atras que las demas, asi que no vale la media de las sillas).
            Vector3 centro = CentroMesa();

            for (int sitio = 0; sitio < 4; sitio++)
            {
                if (ModeloEnSitio(sitio) == null)
                {
                    modeloDePersonaje = null;
                    sillasPreparadas = false;
                    Debug.LogWarning("[PERSONAJES] Falta algun modelo en la mesa: no se cambian de silla.");
                    return;
                }
            }

            // Sillas 1, 2 y 3: donde estaba la cadera de su modelo y hacia donde queda la mesa desde ahi.
            float sumaAlturas = 0f;

            for (int sitio = 1; sitio < 4; sitio++)
            {
                GameObject ocupante = ModeloEnSitio(sitio);
                anclaPosicion[sitio] = CaderaDe(ocupante);
                anclaMirada[sitio] = Plano(centro - anclaPosicion[sitio]);

                if (sitio != 2)
                    sumaAlturas += Vector3.Distance(CuerpoDe(ocupante), CabezaDe(ocupante));
            }

            // Silla 0 (la tuya): en tu escena el modelo estaba escondido detras de la camara;
            // se pone como la de enfrente, al otro lado de la mesa.
            Vector3 frente = anclaPosicion[2];
            anclaPosicion[0] = new Vector3(2f * centro.x - frente.x, frente.y, 2f * centro.z - frente.z);
            anclaMirada[0] = Plano(centro - anclaPosicion[0]);

            // Todos del tamano de los de los lados (MENTA estaba mas pequeno y ahora se ve desde todas partes).
            alturaObjetivo = sumaAlturas / 2f * escalaPersonajes;

            // Las caderas, a la altura de las de los lados (son sillas iguales y todos tienen ya el mismo tamano).
            float alturaCadera = (anclaPosicion[1].y + anclaPosicion[3].y) / 2f;
            anclaPosicion[0].y = alturaCadera;
            anclaPosicion[2].y = alturaCadera;

            PrepararSillas(centro);

            // La camara de tu escena es la de la silla 0; para las demas se gira alrededor de la mesa.
            Camera cam = camaraJugador != null ? camaraJugador : Camera.main;

            if (cam != null)
            {
                Vector3 camaraEscena = camaraMovida ? posicionCamaraGuardada : cam.transform.position;
                camaraGiroSilla0 = miradaIniciada ? Quaternion.Euler(pitchBase, yawBase, 0f)
                    : camaraMovida ? rotacionCamaraGuardada : cam.transform.rotation;

                // Tus cartas 3D (las que ves al mirar abajo): se guarda donde estan respecto a la camara de tu escena,
                // para llevarlas siempre delante de tu camara (en cualquier silla).
                GameObject mano = GameObject.Find("ManoJugador3D");

                if (mano != null)
                {
                    manoJugador = mano.transform;
                    Quaternion inversa = Quaternion.Inverse(camaraGiroSilla0);
                    manoRelPos = inversa * (manoJugador.position - camaraEscena);
                    manoRelRot = inversa * manoJugador.rotation;
                }

                // Un poco mas atras y arriba: se ve mejor la mesa y los personajes no llenan la pantalla.
                camaraPosSilla0 = camaraEscena + Plano(camaraEscena - centro) * alejarCamara + Vector3.up * subirCamara;
            }

            // Cada modelo: hacia donde mira (en tu escena todos miran a la mesa) y su cadera, respecto a su raiz.
            for (int k = 0; k < 4; k++)
            {
                GameObject m = GameObject.Find(SitiosMesaMus.NombresModelos[k]);
                modeloDePersonaje[k] = m;

                if (m == null)
                    continue;

                Transform raiz = m.transform;
                giroOriginal[k] = raiz.rotation;
                escalaOriginal[k] = raiz.localScale;
                alturaOriginal[k] = Mathf.Max(0.01f, Vector3.Distance(CuerpoDe(m), CabezaDe(m)));
                miradaLocal[k] = Quaternion.Inverse(raiz.rotation) * Plano(centro - CaderaDe(m));
                caderaLocal[k] = Quaternion.Inverse(raiz.rotation) * (CaderaDe(m) - raiz.position);
            }
        }

        // Si esta desmarcado, los modelos se quedan como en tu escena (la camara si va a tu silla).
        if (!cambiarPersonajesDeSilla)
            return;

        string clave = ColoresJugadoresMus.Version.ToString();

        if (clave == claveColocacion)
            return;

        claveColocacion = clave;

        for (int sitio = 0; sitio < 4; sitio++)
        {
            int k = ColoresJugadoresMus.PersonajeDe(sitio);
            GameObject m = modeloDePersonaje[k];

            if (m == null)
                continue;

            // Se gira solo en horizontal para que vuelva a mirar a la mesa desde esta silla,
            // y se mueve para que su cadera quede donde estaba la del que se sentaba aqui.
            Vector3 mirabaAntes = giroOriginal[k] * miradaLocal[k];
            float angulo = Vector3.SignedAngle(mirabaAntes, anclaMirada[sitio], Vector3.up);
            Quaternion giroRaiz = Quaternion.AngleAxis(angulo, Vector3.up) * giroOriginal[k];

            // Todos del mismo tamano.
            float factor = alturaObjetivo > 0.01f ? alturaObjetivo / alturaOriginal[k] : 1f;
            m.transform.localScale = escalaOriginal[k] * factor;
            m.transform.SetPositionAndRotation(anclaPosicion[sitio] - giroRaiz * (caderaLocal[k] * factor), giroRaiz);
            modelosPorSitio[sitio] = m;
            gestos[sitio] = null;
        }

        ReiniciarAbanicos();
        claveComplementos = null;
        necesitaColorear = true;
    }

    // ---------- Complementos ----------

    private void PonerComplementosEnLaMesa()
    {
        if (modeloDePersonaje == null)
            return;

        string clave = claveColocacion + "|" + partida.VersionSala + "|" + TaquillaMus.AspectoPropio + "|" + complementoProbador + "|" + taquillaAbierta;

        if (clave == claveComplementos)
            return;

        claveComplementos = clave;
        int mio = MiPuesto();

        for (int puesto = 0; puesto < 4; puesto++)
        {
            int k = ColoresJugadoresMus.PersonajeDe(puesto);
            int mascara = TaquillaMus.ComplementosDe(AspectoDePuesto(puesto), puesto);

            // En tu silla se ve siempre lo que llevas puesto ahora (y lo que te estas probando).
            if (puesto == mio)
            {
                mascara = TaquillaMus.ComplementosMios;

                if (taquillaAbierta && complementoProbador >= 0)
                {
                    HuecoComplemento hueco = TaquillaMus.Complementos[complementoProbador].Hueco;

                    for (int i = 0; i < TaquillaMus.Complementos.Length; i++)
                        if (TaquillaMus.Complementos[i].Hueco == hueco)
                            mascara &= ~(1 << i);

                    mascara |= 1 << complementoProbador;
                }
            }

            PonerComplementos(modeloDePersonaje[k], mascara);
        }

        necesitaColorear = true;
    }

    private void PonerComplementos(GameObject modelo, int mascara)
    {
        if (modelo == null)
            return;

        if (!plantillaCargada)
        {
            plantillaCargada = true;
            GameObject recurso = Resources.Load<GameObject>(rutaComplementos);

            if (recurso == null)
            {
                Debug.LogWarning("[PERSONAJES] No se encontro " + rutaComplementos + " en Resources: sin complementos.");
            }
            else
            {
                plantillaComplementos = Instantiate(recurso);
                plantillaComplementos.name = "PlantillaComplementos";
                plantillaComplementos.SetActive(false);

                // Unidad del modelo: en Blender la cabeza esta a 1.87 del CONTROL_RAIZ; en Unity sale a 0.0187
                // (todo va en centesimas). Los ajustes de abajo se escriben en metros de Blender y se pasan con esto.
                foreach (Transform t in plantillaComplementos.GetComponentsInChildren<Transform>(true))
                    if (t.name == "ACC_CONTROL_CABEZA" && t.localPosition.sqrMagnitude > 0f)
                    {
                        unidadComplementos = t.localPosition.magnitude / 1.87f;
                        break;
                    }
            }
        }

        // Quitar lo que llevaba.
        if (complementosPuestos.TryGetValue(modelo, out List<GameObject> antes))
            foreach (GameObject o in antes)
                if (o != null)
                    Destroy(o);

        if (piezasEscondidas.TryGetValue(modelo, out List<Renderer> escondidas))
            foreach (Renderer r in escondidas)
                if (r != null)
                    r.enabled = true;

        List<GameObject> puestos = new();
        List<Renderer> ocultas = new();
        List<Renderer> renders = new();
        complementosPuestos[modelo] = puestos;
        piezasEscondidas[modelo] = ocultas;
        rendersComplementos[modelo] = renders;

        // Lo que se acaba de poner en la taquilla (para soltar polvo o chispas al estrenarlo).
        int mascaraAntes = mascarasPuestas.TryGetValue(modelo, out int m0) ? m0 : -1;
        mascarasPuestas[modelo] = mascara;
        bool estrenando = mascaraAntes >= 0 && taquillaAbierta && modelo == MiModelo();

        if (plantillaComplementos == null || mascara == 0)
            return;

        Transform[] delModelo = modelo.GetComponentsInChildren<Transform>(true);
        Transform[] dePlantilla = plantillaComplementos.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < TaquillaMus.Complementos.Length; i++)
        {
            if ((mascara & (1 << i)) == 0)
                continue;

            ComplementoMus c = TaquillaMus.Complementos[i];
            string prefijo = "ACC_" + c.Nombre + "_";

            foreach (Transform pieza in dePlantilla)
            {
                if (!pieza.name.StartsWith(prefijo) || pieza.parent == null || !pieza.parent.name.StartsWith("ACC_CONTROL_"))
                    continue;

                // Se cuelga del mismo control del personaje (CONTROL_CABEZA o CONTROL_RAIZ).
                string control = "_" + pieza.parent.name.Substring(4);
                Transform destino = null;

                foreach (Transform t in delModelo)
                    if (t.name.EndsWith(control))
                    {
                        destino = t;
                        break;
                    }

                if (destino == null)
                    continue;

                GameObject copia = Instantiate(pieza.gameObject, destino, false);
                copia.name = pieza.name;
                AjustarComplemento(c.Nombre, copia.transform, unidadComplementos);
                copia.SetActive(true);
                puestos.Add(copia);
                renders.AddRange(copia.GetComponentsInChildren<Renderer>(true));

                piezasDelComplemento.Add(copia.transform);
            }

            if (c.Nombre == "Gafas")
                AjustarGafasALosOjos(delModelo, piezasDelComplemento);
            else if (c.Nombre == "Puro")
                AjustarPuroALaBoca(delModelo, piezasDelComplemento, renders);
            else if (c.Nombre == "Pendiente")
                AjustarPendienteALaOreja(delModelo, piezasDelComplemento);

            AdornarComplemento(c, piezasDelComplemento, renders, estrenando && (mascaraAntes & (1 << i)) == 0);
            piezasDelComplemento.Clear();

            if (c.TapaCabeza)
                foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled && (r.name.Contains("_Gorro_") || r.name.Contains("_Pelo_Casquete")))
                    {
                        r.enabled = false;
                        ocultas.Add(r);
                    }
        }
    }

    private float unidadComplementos = 0.01f;
    private readonly List<Transform> piezasDelComplemento = new();
    private readonly Dictionary<GameObject, int> mascarasPuestas = new();

    // Cuanto mas grande que el ojo es cada cristal (1 = justo el blanco del ojo).
    [SerializeField, Range(1f, 2f)] private float tamanoCristalGafas = 1.3f;

    // Alto del aro del pendiente respecto al de la oreja (1 = tan alto como la oreja).
    [SerializeField, Range(0.2f, 1f)] private float tamanoPendiente = 0.5f;

    // El pendiente iba agrandado a ojo (x3.2) y colgaba casi a la altura de la barbilla. Se mide con la oreja
    // de verdad del personaje (la de su mismo lado): un aro proporcionado a ella, colgando del lobulo.
    private void AjustarPendienteALaOreja(Transform[] delModelo, List<Transform> piezas)
    {
        foreach (Transform aro in piezas)
        {
            Transform espacio = aro.parent;
            Transform oreja = null;

            foreach (Transform t in delModelo)
                if (t.name.Contains("_Oreja_") && t.parent == espacio && Mathf.Sign(t.localPosition.x) == Mathf.Sign(aro.localPosition.x))
                {
                    oreja = t;
                    break;
                }

            if (oreja == null || !CajaEn(oreja, espacio, out Bounds bOreja) || !CajaEn(aro, espacio, out Bounds bAro) || bAro.size.z <= 0f)
                continue;

            // En el espacio del control de la cabeza +Z es hacia arriba (como en Blender).
            float f = Mathf.Clamp(bOreja.size.z * tamanoPendiente / bAro.size.z, 0.3f, 4f);
            float alto = bAro.size.z * f;
            Vector3 centroEscalado = aro.localPosition + (bAro.center - aro.localPosition) * f;

            // Un poco por fuera de la oreja y con lo alto del aro metido en el lobulo.
            Vector3 destino = new(bOreja.center.x + Mathf.Sign(bOreja.center.x) * bOreja.extents.x * 0.2f,
                                  bOreja.center.y,
                                  bOreja.min.z - alto * 0.5f + alto * 0.15f);

            aro.localScale *= f;
            aro.localPosition += destino - centroEscalado;
        }
    }

    // Las gafas venian hechas a ojo y tapaban media cara. Se encaja cada cristal en su ojo de verdad
    // (BlancoOjo_D / BlancoOjo_I del personaje), el puente entre los dos y las patillas pegadas al aro.
    private void AjustarGafasALosOjos(Transform[] delModelo, List<Transform> piezas)
    {
        Transform ojoD = null, ojoI = null, aroD = null, aroI = null, puente = null;
        List<Transform> patillas = new();

        foreach (Transform t in delModelo)
            if (t.name.EndsWith("BlancoOjo_D")) ojoD = t;
            else if (t.name.EndsWith("BlancoOjo_I")) ojoI = t;

        foreach (Transform t in piezas)
            if (t.name.EndsWith("Aro_D")) aroD = t;
            else if (t.name.EndsWith("Aro_I")) aroI = t;
            else if (t.name.EndsWith("Puente")) puente = t;
            else if (t.name.Contains("Patilla")) patillas.Add(t);

        if (ojoD == null || ojoI == null || aroD == null || aroI == null)
            return;

        // Todo se mide en el espacio del control de la cabeza (de donde cuelgan las gafas).
        Transform espacio = aroD.parent;

        if (!CajaEn(ojoD, espacio, out Bounds bOjoD) || !CajaEn(ojoI, espacio, out Bounds bOjoI) ||
            !CajaEn(aroD, espacio, out Bounds bAroD) || !CajaEn(aroI, espacio, out Bounds bAroI))
            return;

        // El eje mas fino del aro es hacia donde mira la cara; los otros dos dan su diametro.
        Vector3 e = bAroD.extents;
        int fondo = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2;
        float radioAro = Mathf.Max(e[(fondo + 1) % 3], e[(fondo + 2) % 3]);
        float radioOjo = 0.5f * (Mathf.Max(bOjoD.extents[(fondo + 1) % 3], bOjoD.extents[(fondo + 2) % 3]) +
                                 Mathf.Max(bOjoI.extents[(fondo + 1) % 3], bOjoI.extents[(fondo + 2) % 3]));

        if (radioAro <= 0f || radioOjo <= 0f)
            return;

        float f = Mathf.Clamp(radioOjo * tamanoCristalGafas / radioAro, 0.25f, 1.5f);

        // Cada aro: mismo tamano relativo al ojo, delante de el (justo por fuera del blanco del ojo).
        float delante = Mathf.Sign(bAroD.center[fondo] - bOjoD.center[fondo]);
        Vector3 Colocar(Transform aro, Bounds aroCaja, Bounds ojo)
        {
            Vector3 destino = ojo.center;
            destino[fondo] = ojo.center[fondo] + delante * (ojo.extents[fondo] + aroCaja.extents[fondo] * f * 1.5f);
            aro.localScale *= f;
            aro.localPosition += destino - aroCaja.center;
            return destino;
        }

        Vector3 cD = Colocar(aroD, bAroD, bOjoD);
        Vector3 cI = Colocar(aroI, bAroI, bOjoI);
        float radioNuevo = radioAro * f;

        // Puente: entre los dos aros, un poco por encima del centro, ancho justo para tocarlos.
        if (puente != null && CajaEn(puente, espacio, out Bounds bPuente))
        {
            Vector3 eje = cD - cI;
            int lado = Mathf.Abs(eje.x) >= Mathf.Abs(eje.y) && Mathf.Abs(eje.x) >= Mathf.Abs(eje.z) ? 0
                     : Mathf.Abs(eje.y) >= Mathf.Abs(eje.z) ? 1 : 2;
            int alto = 3 - fondo - lado;
            float hueco = Mathf.Max(radioNuevo * 0.3f, Mathf.Abs(eje[lado]) - 2f * radioNuevo + radioNuevo * 0.25f);
            float g = bPuente.size[lado] > 0f ? Mathf.Clamp(hueco / bPuente.size[lado], 0.2f, 1.5f) : f;
            Vector3 destino = (cD + cI) * 0.5f;
            destino[alto] += Mathf.Sign(bPuente.center[alto] - bAroD.center[alto]) * radioNuevo * 0.3f;
            puente.localScale *= g;
            puente.localPosition += destino - bPuente.center;
        }

        // Patillas: empiezan en el borde de fuera de su aro (hacia atras se meten en la cabeza).
        foreach (Transform p in patillas)
        {
            if (!CajaEn(p, espacio, out Bounds bP))
                continue;

            bool derecha = p.name.EndsWith("_D");
            Bounds aroCaja = derecha ? bAroD : bAroI;
            Vector3 cAro = derecha ? cD : cI;
            Vector3 eje = cD - cI;
            int lado = Mathf.Abs(eje.x) >= Mathf.Abs(eje.y) && Mathf.Abs(eje.x) >= Mathf.Abs(eje.z) ? 0
                     : Mathf.Abs(eje.y) >= Mathf.Abs(eje.z) ? 1 : 2;
            float fuera = Mathf.Sign(cAro[lado] - (cD[lado] + cI[lado]) * 0.5f);
            float bordeAntes = aroCaja.center[lado] + fuera * radioAro;
            float bordeAhora = cAro[lado] + fuera * radioNuevo;

            Vector3 mover = Vector3.zero;
            mover[lado] = bordeAhora - bordeAntes;
            mover[fondo] = cAro[fondo] - aroCaja.center[fondo];
            p.localPosition += mover;
        }
    }

    // El puro salia de la mejilla. Se lleva su punta de dentro a la comisura de la boca de cada personaje
    // (la sonrisa del personaje), mirando hacia delante y un poco caido como si lo mordiera, y se le enciende
    // la brasa con humo (HumoPuroMus).
    private void AjustarPuroALaBoca(Transform[] delModelo, List<Transform> piezas, List<Renderer> renders)
    {
        Transform labio = null, nariz = null, ojoD = null, ojoI = null, cuerpo = null, ceniza = null, brasa = null;

        foreach (Transform t in delModelo)
            if (t.name.EndsWith("Boca_Mordisco_Labio")) labio = t;
            else if (t.name.EndsWith("Nariz_Boton")) nariz = t;
            else if (t.name.EndsWith("BlancoOjo_D")) ojoD = t;
            else if (t.name.EndsWith("BlancoOjo_I")) ojoI = t;

        foreach (Transform t in piezas)
            if (t.name == "ACC_Puro_Puro") cuerpo = t;
            else if (t.name.EndsWith("Ceniza")) ceniza = t;
            else if (t.name.EndsWith("Brasa")) brasa = t;

        if (cuerpo == null)
            return;

        Transform espacio = cuerpo.parent;

        if (labio != null && nariz != null && ojoD != null && ojoI != null &&
            CajaEn(labio, espacio, out Bounds bLabio) && CajaEn(nariz, espacio, out Bounds bNariz) &&
            CajaEn(ojoD, espacio, out Bounds bOjoD) && CajaEn(ojoI, espacio, out Bounds bOjoI) &&
            CajaEn(cuerpo, espacio, out Bounds bCuerpo) && cuerpo.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
        {
            // Ejes de la cara: hacia delante (la nariz), de lado (de un ojo al otro).
            int delanteEje = EjeMayor(bNariz.center);
            int ladoEje = EjeMayor(bOjoD.center - bOjoI.center);

            if (delanteEje != ladoEje)
            {
                // Las dos puntas del puro: la de dentro es la mas cercana al centro de la cabeza.
                Bounds m = mf.sharedMesh.bounds;
                int largoEje = EjeMayor(m.extents);
                Vector3 mitad = Vector3.zero;
                mitad[largoEje] = m.extents[largoEje];
                Matrix4x4 a = espacio.worldToLocalMatrix * cuerpo.localToWorldMatrix;
                Vector3 p1 = a.MultiplyPoint3x4(m.center + mitad), p2 = a.MultiplyPoint3x4(m.center - mitad);
                Vector3 dentro = p1.sqrMagnitude < p2.sqrMagnitude ? p1 : p2;

                Vector3 fuera = p1.sqrMagnitude < p2.sqrMagnitude ? p2 : p1;
                float largo = (fuera - dentro).magnitude;
                int altoEje = 3 - delanteEje - ladoEje;
                float lado = Mathf.Sign(bCuerpo.center[ladoEje] - bLabio.center[ladoEje]);
                float delanteSigno = Mathf.Sign(bNariz.center[delanteEje]);
                float arribaSigno = Mathf.Sign(bOjoD.center[altoEje] - bLabio.center[altoEje]);

                // Que salga de la boca hacia delante y un poco caido, no de lado como antes.
                Vector3 quiero = Vector3.zero;
                quiero[delanteEje] = delanteSigno * 0.85f;
                quiero[ladoEje] = lado * 0.3f;
                quiero[altoEje] = -arribaSigno * 0.38f;
                Quaternion giro = Quaternion.FromToRotation((fuera - dentro).normalized, quiero.normalized);

                foreach (Transform t in piezas)
                {
                    t.localPosition = dentro + giro * (t.localPosition - dentro);
                    t.localRotation = giro * t.localRotation;
                }

                // Boca de verdad: la sonrisa (la del mordisco solo sale en la sena). La punta va metida en la
                // comisura, hundida un poco hacia dentro para que parezca que lo muerde.
                Bounds boca = bLabio;

                foreach (Transform t in delModelo)
                    if (t.name.EndsWith("_Sonrisa") && CajaEn(t, espacio, out Bounds bSonrisa))
                    {
                        boca = bSonrisa;
                        break;
                    }

                Vector3 comisura = boca.center;
                comisura[ladoEje] += lado * boca.extents[ladoEje] * 0.6f;
                comisura[delanteEje] -= delanteSigno * largo * 0.18f;

                Vector3 mover = comisura - dentro;

                foreach (Transform t in piezas)
                    t.localPosition += mover;
            }
        }

        if (ceniza != null)
        {
            HumoPuroMus humo = ceniza.gameObject.AddComponent<HumoPuroMus>();
            humo.Preparar(brasa != null ? brasa.GetComponent<Renderer>() : null);

            if (humo.RenderHumo != null)
                renders.Add(humo.RenderHumo);
        }
    }

    // Particulas de cada complemento: el pendiente y las gafas destellan de vez en cuando; al estrenar
    // algo en la taquilla, los sombreros sueltan una nubecilla de polvo y lo demas unas chispas.
    private void AdornarComplemento(ComplementoMus c, List<Transform> piezas, List<Renderer> renders, bool estrenado)
    {
        foreach (Transform t in piezas)
        {
            bool aro = c.Nombre == "Gafas" && t.name.Contains("Aro_");

            if (c.Nombre != "Pendiente" && !aro)
                continue;

            if (!t.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null)
                continue;

            Bounds b = mf.sharedMesh.bounds;
            float tamano = Vector3.Scale(b.size, t.lossyScale).magnitude * (aro ? 0.35f : 0.8f);
            // En el cristal, arriba a un lado (donde pegaria la luz); en el pendiente, en el aro.
            Vector3 donde = aro ? b.center + Vector3.Scale(b.extents, new Vector3(-0.45f, 0.45f, 0.45f)) : b.center + new Vector3(b.extents.x * 0.6f, 0f, 0f);
            BrilloMus brillo = t.gameObject.AddComponent<BrilloMus>();
            brillo.Preparar(donde, tamano, aro ? 4f : 2.5f, aro ? 9f : 5f);
            renders.Add(brillo.Render);
        }

        if (!estrenado || piezas.Count == 0)
            return;

        Bounds todo = default;
        bool primera = true;

        foreach (Transform t in piezas)
            if (t.TryGetComponent(out Renderer r))
            {
                if (primera) { todo = r.bounds; primera = false; }
                else todo.Encapsulate(r.bounds);
            }

        if (primera)
            return;

        float medida = Mathf.Max(todo.size.x, todo.size.y, todo.size.z);

        if (c.Hueco == HuecoComplemento.Cabeza)
            EfectosMus.Polvo(new Vector3(todo.center.x, todo.min.y + todo.size.y * 0.2f, todo.center.z), medida);
        else
            EfectosMus.Chispas(todo.center, Mathf.Max(medida, 0.15f * AltoDe(MiModelo())));
    }

    // Cuanto mide un personaje de los pies a la cabeza (para dar tamano a los efectos).
    private float AltoDe(GameObject modelo)
    {
        return modelo == null ? 1f : Mathf.Max(0.3f, CabezaDe(modelo).y - CuerpoDe(modelo).y);
    }

    // Al comprar en la taquilla: chispas de oro sobre tu personaje.
    private void ChispasDeCompra()
    {
        GameObject m = MiModelo();

        if (m == null)
            return;

        float alto = AltoDe(m);
        EfectosMus.Chispas(CabezaDe(m) + Vector3.up * alto * 0.25f, alto * 0.45f);
    }

    // Al echar un ordago todos los que fuman le dan una calada larga (mas dramatico).
    private void CaladaDeOrdago()
    {
        if (modeloDePersonaje == null)
            return;

        foreach (GameObject m in modeloDePersonaje)
            if (m != null)
                foreach (HumoPuroMus h in m.GetComponentsInChildren<HumoPuroMus>())
                    h.Bocanada(14);
    }

    private static int EjeMayor(Vector3 v)
    {
        v = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        return v.x >= v.y && v.x >= v.z ? 0 : v.y >= v.z ? 1 : 2;
    }

    // Caja de la malla de una pieza vista desde otro transform (vale aunque la pieza este desactivada).
    private static bool CajaEn(Transform pieza, Transform espacio, out Bounds caja)
    {
        caja = default;
        Mesh malla = null;

        if (pieza.TryGetComponent(out MeshFilter mf)) malla = mf.sharedMesh;
        else if (pieza.TryGetComponent(out SkinnedMeshRenderer smr)) malla = smr.sharedMesh;

        if (malla == null || espacio == null)
            return false;

        Bounds b = malla.bounds;
        Matrix4x4 m = espacio.worldToLocalMatrix * pieza.localToWorldMatrix;
        bool primera = true;

        for (int i = 0; i < 8; i++)
        {
            Vector3 esquina = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 p = m.MultiplyPoint3x4(esquina);

            if (primera) { caja = new Bounds(p, Vector3.zero); primera = false; }
            else caja.Encapsulate(p);
        }

        return true;
    }

    // Con las cabezas tan grandes, la pajarita quedaba debajo de la barbilla y el pendiente era diminuto:
    // se agrandan y se sacan hacia fuera. Las medidas van en metros de Blender (u las pasa a las del modelo).
    // Antes se aplicaban sin u y mandaban la pajarita, la bufanda y el pendiente a metros del personaje.
    // Ejes de las piezas (como en Blender): -Y hacia delante, +Z hacia arriba (respecto al CONTROL_RAIZ).
    private static void AjustarComplemento(string nombre, Transform pieza, float u)
    {
        switch (nombre)
        {
            case "Pajarita":
                Escalar(pieza, new Vector3(0f, -0.43f, 1.37f) * u, 1.9f, new Vector3(0f, -0.14f, -0.12f) * u);
                break;
            case "Bufanda":
                Escalar(pieza, new Vector3(0f, -0.07f, 1.27f) * u, 1.12f, new Vector3(0f, -0.03f, -0.04f) * u);

                // De frente era una tira finisima bajo la barbilla y del mismo tono que el poncho: mas gruesa,
                // y la raya crema un pelin por fuera (estaba justo en la superficie y parpadeaba).
                if (!pieza.name.EndsWith("_Cola"))
                    pieza.localScale = Vector3.Scale(pieza.localScale, new Vector3(1f, 1f, 1.6f));
                if (pieza.name.EndsWith("_Raya"))
                    pieza.localScale = Vector3.Scale(pieza.localScale, new Vector3(1.04f, 1.04f, 1f));
                break;
            case "Pendiente":
                // Girado para que se vea tambien de frente; el tamano y el sitio los pone AjustarPendienteALaOreja.
                pieza.localRotation = Quaternion.AngleAxis(55f, Vector3.forward) * pieza.localRotation;
                break;
        }
    }

    private static void Escalar(Transform pieza, Vector3 centro, float factor, Vector3 mover)
    {
        // El centro solo se usa en Y y Z (en X todas estas piezas son simetricas).
        Vector3 p = pieza.localPosition;
        Vector3 c = new(p.x, centro.y, centro.z);
        pieza.localPosition = c + (p - c) * factor + new Vector3(p.x * (factor - 1f), 0f, 0f) + mover;
        pieza.localScale *= factor;
    }

    // ---------- Camara del probador ----------

    private bool camaraProbadorActiva;
    private Vector3 posAntesProbador, posCamProbador;
    private Quaternion rotAntesProbador, rotCamProbador;

    private GameObject MiModelo()
    {
        int puesto = MiPuesto();

        if (modeloDePersonaje == null)
            return null;

        int k = ColoresJugadoresMus.PersonajeDe(Mathf.Max(0, puesto));
        return modeloDePersonaje[k];
    }

    private void CamaraProbador()
    {
        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;
        GameObject modelo = MiModelo();

        if (cam == null || modelo == null)
            return;

        if (!camaraProbadorActiva)
        {
            camaraProbadorActiva = true;
            posAntesProbador = posCamProbador = cam.transform.position;
            rotAntesProbador = rotCamProbador = cam.transform.rotation;
        }

        if (controlCamaraJugador != null && controlCamaraJugador.enabled)
            controlCamaraJugador.enabled = false;

        Vector3 pie = CuerpoDe(modelo);
        Vector3 posCabeza = CabezaDe(modelo);
        float alto = Mathf.Max(0.3f, posCabeza.y - pie.y);
        Vector3 haciaCentro = CentroMesa() - pie;
        haciaCentro.y = 0f;
        haciaCentro = haciaCentro.sqrMagnitude > 0.0001f ? haciaCentro.normalized : Vector3.forward;
        Vector3 lado = Vector3.Cross(Vector3.up, haciaCentro);

        // La taquilla tapa la izquierda: el personaje se centra en el hueco libre de la derecha y la camara
        // se aleja lo justo para que quepa entero de la cabeza (con sombrero) al pecho, sea cual sea la pantalla.
        float bordeLibre = 0f;   // 0..1: donde acaba el panel de la taquilla por la derecha

        if (panelTaquilla != null && panelTaquilla.activeInHierarchy)
        {
            Vector3[] esquinas = new Vector3[4];
            panelTaquilla.GetComponent<RectTransform>().GetWorldCorners(esquinas);
            bordeLibre = Mathf.Clamp01((esquinas[2].x - cam.pixelRect.xMin) / Mathf.Max(1f, cam.pixelRect.width));
        }

        float anchoLibre = Mathf.Max(0.25f, 1f - bordeLibre);
        float centroLibre = Mathf.Clamp(1f - anchoLibre * 0.5f, 0.5f, 0.85f);
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanH = tanV * cam.aspect;

        // Como una foto de carnet: de frente, a la altura de los ojos, con la cara y los hombros
        // (de lo alto del sombrero hasta el pecho) y el personaje mirando a la camara.
        float medioAlto = alto * 0.46f, medioAncho = alto * 0.42f;
        float distancia = Mathf.Max(medioAlto / (tanV * 0.92f), medioAncho / (tanH * anchoLibre * 0.9f));
        distancia = Mathf.Clamp(distancia * Mathf.Clamp(distanciaProbador / 1.25f, 0.5f, 2f), alto * 0.8f, alto * 5f);

        Vector3 foco = posCabeza - Vector3.up * (alto * 0.1f);
        float desplazar = (2f * centroLibre - 1f) * distancia * tanH;
        Vector3 mirar = foco + lado * desplazar;
        Vector3 destino = mirar + haciaCentro * distancia + Vector3.up * (alto * 0.04f);

        // Que mire al objetivo (y no a las cartas) mientras esta en la taquilla.
        GestosMus gestos = GestosDePuesto(MiPuesto());

        if (gestos != null)
        {
            gestos.MirandoCartas = false;
            gestos.MirarA(cam.transform.position, 0.5f);
        }

        float k = 1f - Mathf.Exp(-Time.deltaTime * 4f);
        posCamProbador = Vector3.Lerp(posCamProbador, destino, k);
        rotCamProbador = Quaternion.Slerp(rotCamProbador, Quaternion.LookRotation(mirar - destino, Vector3.up), k);
        cam.transform.SetPositionAndRotation(posCamProbador, rotCamProbador);
    }

    private void RestaurarCamaraProbador()
    {
        camaraProbadorActiva = false;
        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;

        if (cam != null)
            cam.transform.SetPositionAndRotation(posAntesProbador, rotAntesProbador);

        if (controlCamaraJugador != null)
            controlCamaraJugador.enabled = true;
    }
}
