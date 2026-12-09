// Los cinco tamaños de letra de Docs/ESTILO_UI.md (apartado 3), en unidades del marco de 1880×1000.
// Cualquier texto de un menú usa uno de estos; si no encaja, se cambia la guía, no se inventa otro tamaño.
public static class EscalaLetraMus
{
    public const float Titulo = 62f;   // Título de pantalla (Alfa Slab, Oro).
    public const float Tarjeta = 44f;  // Título de tarjeta o sección y cifras grandes (Alfa Slab).
    public const float Boton = 28f;    // Botones, chips y cifras pequeñas (Alfa Slab).
    public const float Texto = 26f;    // Texto normal (Bitter).
    public const float Detalle = 22f;  // Texto pequeño o detalle (Bitter, color apagado).

    // Solo para créditos legales (licencia de la baraja), por debajo del mínimo a propósito.
    public const float Legal = 18f;
}
