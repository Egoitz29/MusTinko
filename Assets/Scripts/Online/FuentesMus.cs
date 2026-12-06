using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Crea las letras del juego en alta calidad. Por defecto TextMeshPro las dibuja a 90 px en un atlas
// de 1024, y los titulos grandes (y el contorno) se ven blandos en pantallas retina o 4K.
public static class FuentesMus
{
    private const int TamanoMuestra = 128;   // px a los que se dibuja cada letra en el atlas
    private const int Relleno = 13;          // ~10 % del tamano: deja sitio al contorno sin emborronar
    private const int LadoAtlas = 2048;

    public static TMP_FontAsset Crear(Font fuente)
    {
        if (fuente == null)
            return null;

        return TMP_FontAsset.CreateFontAsset(fuente, TamanoMuestra, Relleno, GlyphRenderMode.SDFAA,
            LadoAtlas, LadoAtlas, AtlasPopulationMode.Dynamic, true);
    }
}
