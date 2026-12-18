"""Maqueta de brazos para los Tinkos: importa CORAL, le pone una mesa y monta brazos + manos en tres estilos.
Uso: blender -b --python brazos.py -- <fbx> <variante A|B|C> <salida.png> [vista: frente|primera]
"""
import bpy, sys, math
from mathutils import Vector, Matrix, Quaternion

args = sys.argv[sys.argv.index('--') + 1:]
FBX, VAR, OUT = args[0], args[1], args[2]
VISTA = args[3] if len(args) > 3 else 'frente'

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=FBX)

def lerp(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(len(a)))

PIEL = (1.0, 0.85, 0.72)
ROPA = lerp((1, 1, 1), (1.0, 0.5, 0.42), 0.85)
ROPA_OSC = tuple(c * 0.82 for c in ROPA)
MANOPLA = lerp(ROPA, (1, 1, 1), 0.55)
PELO = (0.58, 0.24, 0.12)

def mat(nombre, color, rough=0.6):
    m = bpy.data.materials.get('M_' + nombre) or bpy.data.materials.new('M_' + nombre)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*[c ** 2.2 for c in color], 1)
    b.inputs['Roughness'].default_value = rough
    return m

def color_pieza(n):
    if n.startswith(('Cabeza', 'Oreja', 'Parpado')) or n == 'Cuello': return PIEL
    if n.startswith('Nariz'): return (PIEL[0], PIEL[1] * 0.89, PIEL[2] * 0.92)
    if n.startswith('Mejilla'): return lerp(PIEL, (1, 0.4, 0.42), 0.55)
    if n.startswith(('BlancoOjo', 'BrilloOjo')): return (0.98, 0.98, 0.98)
    if n.startswith('Pupila'): return (0.1, 0.08, 0.08)
    if n.startswith(('CEJA', 'Pelo', 'Flequillo')): return PELO
    if n.startswith('Sonrisa'): return (0.5, 0.14, 0.14)
    if n.startswith('Poncho'): return ROPA
    if n.startswith('Manga'): return ROPA_OSC
    if n.startswith(('Manopla', 'Pulgar')): return MANOPLA
    if n == 'Cuello_Color': return (0.96, 0.92, 0.84)
    if n.startswith(('Boton', 'Etiqueta')): return (0.9, 0.7, 0.25)
    if n.startswith('Pierna'): return (0.26, 0.23, 0.3)
    if n.startswith('Zapato'): return (0.32, 0.19, 0.11)
    return None

# Pintar y centrar el personaje en el origen (mira hacia -Y).
for o in bpy.data.objects:
    o.animation_data_clear()
raiz = bpy.data.objects['TINKO_CORAL_CONTROL_RAIZ']
mw = raiz.matrix_world.copy(); mw.translation.x -= 1.075; raiz.matrix_world = mw
bpy.context.view_layer.update()
for o in list(bpy.data.objects):
    if o.type != 'MESH':
        continue
    n = o.name.replace('TINKO_CORAL_', '')
    if n.startswith(('Boca_', 'Lengua')):
        o.hide_render = True
        continue
    c = color_pieza(n)
    if c:
        o.data.materials.clear()
        o.data.materials.append(mat(n.split('_')[0], c))

manopla_d = bpy.data.objects['TINKO_CORAL_Manopla_D']
manopla_i = bpy.data.objects['TINKO_CORAL_Manopla_I']
pulgar_d = bpy.data.objects['TINKO_CORAL_Pulgar_D']
pulgar_i = bpy.data.objects['TINKO_CORAL_Pulgar_I']
for o in (manopla_d, manopla_i, pulgar_d, pulgar_i):
    o.hide_render = True

# ---------------- Mesa ----------------
MESA_Z = 0.98
bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=1.6, depth=0.08, location=(0, -2.1, MESA_Z - 0.04))
mesa = bpy.context.object
mesa.data.materials.append(mat('Mesa', (0.55, 0.33, 0.18), 0.7))
bpy.ops.object.shade_smooth()
BORDE_Y = -2.1 + 1.6  # = -0.5

# ---------------- Cartas (abanico) ----------------
def carta(pos, giro_z, inclinar):
    bpy.ops.mesh.primitive_cube_add(size=1)
    c = bpy.context.object
    c.scale = (0.25, 0.006, 0.37)
    c.data.materials.append(mat('Carta', (0.55, 0.12, 0.12), 0.4))
    # pivote en el borde de abajo: se mueve la malla
    for v in c.data.vertices:
        v.co.z += 0.5
    c.rotation_euler = (math.radians(-inclinar), 0, math.radians(giro_z))
    c.rotation_mode = 'XYZ'
    c.location = pos
    # el abanico gira sobre su eje Y local (hacia ti)
    return c

CENTRO_CARTAS = Vector((0.0, -0.95, 1.12))
INCL = 25  # echadas hacia atras, hacia la cara
cartas = []
for k in range(4):
    a = (1.5 - k) * 14
    bpy.ops.mesh.primitive_cube_add(size=1)
    c = bpy.context.object
    c.data.materials.append(mat('Carta', (0.55, 0.12, 0.12), 0.4))
    for v in c.data.vertices:
        v.co.x *= 0.25; v.co.y *= 0.006; v.co.z = (v.co.z + 0.5) * 0.37
    c.rotation_mode = 'XYZ'
    c.rotation_euler = (math.radians(-INCL), math.radians(a), 0)
    c.location = CENTRO_CARTAS + Vector((0, 0.004 * k, 0))
    cartas.append(c)

# Ejes del abanico en el mundo
R_ab = Matrix.Rotation(math.radians(-INCL), 3, 'X')
ARRIBA = R_ab @ Vector((0, 0, 1))
HACIA_TI = R_ab @ Vector((0, 1, 0))   # hacia el personaje (+Y)
DERECHA_P = Vector((1, 0, 0))         # derecha del personaje es +X (mira a -Y)... su derecha es -X
# El personaje mira a -Y: su derecha es -X. Manga_D esta en +X en el FBX -> D = lado +X (derecha "de pantalla").

# ---------------- Tubo (brazo) ----------------
def tubo(nombre, puntos, radios, material):
    cu = bpy.data.curves.new(nombre, 'CURVE')
    cu.dimensions = '3D'
    cu.bevel_depth = 1.0
    cu.bevel_resolution = 6
    cu.use_fill_caps = True
    sp = cu.splines.new('POLY')
    sp.points.add(len(puntos) - 1)
    for p, r, pt in zip(puntos, radios, sp.points):
        pt.co = (p.x, p.y, p.z, 1)
        pt.radius = r
    ob = bpy.data.objects.new(nombre, cu)
    bpy.context.collection.objects.link(ob)
    ob.data.materials.append(material)
    return ob

def bezier(p0, p1, p2, p3, u):
    v = 1 - u
    return p0 * v ** 3 + p1 * 3 * v * v * u + p2 * 3 * v * u * u + p3 * u ** 3

def brazo(hombro, codo, muneca, haciaCodoMuneca, rH, rC, rM, material, n=40):
    pts, rs = [], []
    dB = (codo - hombro).normalized(); dA = (muneca - codo).normalized()
    curva = min((codo - hombro).length, (muneca - codo).length) * 0.3
    a = codo - dB * curva; b = codo + dA * curva
    for i in range(10):
        u = i / 9; pts.append(hombro.lerp(a, u)); rs.append(rH + (rC - rH) * u)
    for i in range(1, 8):
        u = i / 7; v = 1 - u; pts.append(a * v * v + codo * 2 * v * u + b * u * u); rs.append(rC)
    L = (muneca - b).length
    c1 = b + dA * L * 0.35; c2 = muneca + haciaCodoMuneca * L * 0.35
    for i in range(1, 20):
        u = i / 19; pts.append(bezier(b, c1, c2, muneca, u)); rs.append(rC + (rM - rC) * (3 * u * u - 2 * u ** 3))
    return tubo('Brazo', pts, rs, material)

def toro(pos, direccion, R, r, material):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=32, minor_segments=12, location=pos)
    t = bpy.context.object
    t.rotation_mode = 'QUATERNION'
    t.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(direccion)
    t.data.materials.append(material)
    bpy.ops.object.shade_smooth()
    return t

def esfera(pos, escala, material, rot=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=1, location=pos)
    s = bpy.context.object
    s.scale = escala
    if rot is not None:
        s.rotation_mode = 'QUATERNION'; s.rotation_quaternion = rot
    s.data.materials.append(material)
    bpy.ops.object.shade_smooth()
    return s

def capsula(a, b, r, material):
    return tubo('Dedo', [a, a.lerp(b, 0.5), b], [r, r, r * 0.92], material)

def en_plano(p, lado_vista, hueco):
    """Pega un punto al plano de las cartas: hueco por delante (vista=-1, lo ven los demas) o por detras (+1)."""
    n = HACIA_TI
    d = (p - CENTRO_CARTAS).dot(n)
    return p - n * d + n * (lado_vista * hueco)

def mano_dedos(muneca, arriba, haciaCartas, lado, material, escala=1.0, guante=False):
    """Mano de dibujo animado: palma por el lado que ven los demas, 4 dedos cruzando el reverso de las cartas
    y el pulgar por el otro lado (el del que juega)."""
    s = escala
    afuera = Vector((lado, 0, 0))
    vista = -HACIA_TI
    palma_c = en_plano(muneca + arriba * 0.09 * s + afuera * 0.02 * s, -1, 0.07 * s)
    rot = Matrix((afuera.normalized(), (-HACIA_TI).normalized(), arriba.normalized())).transposed().to_quaternion()
    esfera(palma_c, (0.1 * s, 0.06 * s, 0.11 * s), material, rot)
    for k, dz in enumerate((0.07, 0.025, -0.02, -0.06)):
        base = palma_c + arriba * (dz * s) - afuera * 0.05 * s
        medio = base - afuera * 0.05 * s + arriba * 0.02 * s
        punta = medio - afuera * 0.035 * s + arriba * 0.005 * s
        pts = [en_plano(base, -1, 0.05 * s), en_plano(medio, -1, 0.042 * s), en_plano(punta, -1, 0.036 * s)]
        r = 0.034 if k < 3 else 0.029
        tubo('Dedo', pts, [r * s, r * 0.95 * s, r * 0.85 * s], material)
    base = palma_c + arriba * 0.0 + afuera * 0.02 * s
    medio = base + arriba * 0.08 * s - afuera * 0.04 * s
    punta = medio + arriba * 0.04 * s - afuera * 0.04 * s
    tubo('Pulgar', [en_plano(base, 1, 0.03 * s), en_plano(medio, 1, 0.045 * s), en_plano(punta, 1, 0.04 * s)],
         [0.04 * s, 0.037 * s, 0.033 * s], material)
    if guante:
        toro(muneca - arriba * 0.01 * s, arriba, 0.085 * s, 0.035 * s, material)

def mano_manopla(muneca, arriba, lado, material):
    """La manopla original del Tinko (bola) con su pulgar, sujetando las cartas."""
    afuera = Vector((lado, 0, 0))
    c = muneca + arriba * 0.13 - afuera * 0.02
    rot = Matrix((afuera, Vector((0, 1, 0)), Vector((0, 0, 1)))).transposed().to_quaternion()
    esfera(c, (0.15, 0.12, 0.16), material, rot)
    p = c - afuera * 0.1 + Vector((0, 1, 0)) * 0.11 + arriba * 0.04
    esfera(p, (0.06, 0.06, 0.08), material)

# ---------------- Montaje por variante ----------------
m_manga = mat('BrazoManga', ROPA_OSC)
m_puno = mat('Puno', tuple(c * 0.72 for c in ROPA))
m_mano = mat('ManoPiel', MANOPLA)
m_guante = mat('Guante', (0.97, 0.95, 0.9), 0.5)
m_piel = mat('PielMano', PIEL)

for lado in (1, -1):
    manga = bpy.data.objects['TINKO_CORAL_Manga_D' if lado > 0 else 'TINKO_CORAL_Manga_I']
    hombro = manga.matrix_world.translation.copy() + Vector((0, -0.05, -0.02))
    # Codo apoyado en el borde de la mesa, algo abierto hacia fuera
    codo = Vector((lado * 0.66, BORDE_Y - 0.2, MESA_Z + 0.09))
    # Muneca: a los lados de las cartas, abajo
    muneca = CENTRO_CARTAS + Vector((lado * 0.2, 0.06, -0.06))
    haciaCodo = (Vector((lado * 0.35, 0.55, -1.0))).normalized()

    if VAR == 'A':
        brazo(hombro, codo, muneca, haciaCodo, 0.13, 0.11, 0.085, m_manga)
        toro(muneca + Vector((0, 0, -0.01)), -haciaCodo, 0.085, 0.035, m_puno)
        mano_manopla(muneca, ARRIBA, lado, m_mano)
    elif VAR == 'B':
        brazo(hombro, codo, muneca, haciaCodo, 0.12, 0.1, 0.075, m_manga)
        toro(muneca + Vector((0, 0, -0.01)), -haciaCodo, 0.078, 0.03, m_puno)
        mano_dedos(muneca, ARRIBA, -HACIA_TI, lado, m_piel, 1.0)
    elif VAR == 'C':
        brazo(hombro, codo, muneca, haciaCodo, 0.06, 0.055, 0.05, m_manga)
        mano_dedos(muneca, ARRIBA, -HACIA_TI, lado, m_guante, 1.05, guante=True)

# ---------------- Luz, camara y render ----------------
w = bpy.data.worlds.new('W'); bpy.context.scene.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.09, 0.05, 0.03, 1)
w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.6

bpy.ops.object.light_add(type='AREA', location=(1.5, -3.5, 3.5))
l = bpy.context.object; l.data.energy = 260; l.data.size = 3; l.data.color = (1, 0.88, 0.72)
l.rotation_euler = (math.radians(45), 0, math.radians(20))
bpy.ops.object.light_add(type='AREA', location=(-2.5, -1.0, 2.5))
l = bpy.context.object; l.data.energy = 70; l.data.size = 2; l.data.color = (0.8, 0.85, 1)
l.rotation_euler = (math.radians(60), 0, math.radians(-70))
bpy.ops.object.light_add(type='POINT', location=(0, 1.5, 3.0))
l = bpy.context.object; l.data.energy = 60

if VISTA == 'frente':
    cam_pos, mira = Vector((0.7, -3.3, 1.8)), Vector((0, -0.45, 1.38))
    lente = 42
else:
    cam_pos, mira = Vector((0.15, -2.9, 2.0)), Vector((0, -0.7, 1.2))
    lente = 30
bpy.ops.object.camera_add(location=cam_pos)
cam = bpy.context.object
cam.rotation_mode = 'QUATERNION'
cam.rotation_quaternion = (mira - cam_pos).to_track_quat('-Z', 'Y')
cam.data.lens = lente
bpy.context.scene.camera = cam

sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.samples = 96
sc.cycles.use_denoising = False
sc.cycles.device = 'CPU'
sc.render.resolution_x = 900
sc.render.resolution_y = 900
sc.view_settings.view_transform = 'Filmic' if 'Filmic' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Standard'
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
