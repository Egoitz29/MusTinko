using UnityEngine;

// La paleta de la taberna: los colores de Docs/ESTILO_UI.md (apartado 2) en un solo sitio.
// Cualquier pantalla, menú o panel coge sus colores de aquí; si hace falta uno nuevo, primero se añade a la guía.
public static class PaletaMus
{
    // Fondos y materiales.
    public static readonly Color FondoMenus = Hex(0x170F0A);
    public static readonly Color Madera = Hex(0x7A4A28);
    public static readonly Color MaderaOscura = Hex(0x3F2615);
    public static readonly Color Pergamino = Hex(0xEFE6CF);

    // Texto.
    public static readonly Color Crema = Hex(0xFFF2D6);
    public static readonly Color CremaApagada = Hex(0xD9C4A1);
    public static readonly Color Tinta = Hex(0x382414);
    public static readonly Color TintaSuave = Hex(0x594533);
    public static readonly Color Oro = Hex(0xFFCC4D);
    public static readonly Color Contorno = Hex(0x1E120A);

    // Estados.
    public static readonly Color Verde = Hex(0x2E8540);
    public static readonly Color RojoOscuro = Hex(0xB33B30);
    public static readonly Color Aviso = Hex(0xFFB080);        // errores y avisos escritos sobre madera (el rojo oscuro no se lee ahí)

    // Las dos parejas (como las sillas de la sala): azul = sillas de abajo y arriba, roja = las de los lados.
    // La version clara es para escribir sobre madera; la normal, sobre papel y para rellenos.
    public static readonly Color ParejaAzul = Hex(0x2B70A6);
    public static readonly Color ParejaAzulClara = Hex(0x7FB2E8);
    public static readonly Color ParejaRoja = Hex(0xB83329);
    public static readonly Color ParejaRojaClara = Hex(0xFF7F6B);

    // Medallas del podio (el oro es el Oro de siempre).
    public static readonly Color Plata = Hex(0xD9D1C4);
    public static readonly Color Bronce = Hex(0xD99459);

    // Las mismas, para texto enriquecido de TextMeshPro (<color=...>).
    public const string HexCrema = "#FFF2D6";
    public const string HexOro = "#FFCC4D";
    public const string HexVerde = "#2E8540";
    public const string HexRojoOscuro = "#B33B30";
    public const string HexAviso = "#FFB080";

    // Pintas de la baraja (esquina de los naipes).
    public static readonly Color Oros = Hex(0xE3B33D);
    public static readonly Color Copas = Hex(0xB83329);
    public static readonly Color Espadas = Hex(0x2B70A6);
    public static readonly Color Bastos = Hex(0x2E6B3D);

    // La pinta de un naipe según el color de su botón. Solo hay cuatro palos:
    // dorado = oros, rojo = copas, azul = espadas, y morado o verde = bastos.
    public static Color PintaDeBoton(string colorBoton) => colorBoton switch
    {
        "dorado" => Oros,
        "rojo" => Copas,
        "azul" => Espadas,
        "morado" or "verde" => Bastos,
        _ => Tinta
    };

    private static Color Hex(int rgb) =>
        new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
}
