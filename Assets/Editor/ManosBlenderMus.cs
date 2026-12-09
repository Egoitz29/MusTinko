using System.IO;
using UnityEditor;
using UnityEngine;

// TUS MANOS CON POSE DE BLENDER (Docs/MANOS_BLENDER.md)
//  1. "Exportar referencia para Blender": en Play y mirando tus cartas, escribe Herramientas/Blender/referencia_manos.py,
//     que en Blender monta tus cartas como se ven, la cámara del jugador y dos manos para posar.
//  2. En Blender, después de posar, se ejecuta Herramientas/Blender/exportar_manos.py, que deja la pose en
//     Assets/Resources/Manos/ManosCartas.fbx. Al darle a Play, tus manos ya son esas.
//  3. "Volver a las manos de siempre" borra ese FBX.
public static class ManosBlenderMus
{
    private const string CarpetaHerramientas = "Herramientas/Blender";
    private const string Referencia = CarpetaHerramientas + "/referencia_manos.py";
    private const string ManoFbx = "Assets/SimpleHands/Source/StylizedHand.fbx";
    private const string PoseFbx = "Assets/Resources/Manos/ManosCartas.fbx";

    [MenuItem("Mus TINKO/Manos/1. Exportar referencia para Blender (en Play, mirando tus cartas)")]
    public static void ExportarReferencia()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Manos para Blender", "Dale a Play, empieza una partida y mira tus cartas (como cuando juegas). Luego vuelve a pulsar este menú.", "Vale");
            return;
        }

        VistaMesaOnlineMus vista = Object.FindFirstObjectByType<VistaMesaOnlineMus>();
        string raiz = Path.GetDirectoryName(Application.dataPath);
        string script = vista != null ? vista.ScriptReferenciaBlender(Path.Combine(raiz, ManoFbx)) : null;

        if (script == null)
        {
            EditorUtility.DisplayDialog("Manos para Blender", "Aún no se han visto tus cartas. Mira abajo a tus cartas en la partida y vuelve a pulsar el menú.", "Vale");
            return;
        }

        string ruta = Path.Combine(raiz, Referencia);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        File.WriteAllText(ruta, script, new System.Text.UTF8Encoding(false));
        EditorUtility.RevealInFinder(ruta);
        Debug.Log("[MANOS] Referencia para Blender escrita en " + ruta + ". Siguiente paso: Docs/MANOS_BLENDER.md.");
    }

    [MenuItem("Mus TINKO/Manos/2. Volver a las manos de siempre (borra la pose de Blender)")]
    public static void QuitarPose()
    {
        if (!File.Exists(PoseFbx))
        {
            EditorUtility.DisplayDialog("Manos", "No hay pose de Blender: ya se usan las manos de siempre.", "Vale");
            return;
        }

        if (EditorUtility.DisplayDialog("Manos", "¿Borrar " + PoseFbx + " y volver a las manos de siempre?", "Borrar", "Cancelar"))
            AssetDatabase.DeleteAsset(PoseFbx);
    }
}
