# Primera pose de sujetar cartas (la puso Claude para que solo la retoques).
# Ábrelo en Blender > Scripting y pulsa Ejecutar, después de montar la referencia.
# Coloca las dos manos detrás de las cartas, dobla un poco los dedos y trae el pulgar por delante.
# Puedes volver a ejecutarlo cuando quieras para empezar de cero.
import bpy, math
from mathutils import Vector, Matrix

ALTO_MANO = -0.38   # altura de la muñeca (más alto = manos más arriba en las cartas)
FONDO = 0.2         # distancia detrás de las cartas
SEPARACION = 0.68   # distancia de cada mano al centro
DOBLAR_DEDOS = (10, 12, 8)   # grados en cada falange
ABRIR_DEDOS = (6, 0, -6, -12)  # abanico de índice a meñique
PULGAR = (20, 65, 30)        # hacia dentro, hacia delante, punta

def girar(obj, nombre, eje, grados):
    pb = obj.pose.bones[nombre]
    eje_arm = (obj.matrix_world.inverted().to_3x3() @ Vector(eje)).normalized()
    cabeza = pb.matrix.translation.copy()
    R = Matrix.Rotation(math.radians(grados), 4, eje_arm)
    pb.matrix = Matrix.Translation(cabeza) @ R @ Matrix.Translation(-cabeza) @ pb.matrix
    bpy.context.view_layer.update()

if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')

d = bpy.data.objects['ManoDerecha']
i = bpy.data.objects['ManoIzquierda']
for o, s in ((d, 1), (i, -1)):
    o.rotation_euler = (0, math.radians(-s * 12), math.radians(180))
    o.location = (s * SEPARACION, FONDO, ALTO_MANO)
    for pb in o.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)
    manga = bpy.data.objects.get('MangaDerecha' if s > 0 else 'MangaIzquierda')
    if manga:
        manga.location = (s * SEPARACION, FONDO - 0.02, ALTO_MANO - 0.5)
bpy.context.view_layer.update()

dedos = (('Bone.004', 'Bone.005', 'Bone.006'), ('Bone.007', 'Bone.008', 'Bone.009'),
         ('Bone.010', 'Bone.011', 'Bone.012'), ('Bone.013', 'Bone.014', 'Bone.015'))
for cadena, abre in zip(dedos, ABRIR_DEDOS):
    girar(d, cadena[0], (0, 1, 0), abre)
    for hueso, grados in zip(cadena, DOBLAR_DEDOS):
        girar(d, hueso, (1, 0, 0), grados)
girar(d, 'Bone.002', (0, 0, 1), PULGAR[0])
girar(d, 'Bone.002', (1, 0, 0), PULGAR[1])
girar(d, 'Bone.003', (1, 0, 0), PULGAR[2])

# La izquierda es la misma mano reflejada: copia la pose tal cual.
for pb in d.pose.bones:
    i.pose.bones[pb.name].rotation_quaternion = pb.rotation_quaternion.copy()
bpy.context.view_layer.update()
print('Pose inicial puesta: retócala en modo Pose y luego exporta con exportar_manos.py.')
