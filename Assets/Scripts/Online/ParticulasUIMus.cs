using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// PARTÍCULAS DE INTERFAZ: chispas, destellos, polvo y confeti que se ven ENCIMA de los menús.
// El Canvas de la interfaz es "Screen Space Overlay" y ahí no se pinta un ParticleSystem, así que cada
// partícula es una Image de una piscina (se reutilizan, nada se crea ni se destruye al jugar) que mueve
// un solo Update. Van en una capa propia con su Canvas por encima de todo y no bloquean los toques.
//  - Los tamaños y velocidades van en las unidades del elemento de origen (en el menú, las del marco de 1880×1000).
//  - Todo con Time.unscaledDeltaTime (el menú funciona aunque el juego esté en pausa).
//  - Con "Reducir movimiento" no vuela nada: salen menos y se funden en su sitio.
// Uso: ParticulasUIMus.Chispas(boton); ParticulasUIMus.Confeti(sello, 50);
public class ParticulasUIMus : MonoBehaviour
{
    private const int Maximo = 160;
    private const int OrdenEncima = 500;

    private static ParticulasUIMus capa;
    private static Sprite spriteEstrella, spriteSuave;

    private RectTransform rt;
    private readonly List<Particula> vivas = new();
    private readonly Stack<Image> libres = new();
    private int creadas;

    private sealed class Particula
    {
        public Image Img;
        public Vector2 Pos, Vel;
        public float Edad, Vida;
        public float Tam0, Tam1;
        public float Giro, VelGiro;
        public float Gravedad, Frenado;
        public float Alfa;
        public float EntraHasta;    // fracción de la vida en la que llega a su alfa (0 = ya sale entero)
        public bool Volteo;         // confeti: se aplana y se abre como un papel que da vueltas
        public float FaseVolteo;
        public Color Color;
    }

    // Colores de la taberna: oro de los premios, crema del polvo y las cuatro pintas para el confeti.
    private static readonly Color OroClaro = new(1f, 0.93f, 0.7f);
    private static readonly Color[] ColoresConfeti =
        { PaletaMus.Oros, PaletaMus.Copas, PaletaMus.Espadas, PaletaMus.Bastos, PaletaMus.Crema };

    private static bool SinMovimiento => VibracionMus.ReducirMovimiento;

    // ------------------------------------------------------------------ efectos

    // Chispas de oro que saltan hacia arriba y caen (reclamar, comprar, ganar).
    public static void Chispas(RectTransform origen, int cantidad = 14, float tamano = 26f)
    {
        ParticulasUIMus c = Capa(origen, out Vector2 centro, out Vector2 medio, out float k);
        if (c == null) return;

        for (int i = 0; i < Cantidad(cantidad); i++)
        {
            float ang = Random.Range(25f, 155f) * Mathf.Deg2Rad;
            float vel = Random.Range(260f, 620f);
            Vector2 sale = centro + new Vector2(Random.Range(-medio.x, medio.x) * 0.5f, Random.Range(-medio.y, medio.y) * 0.3f);
            c.Lanzar(spriteEstrella, sale, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * vel, k,
                vida: Random.Range(0.6f, 1f), tam0: tamano * Random.Range(0.7f, 1.3f), tam1: tamano * 0.3f,
                color: Color.Lerp(PaletaMus.Oro, OroClaro, Random.value), gravedad: -1100f, frenado: 1.2f,
                velGiro: Random.Range(-360f, 360f));
        }
    }

    // Monedas que salen de "origen" y vuelan en arco hasta "destino" (el contador), una tras otra.
    // alLlegar(i) se llama al llegar cada una (i = 0..cuantas-1), aunque no haya sitio para pintarla o
    // con "Reducir movimiento" (entonces no vuela nada y llegan todas seguidas): el contador siempre cuadra.
    public static void Monedas(RectTransform origen, RectTransform destino, Sprite moneda, int cuantas,
        System.Action<int> alLlegar, float tamano = 56f)
    {
        ParticulasUIMus c = Capa(origen, out Vector2 desde, out Vector2 medio, out float k);

        if (c == null || destino == null || !c.isActiveAndEnabled)
        {
            for (int i = 0; i < cuantas; i++) alLlegar?.Invoke(i);
            return;
        }

        Vector3[] esquinas = new Vector3[4];
        destino.GetWorldCorners(esquinas);
        Vector2 hasta = ((Vector2)c.rt.InverseTransformPoint(esquinas[0]) + (Vector2)c.rt.InverseTransformPoint(esquinas[2])) * 0.5f;

        for (int i = 0; i < cuantas; i++)
            c.StartCoroutine(c.Volar(moneda, desde, medio, hasta, k, tamano, i, alLlegar));
    }

    private System.Collections.IEnumerator Volar(Sprite moneda, Vector2 desde, Vector2 medio, Vector2 hasta, float k, float tamano,
        int i, System.Action<int> alLlegar)
    {
        const float Hueco = 0.06f, Vuelo = 0.55f;

        if (SinMovimiento)
        {
            yield return new WaitForSecondsRealtime(i * Hueco * 0.5f);
            alLlegar?.Invoke(i);
            yield break;
        }

        for (float espera = i * Hueco; espera > 0f; espera -= Time.unscaledDeltaTime)
            yield return null;

        Image img = Sacar();
        Vector2 sale = desde + new Vector2(Random.Range(-medio.x, medio.x) * 0.6f, Random.Range(-medio.y, medio.y) * 0.4f);
        // Arco: el punto de control va por encima del camino y un poco hacia un lado, distinto en cada moneda.
        Vector2 control = (sale + hasta) * 0.5f + new Vector2(Random.Range(-160f, 160f), Random.Range(220f, 380f)) * k;
        float tam = tamano * k * Random.Range(0.85f, 1.1f);

        if (img != null)
        {
            img.sprite = moneda;
            img.color = Color.white;
        }

        for (float t = 0f; t < Vuelo; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            if (img != null)
            {
                float u = t / Vuelo;
                float e = u * u * (3f - 2f * u);   // sale despacio, acelera y frena al llegar
                Vector2 p = Vector2.Lerp(Vector2.Lerp(sale, control, e), Vector2.Lerp(control, hasta, e), e);
                RectTransform r = img.rectTransform;
                r.anchoredPosition = p;
                r.sizeDelta = Vector2.one * Mathf.Lerp(tam, tam * 0.7f, e);
                // Gira sobre sí misma como una moneda lanzada al aire.
                r.localScale = new Vector3(Mathf.Max(0.2f, Mathf.Abs(Mathf.Cos(u * Mathf.PI * 3f))), 1f, 1f);
                r.localEulerAngles = Vector3.zero;
            }

            yield return null;
        }

        if (img != null)
        {
            img.gameObject.SetActive(false);
            img.rectTransform.localScale = Vector3.one;
            libres.Push(img);
        }

        alLlegar?.Invoke(i);
    }

    // Destellos de estrella que aparecen sobre el elemento, giran un poco y se apagan (algo nuevo, algo valioso).
    public static void Destellos(RectTransform origen, int cantidad = 3, float tamano = 46f)
    {
        ParticulasUIMus c = Capa(origen, out Vector2 centro, out Vector2 medio, out float k);
        if (c == null) return;

        for (int i = 0; i < Mathf.Max(1, cantidad); i++)
        {
            Vector2 donde = centro + new Vector2(Random.Range(-medio.x, medio.x), Random.Range(-medio.y, medio.y)) * 0.9f;
            Particula p = c.Lanzar(spriteEstrella, donde, Vector2.zero, k,
                vida: Random.Range(0.45f, 0.7f), tam0: 0f, tam1: 0f, color: OroClaro, gravedad: 0f, frenado: 0f,
                velGiro: 120f, entra: 0f, alfa: 1f, retraso: i * 0.12f);

            // Crece y se apaga (la curva la hace Actualizar con Tam0 = 0 y este pico).
            if (p != null)
                p.Tam1 = -tamano * k * Random.Range(0.8f, 1.2f);
        }
    }

    // Nubecilla de polvo de madera a lo largo del borde de abajo (algo que cae o golpea la mesa).
    public static void Polvo(RectTransform origen, int cantidad = 12, float tamano = 70f)
    {
        ParticulasUIMus c = Capa(origen, out Vector2 centro, out Vector2 medio, out float k);
        if (c == null) return;

        for (int i = 0; i < Cantidad(cantidad); i++)
        {
            float lado = Random.Range(-1f, 1f);
            Vector2 sale = centro + new Vector2(lado * medio.x, -medio.y);
            Vector2 vel = new Vector2(lado * Random.Range(60f, 200f), Random.Range(10f, 90f));
            c.Lanzar(spriteSuave, sale, vel, k,
                vida: Random.Range(0.7f, 1.1f), tam0: tamano * Random.Range(0.4f, 0.7f), tam1: tamano * Random.Range(1f, 1.5f),
                color: PaletaMus.CremaApagada, gravedad: 20f, frenado: 2.5f, velGiro: 0f, entra: 0.15f, alfa: 0.45f);
        }
    }

    // Confeti de papel en los colores de las pintas (premio gordo, fin de partida ganada).
    public static void Confeti(RectTransform origen, int cantidad = 40, float tamano = 22f)
    {
        ParticulasUIMus c = Capa(origen, out Vector2 centro, out Vector2 medio, out float k);
        if (c == null) return;

        for (int i = 0; i < Cantidad(cantidad); i++)
        {
            float ang = Random.Range(50f, 130f) * Mathf.Deg2Rad;
            float vel = Random.Range(500f, 1000f);
            Vector2 sale = centro + new Vector2(Random.Range(-medio.x, medio.x) * 0.6f, 0f);
            Particula p = c.Lanzar(null, sale, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * vel, k,
                vida: Random.Range(1.4f, 2.2f), tam0: tamano * Random.Range(0.8f, 1.2f), tam1: tamano,
                color: ColoresConfeti[Random.Range(0, ColoresConfeti.Length)], gravedad: -900f, frenado: 1.8f,
                velGiro: Random.Range(-540f, 540f));

            if (p != null)
            {
                p.Volteo = true;
                p.FaseVolteo = Random.Range(0f, Mathf.PI * 2f);
            }
        }
    }

    // Quita todo lo que esté en el aire (al cambiar de escena o cerrar un panel).
    public static void Limpiar()
    {
        if (capa == null)
            return;

        for (int i = capa.vivas.Count - 1; i >= 0; i--)
            capa.Devolver(i);
    }

    // ------------------------------------------------------------------ motor

    private static int Cantidad(int n) => SinMovimiento ? Mathf.Max(1, n / 3) : n;

    // La capa de partículas del Canvas de "origen" (se crea la primera vez) y dónde está "origen" dentro de ella.
    private static ParticulasUIMus Capa(RectTransform origen, out Vector2 centro, out Vector2 medio, out float escala)
    {
        centro = medio = Vector2.zero;
        escala = 1f;

        if (origen == null || !origen.gameObject.activeInHierarchy)
            return null;

        Canvas lienzo = origen.GetComponentInParent<Canvas>();
        if (lienzo == null)
            return null;

        lienzo = lienzo.rootCanvas;

        if (capa == null || capa.transform.parent != lienzo.transform)
            capa = Crear(lienzo);

        // Centro y medio tamaño del origen, en unidades de la capa.
        Vector3[] esquinas = new Vector3[4];
        origen.GetWorldCorners(esquinas);
        Vector2 a = capa.rt.InverseTransformPoint(esquinas[0]);
        Vector2 b = capa.rt.InverseTransformPoint(esquinas[2]);
        centro = (a + b) * 0.5f;
        medio = (b - a) * 0.5f;

        // Una unidad del origen (p. ej. del marco del menú) cuántas son de la capa.
        escala = origen.lossyScale.x / Mathf.Max(1e-6f, capa.rt.lossyScale.x);
        return capa;
    }

    private static ParticulasUIMus Crear(Canvas lienzo)
    {
        GameObject go = new("ParticulasUI", typeof(RectTransform), typeof(Canvas));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(lienzo.transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        r.pivot = new Vector2(0.5f, 0.5f);

        // Su propio Canvas por encima de todo lo demás (también de los paneles que se creen después).
        Canvas c = go.GetComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = lienzo.sortingOrder + OrdenEncima;

        ParticulasUIMus p = go.AddComponent<ParticulasUIMus>();
        p.rt = r;
        CrearSprites();
        return p;
    }

    private Particula Lanzar(Sprite sprite, Vector2 pos, Vector2 vel, float k, float vida, float tam0, float tam1, Color color,
        float gravedad, float frenado, float velGiro, float entra = 0.08f, float alfa = 1f, float retraso = 0f)
    {
        Image img = Sacar();
        if (img == null)
            return null;

        if (SinMovimiento)
        {
            vel = Vector2.zero;
            gravedad = 0f;
            velGiro = 0f;
            entra = 0.25f;
        }

        img.sprite = sprite;
        img.color = new Color(color.r, color.g, color.b, 0f);
        img.rectTransform.anchoredPosition = pos;

        Particula p = new()
        {
            Img = img, Pos = pos, Vel = vel * k, Vida = vida, Edad = -retraso,
            Tam0 = tam0 * k, Tam1 = tam1 * k, Giro = Random.Range(0f, 360f), VelGiro = velGiro,
            Gravedad = gravedad * k, Frenado = frenado, Alfa = alfa, EntraHasta = entra, Color = color
        };

        vivas.Add(p);
        Poner(p, 0f);
        return p;
    }

    private void Update()
    {
        if (vivas.Count == 0)
            return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        for (int i = vivas.Count - 1; i >= 0; i--)
        {
            Particula p = vivas[i];
            p.Edad += dt;

            if (p.Edad < 0f)
                continue;

            if (p.Edad >= p.Vida)
            {
                Devolver(i);
                continue;
            }

            p.Vel.y += p.Gravedad * dt;
            p.Vel *= 1f / (1f + p.Frenado * dt);
            p.Pos += p.Vel * dt;
            p.Giro += p.VelGiro * dt;
            Poner(p, p.Edad / p.Vida);
        }
    }

    private static void Poner(Particula p, float t)
    {
        // Tamaño: de Tam0 a Tam1; si Tam1 es negativo, crece hasta |Tam1| a mitad de vida y vuelve a 0 (destellos).
        float tam = p.Tam1 < 0f ? -p.Tam1 * Mathf.Sin(t * Mathf.PI) : Mathf.Lerp(p.Tam0, p.Tam1, t);

        // Transparencia: entra rápido y se apaga en el último 40 %.
        float a = p.EntraHasta > 0f ? Mathf.Clamp01(t / p.EntraHasta) : 1f;
        a *= Mathf.Clamp01((1f - t) / 0.4f);

        RectTransform r = p.Img.rectTransform;
        r.anchoredPosition = p.Pos;
        r.localEulerAngles = new Vector3(0f, 0f, p.Giro);

        if (p.Volteo)
        {
            // Un rectángulo de papel que se va abriendo y cerrando al caer.
            float abre = Mathf.Abs(Mathf.Sin(p.FaseVolteo + t * 14f));
            r.sizeDelta = new Vector2(tam * 0.55f, tam);
            r.localScale = new Vector3(Mathf.Max(0.15f, abre), 1f, 1f);
        }
        else
        {
            r.sizeDelta = new Vector2(tam, tam);
            r.localScale = Vector3.one;
        }

        p.Img.color = new Color(p.Color.r, p.Color.g, p.Color.b, a * p.Alfa);
    }

    private Image Sacar()
    {
        while (libres.Count > 0)
        {
            Image libre = libres.Pop();

            if (libre != null)
            {
                libre.gameObject.SetActive(true);
                libre.rectTransform.SetAsLastSibling();
                return libre;
            }
        }

        if (creadas >= Maximo)
            return null;   // si hay demasiadas en el aire, esta no sale (nunca se cuelga el móvil por un premio)

        creadas++;
        GameObject go = new("Particula", typeof(RectTransform), typeof(Image));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(rt, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    private void Devolver(int i)
    {
        Image img = vivas[i].Img;
        vivas.RemoveAt(i);

        if (img == null)
            return;

        img.gameObject.SetActive(false);
        libres.Push(img);
    }

    private void OnDestroy()
    {
        if (capa == this)
            capa = null;
    }

    // ------------------------------------------------------------------ dibujos

    private static void CrearSprites()
    {
        // Estrella de cuatro puntas con el centro brillante (como los destellos de la taquilla).
        if (spriteEstrella == null) spriteEstrella = Dibujar("EstrellaUI", (dx, dy) =>
        {
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float rayo = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(dx) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dy)),
                                   Mathf.Clamp01(1f - Mathf.Abs(dy) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dx)));
            float nucleo = Mathf.Clamp01(1f - r * 3f);
            return Mathf.Clamp01(rayo * rayo + nucleo * nucleo);
        });

        // Bola suave (polvo, humo).
        if (spriteSuave == null) spriteSuave = Dibujar("SuaveUI", (dx, dy) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            return a * a * (3f - 2f * a);
        });
    }

    // Sprite blanco con la transparencia que diga "alfa" (dx y dy van de -1 a 1 desde el centro). Lo usa también FondoTabernaMus.
    public static Sprite Dibujar(string nombre, System.Func<float, float, float> alfa, int ancho = 64, int alto = 64)
    {
        Texture2D tex = new(ancho, alto, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = nombre };
        Color[] px = new Color[ancho * alto];

        for (int y = 0; y < alto; y++)
            for (int x = 0; x < ancho; x++)
                px[y * ancho + x] = new Color(1f, 1f, 1f, alfa((x + 0.5f) / ancho * 2f - 1f, (y + 0.5f) / alto * 2f - 1f));

        tex.SetPixels(px);
        tex.Apply();
        Sprite s = Sprite.Create(tex, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f), 100f);
        s.name = nombre;
        return s;
    }
}
