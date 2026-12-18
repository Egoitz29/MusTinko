using System.Collections.Generic;
using UnityEngine;

// Iconos de una sola tinta (blancos, se tiñen con Image.color) dibujados por código con formas:
// así no hace falta importar sprites y todos comparten el mismo grosor de trazo.
// Docs/ESTILO_UI.md, apartado 5 ("Icono").
public enum IconoMus { Naipe, Puerta, Txapela, Vasos, Copa, Farol, Percha, Micro, MicroTachado, Corona, Moneda, Naipes, OjoCerrado }

public static class IconosMus
{
    private const int Lado = 96;
    private const float Pixel = 2f / Lado;
    private const float Trazo = 0.075f; // medio grosor de las líneas

    private static readonly Dictionary<IconoMus, Sprite> cache = new();

    public static Sprite Sprite(IconoMus icono)
    {
        if (cache.TryGetValue(icono, out Sprite s) && s != null)
            return s;

        System.Func<Vector2, float> forma = icono switch
        {
            IconoMus.Naipe => Naipe,
            IconoMus.Puerta => Puerta,
            IconoMus.Txapela => Txapela,
            IconoMus.Vasos => Vasos,
            IconoMus.Copa => Copa,
            IconoMus.Farol => Farol,
            IconoMus.Micro => Micro,
            IconoMus.MicroTachado => MicroTachado,
            IconoMus.Corona => Corona,
            IconoMus.Moneda => Moneda,
            IconoMus.Naipes => Naipes,
            IconoMus.OjoCerrado => OjoCerrado,
            _ => Percha
        };

        // Distancia con signo (negativa dentro) a cobertura con borde suave de un píxel.
        s = ParticulasUIMus.Dibujar("Icono" + icono, (x, y) => Mathf.Clamp01(0.5f - forma(new Vector2(x, y)) / Pixel), Lado, Lado);
        cache[icono] = s;
        return s;
    }

    // ------------------------------------------------------------------ iconos

    // Inicio: un naipe algo girado con un oro en el centro.
    private static float Naipe(Vector2 p)
    {
        p = Rotar(p, -12f);
        float carta = Mathf.Abs(Caja(p, Vector2.zero, new Vector2(0.5f, 0.78f), 0.12f)) - Trazo;
        float oro = Circulo(p, Vector2.zero, 0.24f);
        float aro = Mathf.Abs(Circulo(p, Vector2.zero, 0.36f)) - Trazo * 0.5f;
        return Mathf.Min(carta, Mathf.Min(oro, aro));
    }

    // Salas: puerta de arco con tablas y pomo.
    private static float Puerta(Vector2 p)
    {
        float hoja = Mathf.Min(Caja(p, new Vector2(0f, -0.3f), new Vector2(0.55f, 0.55f), 0f), Circulo(p, new Vector2(0f, 0.25f), 0.55f));
        float tablas = Mathf.Min(Mathf.Abs(p.x + 0.18f), Mathf.Abs(p.x - 0.18f)) - Pixel * 1.5f;
        float pomo = Circulo(p, new Vector2(0.32f, -0.28f), 0.09f);
        float hueco = Mathf.Min(tablas, pomo);
        return Mathf.Max(hoja, -hueco);
    }

    // Perfil: txapela vista de lado, con su cinta y el rabillo de arriba.
    private static float Txapela(Vector2 p)
    {
        Vector2 q = new(p.x / 0.88f, (p.y - 0.05f) / 0.36f);
        float copa = (q.magnitude - 1f) * 0.36f;
        copa = Mathf.Max(copa, -(p.y + 0.12f)); // plana por debajo
        float cinta = Caja(p, new Vector2(0f, -0.26f), new Vector2(0.62f, 0.1f), 0.05f);
        float rabillo = Segmento(p, new Vector2(0f, 0.38f), new Vector2(0.08f, 0.6f)) - Trazo;
        return Mathf.Min(Mathf.Min(copa, cinta), rabillo);
    }

    // Amigos: dos vasos de sidra que brindan.
    private static float Vasos(Vector2 p)
    {
        return Mathf.Min(Vaso(Rotar(p - new Vector2(-0.4f, -0.08f), 14f)), Vaso(Rotar(p - new Vector2(0.4f, -0.08f), -14f)));
    }

    private static float Vaso(Vector2 p)
    {
        float cuerpo = Caja(p, Vector2.zero, new Vector2(0.26f, 0.56f), 0.06f);
        float borde = Mathf.Abs(cuerpo) - Trazo * 0.8f;
        float bebida = Mathf.Max(cuerpo, p.y - 0.12f);
        return Mathf.Min(borde, bebida);
    }

    // Clasificación: copa de campeón con asas y peana.
    private static float Copa(Vector2 p)
    {
        float cuenco = Mathf.Max(Circulo(p, new Vector2(0f, 0.72f), 0.58f), p.y - 0.72f);
        float asas = Mathf.Min(Mathf.Abs(Circulo(p, new Vector2(-0.56f, 0.48f), 0.2f)), Mathf.Abs(Circulo(p, new Vector2(0.56f, 0.48f), 0.2f))) - Trazo * 0.8f;
        float pie = Caja(p, new Vector2(0f, -0.18f), new Vector2(0.09f, 0.3f), 0f);
        float peana = Caja(p, new Vector2(0f, -0.6f), new Vector2(0.42f, 0.12f), 0.05f);
        return Mathf.Min(Mathf.Min(cuenco, asas), Mathf.Min(pie, peana));
    }

    // Misma WiFi: farol de taberna con su llama.
    private static float Farol(Vector2 p)
    {
        float asa = Mathf.Abs(Circulo(p, new Vector2(0f, 0.74f), 0.15f)) - Trazo * 0.7f;
        float tejado = Caja(p, new Vector2(0f, 0.5f), new Vector2(0.4f, 0.08f), 0.04f);
        float cristal = Mathf.Abs(Caja(p, new Vector2(0f, -0.02f), new Vector2(0.32f, 0.42f), 0.04f)) - Trazo;
        float llama = Mathf.Min(Circulo(p, new Vector2(0f, -0.12f), 0.15f), Segmento(p, new Vector2(0f, -0.1f), new Vector2(0f, 0.16f)) - 0.05f);
        float base_ = Caja(p, new Vector2(0f, -0.52f), new Vector2(0.42f, 0.08f), 0.04f);
        return Mathf.Min(Mathf.Min(asa, tejado), Mathf.Min(Mathf.Min(cristal, llama), base_));
    }

    // Taquilla: percha.
    private static float Percha(Vector2 p)
    {
        float gancho = Mathf.Abs(Circulo(p, new Vector2(0f, 0.5f), 0.18f)) - Trazo;
        gancho = Mathf.Max(gancho, -Mathf.Max(p.x, p.y - 0.5f)); // se abre por abajo a la izquierda
        float cuello = Segmento(p, new Vector2(0f, 0.32f), new Vector2(0f, 0.18f)) - Trazo;
        Vector2 a = new(0f, 0.18f), b = new(-0.86f, -0.42f), c = new(0.86f, -0.42f);
        float triangulo = Mathf.Min(Segmento(p, a, b), Mathf.Min(Segmento(p, a, c), Segmento(p, b, c))) - Trazo;
        return Mathf.Min(Mathf.Min(gancho, cuello), triangulo);
    }

    // Chat de voz: micrófono de pie (cápsula, horquilla y peana).
    private static float Micro(Vector2 p)
    {
        float capsula = Caja(p, new Vector2(0f, 0.3f), new Vector2(0.22f, 0.4f), 0.22f);
        float horquilla = Mathf.Max(Mathf.Abs(Circulo(p, new Vector2(0f, 0.14f), 0.42f)) - Trazo, p.y - 0.14f);
        float pie = Segmento(p, new Vector2(0f, -0.28f), new Vector2(0f, -0.58f)) - Trazo;
        float peana = Segmento(p, new Vector2(-0.26f, -0.62f), new Vector2(0.26f, -0.62f)) - Trazo;
        return Mathf.Min(Mathf.Min(capsula, horquilla), Mathf.Min(pie, peana));
    }

    // Micrófono cerrado: el mismo, cruzado por una raya con un hueco alrededor.
    private static float MicroTachado(Vector2 p)
    {
        float raya = Segmento(p, new Vector2(-0.66f, 0.74f), new Vector2(0.66f, -0.74f));
        return Mathf.Min(Mathf.Max(Micro(p), -(raya - Trazo * 2.6f)), raya - Trazo);
    }

    // ------------------------------------------------------------------ señas (chapas redondas del móvil)

    // Reyes: corona de tres puntas con bolitas y una banda con su joya.
    private static float Corona(Vector2 p)
    {
        float banda = Caja(p, new Vector2(0f, -0.42f), new Vector2(0.62f, 0.11f), 0.04f);
        float joya = Circulo(p, new Vector2(0f, -0.42f), 0.06f);
        float diente = Mathf.Abs(Mathf.Repeat(p.x / 0.6f + 1f, 1f) - 0.5f) * 2f; // 1 en las puntas, 0 entre ellas
        float arriba = 0.06f + 0.36f * diente;
        float cuerpo = Mathf.Max(Mathf.Max(Mathf.Abs(p.x) - 0.6f, -0.24f - p.y), (p.y - arriba) * 0.6f);
        float bolas = Mathf.Min(Circulo(p, new Vector2(-0.6f, 0.5f), 0.1f),
                      Mathf.Min(Circulo(p, new Vector2(0f, 0.52f), 0.1f), Circulo(p, new Vector2(0.6f, 0.5f), 0.1f)));
        return Mathf.Min(Mathf.Min(Mathf.Max(banda, -joya), cuerpo), bolas);
    }

    // Ases: el oro de la baraja (moneda con un aro hueco y el centro lleno).
    private static float Moneda(Vector2 p)
    {
        float disco = Circulo(p, Vector2.zero, 0.68f);
        float aro = Mathf.Abs(Circulo(p, Vector2.zero, 0.48f)) - Trazo * 0.55f;
        float hueco = Mathf.Min(aro, Mathf.Max(Circulo(p, Vector2.zero, 0.42f), -Circulo(p, Vector2.zero, 0.3f)));
        return Mathf.Max(disco, -hueco);
    }

    // Duples: dos naipes abiertos, el de delante tapa al de detrás.
    private static float Naipes(Vector2 p)
    {
        Vector2 atras = Rotar(p + new Vector2(0.24f, 0.02f), 14f);
        Vector2 delante = Rotar(p - new Vector2(0.22f, 0f), -12f);
        float a = Caja(atras, Vector2.zero, new Vector2(0.36f, 0.56f), 0.08f);
        float d = Caja(delante, Vector2.zero, new Vector2(0.36f, 0.56f), 0.08f);
        float tapa = -(d - Trazo * 1.8f);
        float bordeAtras = Mathf.Max(Mathf.Abs(a) - Trazo, tapa);
        float puntoAtras = Mathf.Max(Circulo(atras, Vector2.zero, 0.15f), tapa);
        float bordeDelante = Mathf.Abs(d) - Trazo;
        float puntoDelante = Circulo(delante, Vector2.zero, 0.15f);
        return Mathf.Min(Mathf.Min(bordeAtras, puntoAtras), Mathf.Min(bordeDelante, puntoDelante));
    }

    // Ciego: un ojo cerrado con sus pestañas.
    private static float OjoCerrado(Vector2 p)
    {
        Vector2 c = new(0f, 0.3f);
        const float r = 0.66f;
        float arco = Mathf.Max(Mathf.Abs(Circulo(p, c, r)) - Trazo, p.y);
        float pestanas = 9f;

        foreach (float g in new[] { -140f, -115f, -90f, -65f, -40f })
        {
            Vector2 dir = new(Mathf.Cos(g * Mathf.Deg2Rad), Mathf.Sin(g * Mathf.Deg2Rad));
            pestanas = Mathf.Min(pestanas, Segmento(p, c + dir * r, c + dir * (r * 1.38f)) - Trazo * 0.8f);
        }

        return Mathf.Min(arco, pestanas);
    }

    // El cuerpo de una chapa: un disco en grises (más claro arriba, con bisel y un brillo) que se tiñe
    // con Image.color. El borde oscuro va aparte, en Contorno, para que no se ensucie con el tinte.
    private static Sprite chapa;

    public static Sprite Chapa()
    {
        if (chapa != null)
            return chapa;

        const int lado = 192;
        const float pixel = 2f / lado;
        Texture2D tex = new(lado, lado, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Chapa" };
        Color[] px = new Color[lado * lado];

        for (int j = 0; j < lado; j++)
            for (int i = 0; i < lado; i++)
            {
                float x = (i + 0.5f) / lado * 2f - 1f, y = (j + 0.5f) / lado * 2f - 1f;
                float r = Mathf.Sqrt(x * x + y * y);
                float alfa = Mathf.Clamp01(0.5f - (r - 0.98f) / pixel);
                float dentro = Mathf.Clamp01(0.5f - (r - 0.84f) / pixel);
                float bisel = 0.84f + 0.16f * (r > 0.0001f ? y / r : 0f);
                float cuerpo = 0.70f + 0.09f * (y + 1f);
                float brillo = Mathf.Pow(Mathf.Clamp01(1f - new Vector2(x / 0.52f, (y - 0.42f) / 0.24f).magnitude), 0.8f) * 0.14f;
                float gris = Mathf.Clamp01(Mathf.Lerp(bisel, cuerpo + brillo, dentro));
                px[j * lado + i] = new Color(gris, gris, gris, alfa);
            }

        tex.SetPixels(px);
        tex.Apply();
        chapa = UnityEngine.Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 100f);
        chapa.name = "Chapa";
        return chapa;
    }

    // ------------------------------------------------------------------ formas (distancia con signo)

    private static float Circulo(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

    private static float Caja(Vector2 p, Vector2 c, Vector2 medio, float radio)
    {
        Vector2 d = new(Mathf.Abs(p.x - c.x) - medio.x + radio, Mathf.Abs(p.y - c.y) - medio.y + radio);
        return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - radio;
    }

    private static float Segmento(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }

    private static Vector2 Rotar(Vector2 p, float grados)
    {
        float r = grados * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
    }
}
