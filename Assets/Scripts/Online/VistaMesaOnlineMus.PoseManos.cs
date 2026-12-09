using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// TUS MANOS CON POSE DE BLENDER: lo que une PoseManosMus con tus cartas, y la referencia que se lleva a Blender.
//  - Si existe Resources/Manos/ManosCartas, tus manos en primera persona son esa pose (ManosPropias.cs la coloca).
//  - "Mus TINKO > Manos > 1. Exportar referencia para Blender" (en Play, mirando tus cartas) escribe un script de
//    Blender que monta tus cartas tal y como se ven, la cámara y dos manos para posar. Ver Docs/MANOS_BLENDER.md.
public partial class VistaMesaOnlineMus
{
    private PoseManosMus poseManos;
    private bool poseManosBuscada;

    // El último abanico que se ha visto, para la referencia de Blender.
    private bool hayAbanicoGuardado;
    private Vector3 abanicoOrigen, abanicoDerecha, abanicoArriba, abanicoHaciaTi;
    private float abanicoAlto;
    private Camera abanicoCamara;
    private readonly List<Transform> abanicoCartas = new();

    private bool AsegurarPoseManos()
    {
        if (poseManos != null)
            return true;

        if (poseManosBuscada)
            return false;

        poseManosBuscada = true;

        if (!PoseManosMus.Disponible)
            return false;

        AbanicoMano tuyo = abanicos[SillaCamara];
        Renderer manopla = tuyo != null && tuyo.ManoD != null ? tuyo.ManoD.GetComponent<Renderer>() : null;
        Renderer manga = tuyo != null && tuyo.MangaD != null ? tuyo.MangaD.GetComponent<Renderer>() : null;
        poseManos = PoseManosMus.Crear(PielDeTuPersonaje(tuyo) ?? manopla, manga);
        return poseManos != null;
    }

    // Las manos van de piel (no del color de las manoplas): se copia el cuello de tu personaje, que lleva el tono
    // de piel elegido en la taquilla.
    private static Renderer PielDeTuPersonaje(AbanicoMano tuyo)
    {
        if (tuyo == null || tuyo.ManoD == null)
            return null;

        foreach (Renderer r in tuyo.ManoD.root.GetComponentsInChildren<Renderer>(true))
            if (r.name.EndsWith("_Cuello"))
                return r;

        return null;
    }

    private void GuardarAbanicoParaBlender(Camera cam, Vector3 origen, Vector3 derecha, Vector3 arriba, Vector3 haciaTi, float alto)
    {
        hayAbanicoGuardado = true;
        abanicoCamara = cam;
        abanicoOrigen = origen;
        abanicoDerecha = derecha;
        abanicoArriba = arriba;
        abanicoHaciaTi = haciaTi;
        abanicoAlto = alto;
        abanicoCartas.Clear();
        abanicoCartas.AddRange(tusCartasVisibles);
    }

    // Script de Blender con tu abanico tal y como se ve ahora. Null si aún no has mirado tus cartas.
    // Unidades: 1 = el alto de una carta. Ejes de Blender: X a tu derecha, Z hacia arriba, -Y hacia ti.
    public string ScriptReferenciaBlender(string rutaManoFbx)
    {
        if (!hayAbanicoGuardado || abanicoCamara == null || abanicoCartas.Count == 0)
            return null;

        CultureInfo ci = CultureInfo.InvariantCulture;
        string Num(float v) => v.ToString("0.#####", ci);
        // Del mundo de Unity al de Blender, con el abanico como origen y el alto de carta como unidad.
        Vector3 Punto(Vector3 mundo) => Dir(mundo - abanicoOrigen);
        Vector3 Dir(Vector3 v) => new(Vector3.Dot(v, abanicoDerecha) / abanicoAlto, -Vector3.Dot(v, abanicoHaciaTi) / abanicoAlto, Vector3.Dot(v, abanicoArriba) / abanicoAlto);
        string Tupla(Vector3 v) => "(" + Num(v.x) + ", " + Num(v.y) + ", " + Num(v.z) + ")";

        StringBuilder s = new();
        s.AppendLine("# Referencia de tus manos para Blender (la ha escrito Unity: Mus TINKO > Manos > 1. Exportar referencia).");
        s.AppendLine("# Ábrelo en Blender > Scripting > Abrir y pulsa Ejecutar. Docs/MANOS_BLENDER.md explica los pasos.");
        s.AppendLine("CARTAS = [");

        foreach (Transform c in abanicoCartas)
        {
            Vector3 tam = TamanoCarta(c);
            Vector3 r = c.right * (tam.x * 0.5f), u = c.up * (tam.y * 0.5f);
            Vector3 p = c.position;
            s.AppendLine("    [" + Tupla(Punto(p - r - u)) + ", " + Tupla(Punto(p + r - u)) + ", " + Tupla(Punto(p + r + u)) + ", " + Tupla(Punto(p - r + u)) + "],");
        }

        Transform cam = abanicoCamara.transform;
        s.AppendLine("]");
        s.AppendLine("CAMARA_POS = " + Tupla(Punto(cam.position)));
        s.AppendLine("CAMARA_DELANTE = " + Tupla(Dir(cam.forward * abanicoAlto)));
        s.AppendLine("CAMARA_ARRIBA = " + Tupla(Dir(cam.up * abanicoAlto)));
        s.AppendLine("CAMARA_FOV = " + Num(abanicoCamara.fieldOfView) + "   # vertical, en grados");
        s.AppendLine("PANTALLA = (" + abanicoCamara.pixelWidth + ", " + abanicoCamara.pixelHeight + ")");
        s.AppendLine("LARGO_MANO = " + Num(largoTusManos));
        s.AppendLine("MANO_FBX = r\"" + rutaManoFbx.Replace('\\', '/') + "\"");
        s.AppendLine();
        s.Append(CodigoReferenciaBlender);
        return s.ToString();
    }

    private const string CodigoReferenciaBlender = @"import bpy
from mathutils import Vector, Matrix
import math

# Escena vacía (se borra lo que hubiera: el cubo, la luz y la cámara de inicio).
escena = bpy.context.scene
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections):
    bpy.data.collections.remove(c)

def coleccion(nombre):
    c = bpy.data.collections.new(nombre)
    escena.collection.children.link(c)
    return c

def material(nombre, color):
    m = bpy.data.materials.new(nombre)
    m.diffuse_color = color
    m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = color
    return m

referencia = coleccion('Referencia (no se exporta)')
exportar = coleccion('Exportar')
mat_carta = material('Carta', (0.95, 0.92, 0.85, 1.0))
mat_piel = material('Piel', (0.95, 0.75, 0.62, 1.0))
mat_manga = material('Manga', (0.45, 0.25, 0.6, 1.0))

# Tus cartas, tal y como se ven en el juego.
for i, esquinas in enumerate(CARTAS):
    malla = bpy.data.meshes.new('Carta%d' % (i + 1))
    malla.from_pydata([Vector(e) for e in esquinas], [], [(0, 1, 2, 3)])
    malla.materials.append(mat_carta)
    obj = bpy.data.objects.new('Carta%d' % (i + 1), malla)
    obj.modifiers.new('Grosor', 'SOLIDIFY').thickness = 0.006
    referencia.objects.link(obj)

# La cámara del jugador.
cam_datos = bpy.data.cameras.new('CamaraJugador')
cam_datos.sensor_fit = 'VERTICAL'
cam_datos.angle = math.radians(CAMARA_FOV)
cam_datos.clip_start = 0.01
camara = bpy.data.objects.new('CamaraJugador', cam_datos)
z = -Vector(CAMARA_DELANTE).normalized()
x = Vector(CAMARA_ARRIBA).cross(z).normalized()
y = z.cross(x)
camara.matrix_world = Matrix.Translation(Vector(CAMARA_POS)) @ Matrix((x, y, z)).transposed().to_4x4()
referencia.objects.link(camara)
escena.camera = camara
escena.render.resolution_x, escena.render.resolution_y = PANTALLA

# Los vacíos con los que Unity encaja la pose en tu abanico. NO los muevas.
for nombre, pos in (('Ref_Origen', (0, 0, 0)), ('Ref_Derecha', (1, 0, 0)), ('Ref_Arriba', (0, 0, 1)), ('Ref_HaciaTi', (0, -1, 0))):
    vacio = bpy.data.objects.new(nombre, None)
    vacio.empty_display_type = 'PLAIN_AXES'
    vacio.empty_display_size = 0.15
    vacio.location = pos
    exportar.objects.link(vacio)

# Dos manos del asset para posar (la izquierda es la misma reflejada). Se importan en la colección Exportar.
capa = bpy.context.view_layer.layer_collection.children['Exportar']
bpy.context.view_layer.active_layer_collection = capa
anchura = max(e[0] for c in CARTAS for e in c) - min(e[0] for c in CARTAS for e in c)

for lado, signo in (('Derecha', 1), ('Izquierda', -1)):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=MANO_FBX)
    nuevos = [o for o in bpy.data.objects if o not in antes]
    esqueleto = next((o for o in nuevos if o.type == 'ARMATURE'), None)
    raiz = esqueleto or next(o for o in nuevos if o.parent is None)
    raiz.name = 'Mano' + lado
    for o in nuevos:
        if o.type == 'MESH':
            o.name = 'Mano' + lado + 'Malla'
            o.data.materials.clear()
            o.data.materials.append(mat_piel)
    # Tamaño: la mano, del largo que tenía en el juego (en altos de carta).
    bpy.context.view_layer.update()
    puntos = [o.matrix_world @ Vector(v) for o in nuevos if o.type == 'MESH' for v in o.bound_box]
    largo = max((max(p[i] for p in puntos) - min(p[i] for p in puntos)) for i in range(3))
    raiz.scale = raiz.scale * (LARGO_MANO / max(largo, 1e-6))
    # De pie detrás de las cartas: la muñeca por debajo y los dedos hacia arriba, algo inclinados hacia el centro.
    raiz.rotation_euler = (0, math.radians(-signo * 12), math.radians(180))
    raiz.location = Vector((signo * anchura * 0.22, 0.1, -0.45))
    if signo < 0:
        raiz.scale.x = -raiz.scale.x

    # Manga: un cilindro para que lo coloques saliendo de la muñeca hacia ti.
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.17, depth=0.9, location=(signo * anchura * 0.22, 0.08, -0.95))
    manga = bpy.context.active_object
    manga.name = 'Manga' + lado
    manga.data.materials.append(mat_manga)

print('Referencia lista: coloca las manos mirando por la cámara (tecla 0 del teclado numérico).')
";
}
