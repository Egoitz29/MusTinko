"""Maqueta en primera persona con el encuadre del juego: tus cuatro cartas grandes (baraja de verdad) sujetas con
las manos de la variante D (3 dedos gordos, antebrazo de piel y manga remangada con rodete).
Uso: blender -b --python maqueta_primera_persona.py -- <ruta Cartas_Clasica.png> <salida.png> [abierto|cerrado]
"""
import bpy, bmesh, sys, math
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index('--') + 1:]
BARAJA, OUT = args[0], args[1]
MODO = args[2] if len(args) > 2 else 'abierto'

bpy.ops.wm.read_factory_settings(use_empty=True)

def lerp(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(len(a)))

PIEL = (1.0, 0.85, 0.72)
ROPA = lerp((1, 1, 1), (1.0, 0.5, 0.42), 0.85)          # CORAL
ROPA_OSC = tuple(c * 0.82 for c in ROPA)

def mat(nombre, color, rough=0.6):
    m = bpy.data.materials.new('M_' + nombre)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*[c ** 2.2 for c in color], 1)
    b.inputs['Roughness'].default_value = rough
    return m

# ---------------- Camara (tus ojos) ----------------
CAM = Vector((0, 0, 0))
PITCH = -38   # mirando abajo a tus cartas
R_cam = Matrix.Rotation(math.radians(90 + PITCH), 3, 'X')
ADELANTE = R_cam @ Vector((0, 0, -1))
ARRIBA_CAM = R_cam @ Vector((0, 1, 0))
DERECHA = Vector((1, 0, 0))

# ---------------- Cartas de verdad ----------------
img = bpy.data.images.load(BARAJA)
COLS, FILAS = 10, 4
H = 0.16                      # alto de carta
W = H * 486 / 762

def material_carta(col, fila):
    m = bpy.data.materials.new('Carta_%d_%d' % (col, fila))
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = 0.45
    tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img; tex.interpolation = 'Cubic'
    uv = nt.nodes.new('ShaderNodeUVMap')
    mapn = nt.nodes.new('ShaderNodeMapping')
    mapn.inputs['Scale'].default_value = (1 / COLS, 1 / FILAS, 1)
    mapn.inputs['Location'].default_value = (col / COLS, 1 - (fila + 1) / FILAS, 0)
    nt.links.new(uv.outputs['UV'], mapn.inputs['Vector'])
    nt.links.new(mapn.outputs['Vector'], tex.inputs['Vector'])
    nt.links.new(tex.outputs['Color'], b.inputs['Base Color'])
    return m

# La mano de tu captura: 5 de espadas, 6 de bastos, 6 de espadas, 10 de bastos.
MANO = [(4, 0), (5, 3), (5, 0), (7, 3)]
DIST = 0.36
ORIGEN = CAM + ADELANTE * DIST - ARRIBA_CAM * (H * 0.55)        # borde de abajo del abanico
INCL = 12                                                      # la cara mira a tus ojos
APERTURA = 15 if MODO == 'abierto' else 5
eje_fan = (-ADELANTE).normalized()                            # el abanico gira sobre este eje (hacia ti)
ARRIBA = (Matrix.Rotation(math.radians(INCL), 3, DERECHA) @ ARRIBA_CAM).normalized()
HACIA_TI = ARRIBA.cross(DERECHA).normalized()
if HACIA_TI.dot(-ADELANTE) < 0:
    HACIA_TI = -HACIA_TI

reverso = mat('Reverso', (0.6, 0.13, 0.12), 0.5)
for k, (col, fila) in enumerate(MANO):
    ang = (1.5 - k) * APERTURA
    giro = Matrix.Rotation(math.radians(ang), 3, HACIA_TI)
    up = giro @ ARRIBA
    rgt = giro @ DERECHA
    centro = ORIGEN + up * (H * 0.5) + HACIA_TI * (0.0012 * k)
    me = bpy.data.meshes.new('Carta%d' % k)
    bm = bmesh.new()
    vs = [bm.verts.new(centro + rgt * (sx * W / 2) + up * (sy * H / 2)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = bm.faces.new(vs)
    uvl = bm.loops.layers.uv.new()
    for loop, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
        loop[uvl].uv = uv
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('Carta%d' % k, me)
    bpy.context.collection.objects.link(ob)
    me.materials.append(material_carta(col, fila))
    # reverso, un pelin detras
    me2 = me.copy(); ob2 = bpy.data.objects.new('Reverso%d' % k, me2)
    bpy.context.collection.objects.link(ob2)
    ob2.location = -HACIA_TI * 0.0006
    me2.materials.clear(); me2.materials.append(reverso)

# ---------------- Mesa (al fondo, abajo) ----------------
bpy.ops.mesh.primitive_cylinder_add(vertices=96, radius=1.1, depth=0.05, location=(0, -0.9, -0.62))
bpy.context.object.data.materials.append(mat('Mesa', (0.5, 0.3, 0.16), 0.7))

# ---------------- Brazos y manos (variante D) ----------------
def malla_skin(nombre, nodos, aristas, material, sub=2):
    me = bpy.data.meshes.new(nombre)
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(ob)
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p, _ in nodos]
    for i, j in aristas:
        bm.edges.new((vs[i], vs[j]))
    bm.to_mesh(me); bm.free()
    mod = ob.modifiers.new('Skin', 'SKIN'); mod.use_smooth_shade = True
    sk = me.skin_vertices[0].data
    for i, (_, r) in enumerate(nodos):
        sk[i].radius = (r, r) if isinstance(r, (int, float)) else r
        sk[i].use_root = (i == 0)
    s = ob.modifiers.new('Sub', 'SUBSURF'); s.levels = sub; s.render_levels = sub
    me.materials.append(material)
    return ob

def toro(pos, direccion, R, r, material):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=40, minor_segments=14, location=pos)
    t = bpy.context.object
    t.rotation_mode = 'QUATERNION'
    t.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(direccion)
    t.data.materials.append(material)
    bpy.ops.object.shade_smooth()

def pegar(p, lado, hueco):
    """Al plano de las cartas: lado -1 = detras (reverso), +1 = delante (cara, tu lado)."""
    n = HACIA_TI
    return p - n * (p - ORIGEN).dot(n) + n * (lado * hueco)

S = H / 0.37 * 1.05            # la mano de la maqueta, a la escala de estas cartas
m_manga = mat('Manga', ROPA_OSC, 0.75)
m_puno = mat('Puno', tuple(c * 0.68 for c in ROPA), 0.75)
m_piel = mat('Piel', PIEL, 0.5)

for lado in (1, -1):
    afuera = DERECHA * lado
    # Muneca abajo a cada lado del abanico; la mano sube por el borde de fuera.
    muneca = pegar(ORIGEN + afuera * (W * 0.62) - ARRIBA * (H * 0.02), -1, 0.012 * S)
    palma = pegar(muneca + ARRIBA * 0.085 * S - afuera * 0.005 * S, -1, 0.058 * S)
    # El brazo viene de abajo y de fuera de la pantalla (codo fuera de cuadro).
    codo = CAM + ADELANTE * 0.1 - ARRIBA_CAM * 0.2 + afuera * 0.24
    remangue = muneca.lerp(codo, 0.3)
    malla_skin('Manga', [(codo + (codo - remangue) * 0.6, 0.046), (codo, 0.044), (remangue, 0.04)], [(0, 1), (1, 2)], m_manga)
    eje = (muneca - remangue).normalized()
    toro(remangue + eje * 0.002, eje, 0.036, 0.012, m_puno)

    r = 0.034 * S
    nodos = [(remangue, 0.03), (remangue.lerp(muneca, 0.5), 0.027), (muneca, 0.056 * S), (palma, (0.085 * S, 0.055 * S))]
    aristas = [(0, 1), (1, 2), (2, 3)]

    def dedo(puntos, radios):
        base = len(nodos)
        nodos.extend(zip(puntos, radios))
        aristas.append((3, base))
        aristas.extend((base + k, base + k + 1) for k in range(len(puntos) - 1))

    # Tres dedos gordos por detras de las cartas, asomando las puntas hacia dentro (por el reverso).
    for dz in (0.07, 0.02, -0.03):
        nud = pegar(palma + ARRIBA * dz * S - afuera * 0.06 * S, -1, 0.05 * S)
        mid = pegar(nud - afuera * 0.05 * S + ARRIBA * 0.012 * S, -1, 0.04 * S)
        pun = pegar(mid - afuera * 0.035 * S - ARRIBA * 0.004 * S, -1, 0.034 * S)
        dedo([nud, mid, pun], [r * 1.05, r, r * 0.9])
    # Pulgar por delante (lo ves tu), pisando la carta de fuera por abajo: no tapa las esquinas con el numero.
    t0 = pegar(palma - ARRIBA * 0.02 * S + afuera * 0.04 * S, -1, 0.035 * S)
    t1 = muneca.lerp(palma, 0.7) + afuera * 0.065 * S + ARRIBA * 0.05 * S
    t1 = t1 - HACIA_TI * (t1 - ORIGEN).dot(HACIA_TI)
    t2 = pegar(t1 + ARRIBA * 0.03 * S - afuera * 0.06 * S, 1, 0.04 * S)
    t3 = pegar(t2 + ARRIBA * 0.015 * S - afuera * 0.04 * S, 1, 0.036 * S)
    dedo([t0, t1, t2, t3], [0.034 * S, 0.031 * S, 0.028 * S, 0.025 * S])
    malla_skin('Mano', nodos, aristas, m_piel)

# ---------------- Luz y render ----------------
w = bpy.data.worlds.new('W'); bpy.context.scene.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.05, 0.035, 0.03, 1)
w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.8
bpy.ops.object.light_add(type='AREA', location=(0.4, -0.3, 0.9))
l = bpy.context.object; l.data.energy = 60; l.data.size = 1.2; l.data.color = (1, 0.88, 0.72)
l.rotation_euler = (math.radians(20), math.radians(15), 0)
bpy.ops.object.light_add(type='AREA', location=(-0.6, 0.2, 0.3))
l = bpy.context.object; l.data.energy = 12; l.data.size = 1; l.data.color = (0.8, 0.85, 1)
l.rotation_euler = (math.radians(70), 0, math.radians(-60))

bpy.ops.object.camera_add(location=CAM)
cam = bpy.context.object
cam.rotation_mode = 'QUATERNION'
cam.rotation_quaternion = R_cam.to_quaternion()
cam.data.lens = 26
cam.data.sensor_fit = 'HORIZONTAL'
bpy.context.scene.camera = cam

sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.samples = 128
sc.cycles.use_denoising = False
sc.cycles.device = 'CPU'
sc.render.resolution_x = 1600
sc.render.resolution_y = 900
sc.view_settings.view_transform = 'Filmic' if 'Filmic' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Standard'
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
