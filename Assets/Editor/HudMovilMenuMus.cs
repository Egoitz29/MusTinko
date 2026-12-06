using UnityEditor;
using UnityEngine;

// Menu "Mus TINKO > Probar HUD de movil": en el editor, ver la partida con el HUD del movil
// (tira fina arriba y tarjeta de turno abajo) sin compilar para iPhone. Viene activado.
// Solo cambia el editor: en el ordenador compilado sigue el HUD grande y en el movil siempre el de movil.
public static class HudMovilMenuMus
{
    private const string Ruta = "Mus TINKO/Probar HUD de móvil";

    [MenuItem(Ruta, false, 0)]
    private static void Cambiar()
    {
        bool activo = !VistaMesaOnlineMus.ProbarHudMovilEnEditor;
        EditorPrefs.SetBool(VistaMesaOnlineMus.ClaveProbarHudMovil, activo);
        Menu.SetChecked(Ruta, activo);

        string que = activo ? "HUD de MÓVIL activado" : "HUD de ORDENADOR activado";
        Debug.Log("[Mus TINKO] " + que + (EditorApplication.isPlaying ? ". Para verlo, para el juego y vuelve a darle a Play." : ". Dale a Play para verlo."));
    }

    [MenuItem(Ruta, true)]
    private static bool Validar()
    {
        Menu.SetChecked(Ruta, VistaMesaOnlineMus.ProbarHudMovilEnEditor);
        return true;
    }
}
