# EXPORTAR TUS MANOS A UNITY (Docs/MANOS_BLENDER.md, paso 5)
# Ábrelo en Blender > Scripting > Abrir y pulsa Ejecutar cuando la pose esté como quieres.
#  1. Guarda tu .blend (la pose queda guardada).
#  2. Congela la pose en las mallas (aplica el esqueleto), quita los esqueletos y aplica giros y escalas.
#  3. Exporta lo de la colección "Exportar" (mallas y vacíos Ref_*) a Assets/Resources/Manos/ManosCartas.fbx.
#  4. Vuelve a abrir tu .blend, así sigues teniendo el esqueleto para retocar la pose.
import bpy
import bmesh
import os

# Si tu proyecto de Unity no está en C:/MusTinko, cambia esta línea.
DESTINO = r"C:/MusTinko/Assets/Resources/Manos/ManosCartas.fbx"

if not bpy.data.filepath:
    raise Exception("Guarda primero el archivo de Blender (Archivo > Guardar como) y vuelve a ejecutar este script.")

if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')

bpy.ops.wm.save_mainfile()

coleccion = bpy.data.collections.get('Exportar')
if coleccion is None:
    raise Exception("No hay colección 'Exportar'. Monta la escena con referencia_manos.py.")

for obj in list(coleccion.all_objects):
    if obj.type != 'MESH':
        continue

    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)

    # La pose, dentro de la malla.
    for mod in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)

    # Sin padre (el esqueleto), en el mismo sitio.
    mundo = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = mundo

    reflejada = mundo.determinant() < 0
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # La mano izquierda es la derecha reflejada: se recalculan las normales hacia fuera para que no se vea por dentro.
    if reflejada:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        bm.to_mesh(obj.data)
        bm.free()

bpy.ops.object.select_all(action='DESELECT')
for obj in coleccion.all_objects:
    if obj.type in ('MESH', 'EMPTY'):
        obj.select_set(True)

os.makedirs(os.path.dirname(DESTINO), exist_ok=True)
bpy.ops.export_scene.fbx(
    filepath=DESTINO,
    use_selection=True,
    object_types={'MESH', 'EMPTY'},
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    add_leaf_bones=False,
    bake_anim=False,
    mesh_smooth_type='FACE')

print('Exportado a ' + DESTINO)
bpy.ops.wm.revert_mainfile()
