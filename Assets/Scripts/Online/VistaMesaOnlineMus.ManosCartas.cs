using UnityEngine;

// MANOS QUE MANEJAN LAS CARTAS
// Las manoplas de los personajes van sueltas, asi que se colocan cada frame donde tienen que estar:
//  - La izquierda SUJETA el abanico por abajo, por detras de las cartas.
//  - La derecha descansa en el borde del abanico y de vez en cuando RECOLOCA una carta (la saca un poco y la mete).
//  - Mirando las cartas el abanico se abre; sin mirarlas se cierra y se baja contra el pecho.
//  - Gestos al jugar: envidar = golpecito con el abanico cerrado en la mesa; ordago = golpe fuerte con polvo;
//    no quiero = el abanico cae desganado; descartar = la derecha saca las cartas y las tira a la mesa.
//  - Al repartir, el abanico se va formando carta a carta.
public partial class VistaMesaOnlineMus
{
    [Header("Manos con las cartas")]
    [SerializeField] private bool manosConCartas = true;
    [Tooltip("Cambia las manoplas por manos con dedos (ManoHumanaMus).")]
    [SerializeField] private bool manosConDedos = true;
    [Tooltip("Los personajes apoyan los codos en el borde de la mesa (como en una timba de verdad).")]
    [SerializeField] private bool codosEnLaMesa = true;
    [Tooltip("Cuanto se abren los codos hacia fuera respecto a los hombros (0 = justo delante de cada hombro).")]
    [UnityEngine.Range(0f, 1f)][SerializeField] private float abrirCodos = 0.35f;
    [Tooltip("Apertura del abanico (grados entre cartas) mirandolas y sin mirarlas.")]
    [SerializeField] private float aperturaMirando = 15f, aperturaCerrado = 4f;

    // Cuanto se separa el centro de cada mano del abanico (en altos de carta): mas que medio grueso de la mano, para
    // que la palma quede apoyada por detras sin meterse. Los dedos van casi estirados: si se doblan, van hacia la
    // palma, es decir, hacia las cartas, y las atraviesan.
    private const float SeparacionManoCartas = 0.13f;

    // Con la mano de verdad se mide su palma: apoyada en las cartas, ni metida ni flotando.
    private static float SeparacionDeLasCartas(ManoHumanaMus mano, float altoCarta) =>
        mano != null ? mano.MedioGrueso + altoCarta * 0.015f : altoCarta * SeparacionManoCartas;

    private enum GestoCartas { Ninguno, Golpe, Ordago, Desgana, Descarte }

    private static float DuracionGesto(GestoCartas g) => g switch
    {
        GestoCartas.Golpe => 0.7f,
        GestoCartas.Ordago => 0.9f,
        GestoCartas.Desgana => 1.5f,
        GestoCartas.Descarte => 1.4f,
        _ => 0f
    };

    // Lo que acaba de jugar cada uno se ve en sus manos.
    private void GestoConLasCartas(int sitio, AccionMus accion)
    {
        if (sitio < 0 || sitio > 3 || abanicos[sitio] == null)
            return;

        GestoCartas g = accion.Tipo switch
        {
            TipoAccionMus.Envidar or TipoAccionMus.Reenvidar => GestoCartas.Golpe,
            TipoAccionMus.Ordago => GestoCartas.Ordago,
            TipoAccionMus.NoQuiero or TipoAccionMus.NoHayMus => GestoCartas.Desgana,
            TipoAccionMus.Descartar => GestoCartas.Descarte,
            _ => GestoCartas.Ninguno
        };

        if (g == GestoCartas.Ninguno)
            return;

        AbanicoMano a = abanicos[sitio];
        a.Gesto = g;
        a.InicioGesto = Time.time;
        a.GolpeDado = false;
        a.Descartadas = 0;

        if (g == GestoCartas.Descarte)
            for (int b = 0; b < 4; b++)
                if ((accion.Valor & (1 << b)) != 0)
                    a.Descartadas++;

        a.Descartadas = Mathf.Clamp(a.Descartadas, 1, 4);
        a.CartaRecolocar = -1;
    }

    // Se llama con la pose base del abanico ya calculada (ancla = abajo del abanico, rot = su giro).
    private void PosarManosYCartas(AbanicoMano a, int sitio, GestosMus gestos, ref Vector3 ancla, ref Quaternion rot,
                                   float altoCarta, Vector3 haciaCentro, float w)
    {
        Vector3 haciaDerecha = a.ManoD != null && a.ManoI != null ? a.LibreD - a.LibreI : Vector3.Cross(Vector3.up, haciaCentro);
        haciaDerecha.y = 0f;
        haciaDerecha = haciaDerecha.sqrMagnitude > 0.0001f ? haciaDerecha.normalized : Vector3.right;

        // Se sujeta con la izquierda: el abanico se va un poco hacia ese lado.
        ancla -= haciaDerecha * (altoCarta * 0.25f);

        // Sin mirarlas, mas pegado al cuerpo y mas abajo (escondiendolas).
        ancla += -haciaCentro * (altoCarta * 0.15f * (1f - w)) - Vector3.up * (altoCarta * 0.12f * (1f - w));

        // Nunca pegado a la mesa: si no, la mano que sujeta queda a ras del tablero y el codo no tiene donde apoyarse
        // (el antebrazo tiene que subir desde la mesa hasta la mano). Los golpes en la mesa bajan desde aqui.
        // Con el agarre Tinko la muneca queda por debajo del abanico (unos 0,1 altos de carta mas 0,55 largos de mano).
        float suelo = CentroMesa().y + (a.HumanaI != null && ManoHumanaMus.manoTinko ? altoCarta * 0.1f + a.HumanaI.Largo * 0.55f + a.HumanaI.MedioGrueso * 1.2f : altoCarta * 0.35f);

        if (ancla.y < suelo)
            ancla.y = suelo;

        float apertura = Mathf.Lerp(aperturaCerrado, aperturaMirando, w);
        float t = a.Gesto != GestoCartas.Ninguno ? (Time.time - a.InicioGesto) / DuracionGesto(a.Gesto) : 1f;

        if (t >= 1f)
            a.Gesto = GestoCartas.Ninguno;

        float bajadaMesa = Mathf.Max(0f, ancla.y - (CentroMesa().y + altoCarta * 0.15f));
        float sacarCartas = 0f;

        switch (a.Gesto)
        {
            case GestoCartas.Golpe:
            case GestoCartas.Ordago:
            {
                // Se cierra, baja de golpe a la mesa y vuelve.
                bool fuerte = a.Gesto == GestoCartas.Ordago;
                float golpe = t < 0.35f ? Mathf.SmoothStep(0f, 1f, t / 0.35f) : Mathf.SmoothStep(1f, 0f, (t - 0.35f) / 0.65f);
                apertura = Mathf.Lerp(apertura, 1.5f, Mathf.Clamp01(t * 4f) * (1f - Mathf.Clamp01((t - 0.75f) * 4f)));
                ancla += -Vector3.up * (bajadaMesa * golpe * (fuerte ? 1f : 0.85f)) + haciaCentro * (altoCarta * 0.3f * golpe);
                rot *= Quaternion.Euler(-golpe * (fuerte ? 50f : 35f), 0f, 0f);

                if (!a.GolpeDado && t >= 0.35f)
                {
                    a.GolpeDado = true;
                    SonidosUIMus.Tocar(SonidosUIMus.Sonido.Madera, fuerte ? 0.8f : 1f);

                    if (fuerte)
                        EfectosMus.Polvo(ancla, altoCarta * 1.4f);
                }

                break;
            }
            case GestoCartas.Desgana:
            {
                float caida = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                ancla -= Vector3.up * (altoCarta * 0.35f * caida);
                rot *= Quaternion.Euler(28f * caida, 0f, 0f);
                apertura = Mathf.Lerp(apertura, aperturaCerrado, caida);
                break;
            }
            case GestoCartas.Descarte:
                sacarCartas = t;
                apertura = Mathf.Lerp(apertura, aperturaMirando, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
                break;
        }

        a.Raiz.transform.SetPositionAndRotation(ancla, rot);

        // Las cartas del abanico: apertura, las que ya han llegado al repartir y la que se recoloca o se tira.
        int llegadas = SitioConCartas(sitio) ? 4 : Mathf.Clamp(cartasLlegadas[sitio], 0, 4);
        int numeroEnMano = Mathf.Max(1, llegadas);
        RecolocarDeVezEnCuando(a, w);
        float recolocar = a.CartaRecolocar >= 0 ? Mathf.Sin(Mathf.Clamp01((Time.time - a.InicioRecolocar) / 1.3f) * Mathf.PI) : 0f;

        for (int c = 0; c < 4; c++)
        {
            Transform pivote = a.Pivotes[c];

            if (pivote == null)
                continue;

            // Las que hay se reparten el abanico (con 2 cartas, abiertas solo entre esas 2).
            float centroAbanico = (numeroEnMano - 1) * 0.5f;
            pivote.localRotation = Quaternion.Euler(0f, 0f, (centroAbanico - Mathf.Min(c, numeroEnMano - 1)) * apertura);

            float subir = c == a.CartaRecolocar ? recolocar * 0.32f : 0f;

            // Descarte: las de la derecha suben, salen y vuelven a entrar (las nuevas) al final.
            bool seTira = a.Gesto == GestoCartas.Descarte && c < a.Descartadas;

            if (seTira)
            {
                if (sacarCartas > 0.35f && !a.TiradaHecha[c])
                {
                    a.TiradaHecha[c] = true;
                    TirarCartaALaMesa(pivote, altoCarta, haciaCentro);
                }

                subir += Mathf.Clamp01((sacarCartas - 0.1f) / 0.25f) * 0.4f;
            }
            else
            {
                a.TiradaHecha[c] = false;
            }

            bool fuera = seTira && sacarCartas > 0.35f && sacarCartas < 0.8f;
            float vuelve = seTira && sacarCartas >= 0.8f ? Mathf.SmoothStep(0f, 1f, (sacarCartas - 0.8f) / 0.2f) : 1f;
            pivote.localPosition = new Vector3(0f, tamanoCartaEnMano.y * subir, -0.002f * c);
            pivote.localScale = Vector3.one * (fuera ? 0.0001f : vuelve);
            pivote.gameObject.SetActive(c < llegadas);
        }

        if (gestos == null || !manosConCartas || a.ManoI == null || a.ManoD == null)
            return;

        // Mano izquierda: abajo del abanico, con la manopla por el lado del reverso (la ven los demas, como los
        // dedos al sujetar un abanico de verdad) y el pulgar por tu lado.
        Vector3 arriba = rot * Vector3.up, detras = rot * Vector3.forward;
        Vector3 dedosI = (arriba * 0.9f - haciaDerecha * 0.35f).normalized;
        Vector3 agarre;

        if (a.HumanaI != null && ManoHumanaMus.manoTinko)
        {
            // Agarre de verdad: el borde de abajo de las cartas (unos 0,08 altos por debajo del ancla) apoya en lo alto
            // de la palma, en la base de los dedos; los dedos suben por el reverso y el pulgar se cierra por tu lado.
            // La mano va un pelin hacia los demas para que los dedos no atraviesen las cartas.
            float l = a.HumanaI.Largo;
            agarre = ancla - arriba * (altoCarta * 0.08f) - dedosI * (l * 0.22f) - detras * (l * 0.1f + altoCarta * 0.01f);
        }
        else
        {
            agarre = ancla + arriba * (altoCarta * 0.12f) - detras * SeparacionDeLasCartas(a.HumanaI, altoCarta);
        }

        gestos.ManoAlPunto(false, agarre, Quaternion.identity, 1f);
        AsegurarManosHumanas(a);

        // Dedos hacia arriba por detras de las cartas (un poco hacia fuera), palma hacia las cartas, pulgar
        // cruzando por delante para pisarlas.
        if (a.HumanaI != null)
        {
            a.HumanaI.Orientar(dedosI, -detras);
            a.HumanaI.Postura(0.12f, ManoHumanaMus.manoTinko ? 0.85f : 0.3f);   // Tinko: el pulgar cierra el agarre
        }

        // Mano derecha: apoyada en el borde derecho; recolocando, va arriba de la carta; descartando, la saca.
        Vector3 reposo = ancla + haciaDerecha * (altoCarta * 0.5f) + arriba * (altoCarta * 0.3f) - detras * SeparacionDeLasCartas(a.HumanaD, altoCarta);
        Vector3 objetivoD = reposo;

        if (a.Gesto == GestoCartas.Descarte)
        {
            Vector3 cartas = ancla + haciaDerecha * (altoCarta * 0.3f) + arriba * (altoCarta * 0.9f) + detras * (altoCarta * 0.05f);
            Vector3 mesa = Vector3.Lerp(ancla, CentroMesa(), 0.35f) + Vector3.up * (altoCarta * 0.3f);
            objetivoD = sacarCartas < 0.25f ? Vector3.Lerp(reposo, cartas, Mathf.SmoothStep(0f, 1f, sacarCartas / 0.25f))
                      : sacarCartas < 0.5f ? Vector3.Lerp(cartas, mesa, Mathf.SmoothStep(0f, 1f, (sacarCartas - 0.25f) / 0.25f))
                      : Vector3.Lerp(mesa, reposo, Mathf.SmoothStep(0f, 1f, (sacarCartas - 0.5f) / 0.5f));
        }
        else if (a.CartaRecolocar >= 0 && a.Pivotes[a.CartaRecolocar] != null)
        {
            Transform p = a.Pivotes[a.CartaRecolocar];
            Vector3 punta = p.position + p.up * (altoCarta * (0.85f + recolocar * 0.32f)) + detras * (altoCarta * 0.05f);
            objetivoD = Vector3.Lerp(reposo, punta, Mathf.Clamp01(recolocar * 2.5f));
        }

        gestos.ManoAlPunto(true, objetivoD, Quaternion.identity, 1f);

        if (a.HumanaD == null)
            return;

        if (a.Gesto == GestoCartas.Descarte)
        {
            // Coge las cartas (pinza), las lleva a la mesa y abre la mano al soltarlas.
            a.HumanaD.Orientar(sacarCartas < 0.25f ? -arriba : haciaCentro - Vector3.up * 0.5f, sacarCartas < 0.25f ? -detras : Vector3.up);
            a.HumanaD.Postura(sacarCartas < 0.5f ? 0.55f : 0.1f, sacarCartas < 0.5f ? 0.6f : 0.1f);
        }
        else if (a.Gesto == GestoCartas.Golpe || a.Gesto == GestoCartas.Ordago)
        {
            a.HumanaD.Orientar(arriba * 0.7f - haciaDerecha * 0.6f, -detras);
            a.HumanaD.Postura(0.85f, 0.7f);   // puno apretado
        }
        else if (a.CartaRecolocar >= 0)
        {
            // Pinza por arriba de la carta.
            a.HumanaD.Orientar(-arriba * 0.6f - detras * 0.4f, Vector3.up);
            a.HumanaD.Postura(0.5f, 0.55f);
        }
        else
        {
            // Apoyada en el borde del abanico, los dedos hacia el centro de las cartas.
            a.HumanaD.Orientar(arriba * 0.7f - haciaDerecha * 0.6f, -detras);
            a.HumanaD.Postura(0.12f, 0.2f);
        }
    }

    // CODOS EN LA MESA: cada brazo apoya el codo en el borde de la mesa, delante de su hombro y algo abierto
    // hacia fuera. Asi las manos ya no flotan delante de la barriga: el brazo baja a la mesa y el antebrazo sube
    // hasta las cartas (lo que hace ManoHumanaMus con el punto que se le da).
    private void ApoyarCodosEnLaMesa(AbanicoMano a)
    {
        if (!codosEnLaMesa || a == null || a.Modelo == null || !a.Modelo.activeInHierarchy)
            return;

        Vector3 centro = CentroMesa();
        float radio = RadioMesa() * 0.88f;
        Vector3 cuerpo = CuerpoDe(a.Modelo);
        ApoyarCodo(a.HumanaD, a.MangaD != null ? a.MangaD : a.ManoD, cuerpo, centro, radio);
        ApoyarCodo(a.HumanaI, a.MangaI != null ? a.MangaI : a.ManoI, cuerpo, centro, radio);
    }

    private void ApoyarCodo(ManoHumanaMus mano, Transform hombro, Vector3 cuerpo, Vector3 centro, float radio)
    {
        if (mano == null || hombro == null)
            return;

        Vector3 s = hombro.position;
        Vector3 frente = centro - cuerpo;
        frente.y = 0f;

        if (frente.sqrMagnitude < 1e-6f)
            return;

        frente.Normalize();

        // Desde el hombro, hacia delante, hasta el borde de la mesa (corte de una recta con el circulo).
        Vector3 o = s - centro;
        o.y = 0f;
        float b = Vector3.Dot(o, frente);
        float c = o.sqrMagnitude - radio * radio;
        float t = 0f;

        if (c > 0f)
        {
            float disc = b * b - c;

            if (disc < 0f)
                return;   // ese hombro no tiene la mesa delante

            t = -b - Mathf.Sqrt(disc);

            if (t < 0f)
                return;
        }

        Vector3 p = s + frente * t;

        // Los codos, algo abiertos hacia fuera (como en una timba), pero siempre encima de la mesa.
        Vector3 fuera = s - cuerpo;
        fuera.y = 0f;
        p += fuera * abrirCodos;
        Vector3 desdeCentro = p - centro;
        desdeCentro.y = 0f;

        if (desdeCentro.magnitude > radio)
            p = centro + desdeCentro.normalized * radio;

        p.y = centro.y;
        mano.ApoyarCodo(p);
    }

    // Las manos con dedos se ponen encima de las manoplas la primera vez.
    private void AsegurarManosHumanas(AbanicoMano a)
    {
        if (!manosConDedos)
            return;

        if (a.HumanaD == null && a.ManoD != null)
            a.HumanaD = ManoHumanaMus.Poner(a.ManoD, a.PulgarD, false, a.MangaD);

        if (a.HumanaI == null && a.ManoI != null)
            a.HumanaI = ManoHumanaMus.Poner(a.ManoI, a.PulgarI, true, a.MangaI);
    }

    // Sin cartas en la mano: las dos manos relajadas, mirando a la mesa con la palma hacia abajo.
    private void ManosLibres(AbanicoMano a)
    {
        if (a == null || a.Modelo == null || !manosConDedos)
            return;

        AsegurarManosHumanas(a);
        Vector3 haciaCentro = CentroMesa() - CuerpoDe(a.Modelo);
        haciaCentro.y = 0f;
        haciaCentro = haciaCentro.sqrMagnitude > 0.0001f ? haciaCentro.normalized : Vector3.forward;
        Vector3 lado = Vector3.Cross(Vector3.up, haciaCentro);

        if (a.HumanaD != null)
        {
            a.HumanaD.Orientar(haciaCentro - lado * 0.25f, Vector3.up);
            a.HumanaD.Postura(0.3f, 0.2f);
        }

        if (a.HumanaI != null)
        {
            a.HumanaI.Orientar(haciaCentro + lado * 0.25f, Vector3.up);
            a.HumanaI.Postura(0.3f, 0.2f);
        }
    }

    // Mirando las cartas, cada pocos segundos se saca un poco una y se vuelve a meter (como ordenando la mano).
    // Quitado (quedaba raro): si se vuelve a querer, marca recolocarCartas en el Inspector.
    [Tooltip("De vez en cuando sacan un poco una carta del abanico y la vuelven a meter.")]
    [SerializeField] private bool recolocarCartas = false;

    private void RecolocarDeVezEnCuando(AbanicoMano a, float w)
    {
        if (a.CartaRecolocar >= 0 && Time.time - a.InicioRecolocar > 1.3f)
            a.CartaRecolocar = -1;

        if (!recolocarCartas)
        {
            a.CartaRecolocar = -1;
            return;
        }

        if (a.ProximoRecolocar <= 0f)
            a.ProximoRecolocar = Time.time + Random.Range(2f, 6f);

        if (a.CartaRecolocar >= 0 || a.Gesto != GestoCartas.Ninguno || w < 0.9f || Time.time < a.ProximoRecolocar)
            return;

        a.CartaRecolocar = Random.Range(0, 4);
        a.InicioRecolocar = Time.time;
        a.ProximoRecolocar = Time.time + Random.Range(4f, 9f);
    }

    // Una copia de la carta sale volando boca abajo al monton de descartes del centro y desaparece al caer.
    private void TirarCartaALaMesa(Transform pivote, float altoCarta, Vector3 haciaCentro)
    {
        GameObject copia = Cartas3DMus.Crear("CartaTirada", null, altoCarta, null);

        if (copia == null)
            return;

        Vector3 desde = pivote.position + pivote.up * (altoCarta * 0.5f);
        Vector3 hasta = CentroMesa() + new Vector3(Random.Range(-0.04f, 0.04f), 0.003f, Random.Range(-0.04f, 0.04f));
        copia.transform.SetPositionAndRotation(desde, pivote.rotation);
        copia.AddComponent<CartaTiradaMus>().Lanzar(desde, pivote.rotation, hasta,
            Quaternion.LookRotation(Vector3.up, haciaCentro) * Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f)));
        SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta, 0.9f);
    }
}

// Carta tirada a la mesa: vuela en arco hasta el centro, se queda un momento y se va.
public class CartaTiradaMus : MonoBehaviour
{
    private Vector3 desde, hasta;
    private Quaternion rotDesde, rotHasta;
    private float inicio, escala;
    private const float Vuelo = 0.45f, Quieta = 1.2f;

    public void Lanzar(Vector3 a, Quaternion ra, Vector3 b, Quaternion rb)
    {
        desde = a;
        hasta = b;
        rotDesde = ra;
        rotHasta = rb;
        inicio = Time.time;
        escala = transform.localScale.y;
    }

    private void Update()
    {
        float t = (Time.time - inicio) / Vuelo;

        if (t <= 1f)
        {
            float e = 1f - (1f - t) * (1f - t);
            transform.SetPositionAndRotation(Vector3.Lerp(desde, hasta, e) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * Vector3.Distance(desde, hasta) * 0.25f),
                Quaternion.Slerp(rotDesde, rotHasta, e));
            return;
        }

        // Se hunde en la mesa poco a poco (se va con el monton).
        float s = 1f - Mathf.Clamp01((Time.time - inicio - Vuelo - Quieta) / 0.4f);

        if (s <= 0f)
            Destroy(gameObject);
        else if (s < 1f)
            transform.localScale = Vector3.one * (escala * s);
    }
}
