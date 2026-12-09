using System.Collections.Generic;
using UnityEngine;

// TUS MANOS (primera persona): al mirar abajo a tus cartas, las ves sujetas por tus manos.
//  - Cada mano sujeta su mitad de las cartas por abajo: la palma hacia ti por detras de las cartas,
//    los dedos escondidos detras y el pulgar pisandolas por delante.
//  - De cada muneca sale el brazo hacia abajo, hacia ti, fuera de la vista.
// Llevan el color de las manoplas y de las mangas de tu personaje.
public partial class VistaMesaOnlineMus
{
    [Header("Tus manos (primera persona)")]
    [Tooltip("Ver tus manos sujetando tus cartas al mirarlas.")]
    [SerializeField] private bool verTusManos = true;
    [Tooltip("Largo de tus manos comparado con el alto de una de tus cartas.")]
    [UnityEngine.Range(0.6f, 2f)][SerializeField] private float largoTusManos = 1.05f;

    // Las manos van detras de las cartas y por debajo: de ellas solo asoman el pulgar y la base de la mano
    // (con los dedos estirados y un poco abiertos hacia fuera, que asomen por los lados; si se cierran se
    // doblan hacia ti y atraviesan las cartas). El pulgar, poco cerrado, queda pegado encima de la carta.
    private const float AbajoTusManos = 0.08f, DetrasTusManos = 0.09f;

    private ManoHumanaMus tuManoD, tuManoI;
    private readonly List<Transform> tusCartasVisibles = new();
    private readonly List<Transform> tusCartasVista = new();   // lo que se ve de cada una (la carta nueva, que se anima al abrirse)

    private void ActualizarTusManos()
    {
        if (!verTusManos || !manosConDedos || manoJugador == null)
            return;

        Camera cam = camaraJugador != null ? camaraJugador : Camera.main;
        tusCartasVisibles.Clear();
        tusCartasVista.Clear();

        if (cam != null && PrimeraPersona)
        {
            int i = 0;

            foreach (Transform t in CartasDeTuMano())
            {
                // Con las cartas nuevas de Blender, las que se ven son esas (las de la escena van escondidas).
                GameObject nueva = manoPropiaPreparada && cartasNuevasMano != null && i < cartasNuevasMano.Length ? cartasNuevasMano[i] : null;
                i++;

                // La carta se ve si se ve cualquier trozo (el dibujo va en piezas hijas).
                if (t.gameObject.activeInHierarchy && AlgoSeVe(nueva != null ? nueva.transform : t))
                {
                    tusCartasVisibles.Add(t);
                    tusCartasVista.Add(nueva != null ? nueva.transform : t);
                }
            }
        }

        if (tusCartasVisibles.Count == 0)
        {
            if (poseManos != null) poseManos.Esconder();
            if (tuManoD != null) tuManoD.Esconder();
            if (tuManoI != null) tuManoI.Esconder();
            return;
        }

        // Como es el abanico: de donde salen las cartas (abajo), hacia donde suben, y hacia donde quedas tu.
        Vector3 abajo = Vector3.zero, arriba = Vector3.zero, haciaTi = Vector3.zero;
        float alto = 0f;
        float izquierdaX = float.MaxValue, derechaX = float.MinValue;
        Vector3 derecha = cam.transform.right;

        // "Arriba" es hacia donde va la parte de arriba de tus cartas EN TU PANTALLA. El eje Y de cada carta puede ir
        // al reves (depende de como este montada en la escena): si apunta hacia ti, la pose sale dada la vuelta.
        Vector3 arribaCartas = Vector3.zero;

        foreach (Transform c in tusCartasVista)
            arribaCartas += c.up;

        float signoArriba = Vector3.Dot(arribaCartas, cam.transform.up) >= 0f ? 1f : -1f;

        for (int k = 0; k < tusCartasVisibles.Count; k++)
        {
            Vector3 tam = TamanoCarta(tusCartasVisibles[k]);
            Transform c = tusCartasVista[k];   // el tamaño es el de tu carta; el sitio, el de la que se ve
            Vector3 arribaCarta = c.up * signoArriba;
            alto += tam.y;
            abajo += c.position - arribaCarta * (tam.y * 0.5f);
            arriba += arribaCarta;
            Vector3 n = c.forward;
            haciaTi += Vector3.Dot(n, cam.transform.position - c.position) >= 0f ? n : -n;
            float x = Vector3.Dot(c.position, derecha);
            izquierdaX = Mathf.Min(izquierdaX, x - tam.x * 0.5f);
            derechaX = Mathf.Max(derechaX, x + tam.x * 0.5f);
        }

        int cuantas = tusCartasVisibles.Count;
        abajo /= cuantas;
        alto /= cuantas;
        arriba = arriba.normalized;
        haciaTi = Vector3.ProjectOnPlane(haciaTi, arriba).normalized;
        derecha = Vector3.Cross(arriba, haciaTi).normalized;   // con "arriba" y "hacia ti", la derecha de tu vista

        if (Vector3.Dot(derecha, cam.transform.right) < 0f)
            derecha = -derecha;

        float anchoAbanico = Mathf.Max(alto * 0.6f, derechaX - izquierdaX);
        GuardarAbanicoParaBlender(cam, abajo, derecha, arriba, haciaTi, alto);

        // Con la pose hecha en Blender (Docs/MANOS_BLENDER.md) se usa esa y no se doblan dedos por código.
        if (AsegurarPoseManos())
        {
            poseManos.Colocar(abajo, derecha, arriba, haciaTi, alto, cam.transform);
            if (tuManoD != null) tuManoD.Esconder();
            if (tuManoI != null) tuManoI.Esconder();
            return;
        }

        AsegurarTusManos(alto * largoTusManos);

        Transform refe = manoJugador;
        Vector3 L(Vector3 mundo) => refe.InverseTransformPoint(mundo);
        Vector3 D(Vector3 mundo) => refe.InverseTransformDirection(mundo);

        // Los hombros: por debajo de la camara, un poco a cada lado y hacia ti (fuera de la vista).
        Vector3 bajoCamara = cam.transform.position - Vector3.up * (alto * 1.6f);

        if (tuManoI != null)
        {
            Vector3 pos = abajo - derecha * (anchoAbanico * 0.28f) - arriba * (alto * AbajoTusManos) - haciaTi * (alto * DetrasTusManos);
            Vector3 hombro = bajoCamara - derecha * (alto * 1.3f) + (pos - bajoCamara) * 0.15f;
            tuManoI.Colocar(refe, L(pos), D(arriba * 0.85f - derecha * 0.35f), D(-haciaTi), L(hombro));
            tuManoI.Postura(0f, 0.35f);
        }

        if (tuManoD != null)
        {
            Vector3 pos = abajo + derecha * (anchoAbanico * 0.28f) - arriba * (alto * AbajoTusManos) - haciaTi * (alto * DetrasTusManos);
            Vector3 hombro = bajoCamara + derecha * (alto * 1.3f) + (pos - bajoCamara) * 0.15f;
            tuManoD.Colocar(refe, L(pos), D(arriba * 0.85f + derecha * 0.35f), D(-haciaTi), L(hombro));
            tuManoD.Postura(0f, 0.35f);
        }
    }

    private void AsegurarTusManos(float largo)
    {
        if (tuManoD != null && tuManoI != null)
            return;

        // El color, de las manoplas y las mangas de tu personaje (aunque no se vea en primera persona).
        AbanicoMano tuyo = abanicos[SillaCamara];
        Renderer manoplaD = tuyo != null && tuyo.ManoD != null ? tuyo.ManoD.GetComponent<Renderer>() : null;
        Renderer manoplaI = tuyo != null && tuyo.ManoI != null ? tuyo.ManoI.GetComponent<Renderer>() : null;
        Renderer mangaD = tuyo != null && tuyo.MangaD != null ? tuyo.MangaD.GetComponent<Renderer>() : null;
        Renderer mangaI = tuyo != null && tuyo.MangaI != null ? tuyo.MangaI.GetComponent<Renderer>() : null;

        if (tuManoD == null)
            tuManoD = ManoHumanaMus.CrearSuelta("TuManoDerecha", largo, false, manoplaD, mangaD);

        if (tuManoI == null)
            tuManoI = ManoHumanaMus.CrearSuelta("TuManoIzquierda", largo, true, manoplaI ?? manoplaD, mangaI ?? mangaD);
    }

    // Tus cartas de la escena (las que se tocan para descartar).
    private IEnumerable<Transform> CartasDeTuMano()
    {
        if (cartasDeTuEscena != null)
        {
            foreach (Transform t in cartasDeTuEscena)
                if (t != null)
                    yield return t;

            yield break;
        }

        foreach (Transform t in manoJugador)
            if (t.GetComponent<Collider>() != null)
                yield return t;
    }

    private static readonly List<Renderer> piezasCarta = new();

    private static bool AlgoSeVe(Transform t)
    {
        t.GetComponentsInChildren(piezasCarta);   // lista reutilizada: sin basura en memoria cada fotograma

        foreach (Renderer r in piezasCarta)
            if (r.enabled && !(r is ParticleSystemRenderer))
                return true;

        return false;
    }

    // Ancho, alto y grosor de una carta en el mundo (son cubos escalados).
    private static Vector3 TamanoCarta(Transform carta)
    {
        MeshFilter mf = carta.GetComponent<MeshFilter>();
        Vector3 malla = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.one;
        return Vector3.Scale(malla, carta.lossyScale);
    }
}
