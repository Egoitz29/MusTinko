"""Maqueta de brazos para los Tinkos: importa CORAL, le pone una mesa y monta brazos + manos en tres estilos.
Uso: blender -b --python brazos.py -- <fbx> <variante A|B|C> <salida.png> [vista: frente|primera]
"""
import bpy, sys, math
from mathutils import Vector, Matrix, Quaternion

args = sys.argv[sys.argv.index('--') + 1:]
FBX, VAR, OUT = args[0], args[1], args[2]
VISTA = args[3] if len(args) > 3 else 'frente'
POSE = args[4] if len(args) > 4 else 'cartas'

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
INCL = -18  # la parte de arriba se aleja del que las sujeta: la cara mira a sus ojos
if VISTA == 'primera':
    CENTRO_CARTAS = Vector((0.0, -0.88, 1.2))
    INCL = -45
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
    # Cara de la carta (crema con una pinta), hacia el que la sujeta
    bpy.ops.mesh.primitive_plane_add(size=1)
    f = bpy.context.object
    for v in f.data.vertices:
        x, y = v.co.x, v.co.y
        v.co = Vector((x * 0.23, 0.0036, (y + 0.5) * 0.35 + 0.01))
    f.data.materials.append(mat('CaraCarta', (0.96, 0.92, 0.84), 0.5))
    f.parent = c
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.035, depth=0.001, location=(0, 0.0042, 0.24))
    p = bpy.context.object
    p.rotation_euler = (math.radians(90), 0, 0)
    p.data.materials.append(mat('Pinta', [(0.72, 0.2, 0.16), (0.89, 0.7, 0.24), (0.17, 0.44, 0.65), (0.18, 0.42, 0.24)][k], 0.5))
    p.parent = c
    cartas += [f, p]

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

# ---------------- Montaje v2: mallas con modificador Piel (skin) + subdivision ----------------
import bmesh

def malla_skin(nombre, nodos, aristas, material, sub=2):
    """nodos: lista de (Vector, radio | (rx, ry)). Crea una malla organica de una pieza."""
    me = bpy.data.meshes.new(nombre)
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(ob)
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p, _ in nodos]
    for i, j in aristas:
        bm.edges.new((vs[i], vs[j]))
    bm.to_mesh(me); bm.free()
    mod = ob.modifiers.new('Skin', 'SKIN')
    mod.use_smooth_shade = True
    sk = me.skin_vertices[0].data
    for i, (_, r) in enumerate(nodos):
        sk[i].radius = (r, r) if isinstance(r, (int, float)) else r
        sk[i].use_root = (i == 0)
    sub_m = ob.modifiers.new('Sub', 'SUBSURF'); sub_m.levels = sub; sub_m.render_levels = sub
    me.materials.append(material)
    return ob

VISTA_N = -HACIA_TI   # lado de las cartas que ven los demas

def pegar(p, lado, hueco):
    n = HACIA_TI
    return p - n * (p - CENTRO_CARTAS).dot(n) + n * (lado * hueco)

def brazo_y_mano(lado, dedos, m_manga, m_puno, m_piel, guante=False, m_guante=None):
    manga = bpy.data.objects['TINKO_CORAL_Manga_D' if lado > 0 else 'TINKO_CORAL_Manga_I']
    afuera = Vector((lado, 0, 0))
    hombro = manga.matrix_world.translation.copy() + Vector((0, -0.04, -0.03))
    codo = Vector((lado * 0.64, BORDE_Y - 0.18, MESA_Z + 0.085))

    if POSE == 'cartas':
        muneca = pegar(CENTRO_CARTAS + Vector((lado * 0.235, 0, -0.02)), -1, 0.03)
        palma = pegar(muneca + ARRIBA * 0.085 - afuera * 0.005, -1, 0.06)
    else:
        # Manos descansando sobre la mesa, delante y algo hacia dentro.
        fwd = Vector((-lado * 0.3, -1, 0)).normalized()
        muneca = Vector((lado * 0.34, BORDE_Y - 0.36, MESA_Z + 0.06))
        palma = muneca + fwd * 0.085 + Vector((0, 0, -0.005))

    remangue = codo.lerp(muneca, 0.42)
    mitad_brazo = hombro.lerp(codo, 0.5) + Vector((0, 0, -0.02)) + afuera * 0.02
    malla_skin('Manga', [(hombro, 0.13), (mitad_brazo, 0.125), (codo, 0.115), (remangue, 0.105)],
               [(0, 1), (1, 2), (2, 3)], m_manga)
    eje_ab = (muneca - remangue).normalized()
    toro(remangue + eje_ab * 0.005, eje_ab, 0.1, 0.04, m_puno)

    mp = m_guante if guante else m_piel
    antebrazo = remangue.lerp(muneca, 0.5)
    nodos = [(remangue, 0.07), (antebrazo, 0.064), (muneca, 0.056), (palma, (0.085, 0.055))]
    aristas = [(0, 1), (1, 2), (2, 3)]
    r = 0.034 if dedos == 3 else 0.029

    def dedo(puntos, radios):
        base = len(nodos)
        for p, rr in zip(puntos, radios):
            nodos.append((p, rr))
        aristas.append((3, base))
        for k in range(len(puntos) - 1):
            aristas.append((base + k, base + k + 1))

    if POSE == 'cartas':
        alturas = [0.07, 0.02, -0.03] if dedos == 3 else [0.075, 0.035, -0.005, -0.04]
        for dz in alturas:
            nud = pegar(palma + ARRIBA * dz - afuera * 0.06, -1, 0.05)
            mid = pegar(nud - afuera * 0.055 + ARRIBA * 0.012, -1, 0.04)
            pun = pegar(mid - afuera * 0.04 - ARRIBA * 0.004, -1, 0.034)
            dedo([nud, mid, pun], [r * 1.05, r, r * 0.9])
        # Pulgar: rodea el borde de fuera de las cartas y pisa la cara, apuntando hacia dentro y arriba.
        t0 = pegar(palma - ARRIBA * 0.02 + afuera * 0.04, -1, 0.035)
        t1 = muneca.lerp(palma, 0.7) + afuera * 0.065 + ARRIBA * 0.06
        t1 = t1 - HACIA_TI * (t1 - CENTRO_CARTAS).dot(HACIA_TI)
        t2 = pegar(t1 + ARRIBA * 0.04 - afuera * 0.06, 1, 0.04)
        t3 = pegar(t2 + ARRIBA * 0.03 - afuera * 0.04, 1, 0.036)
        dedo([t0, t1, t2, t3], [0.042, 0.04, 0.036, 0.032])
    else:
        fwd = Vector((-lado * 0.3, -1, 0)).normalized()
        lado_v = Vector((0, 0, 1)).cross(fwd).normalized() * lado
        zdedo = MESA_Z + r + 0.003
        for o in (-0.048, 0.0, 0.048):
            nud = palma + fwd * 0.07 + lado_v * o; nud.z = zdedo + 0.01
            mid = nud + fwd * 0.05; mid.z = zdedo + 0.004
            pun = mid + fwd * 0.035; pun.z = zdedo
            dedo([nud, mid, pun], [r * 1.05, r, r * 0.9])
        dentro = -afuera
        t0 = palma + dentro * 0.06 + fwd * 0.01; t0.z = MESA_Z + 0.045
        t1 = t0 + dentro * 0.045 + fwd * 0.035; t1.z = MESA_Z + 0.04
        t2 = t1 + fwd * 0.035 + dentro * 0.015; t2.z = MESA_Z + 0.036
        dedo([t0, t1, t2], [0.042, 0.038, 0.033])

    malla_skin('Mano', nodos, aristas, mp)
    if guante:
        toro(muneca.lerp(remangue, 0.15), eje_ab, 0.075, 0.03, m_guante)

if POSE != 'cartas':
    for c in cartas:
        c.hide_render = True

m_manga = mat('BrazoManga', ROPA_OSC, 0.75)
m_puno = mat('Puno', tuple(c * 0.68 for c in ROPA), 0.75)
m_piel = mat('PielMano', PIEL, 0.5)
m_guante = mat('Guante', (0.97, 0.95, 0.9), 0.45)

for lado in (1, -1):
    if VAR == 'D':
        brazo_y_mano(lado, 3, m_manga, m_puno, m_piel)
    elif VAR == 'E':
        brazo_y_mano(lado, 4, m_manga, m_puno, m_piel)
    elif VAR == 'F':
        brazo_y_mano(lado, 4, m_manga, m_puno, m_piel, guante=True, m_guante=m_guante)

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
bpy.ops.object.light_add(type='POINT', location=(-0.6, 1.2, 2.4))
l = bpy.context.object; l.data.energy = 140; l.data.color = (1, 0.8, 0.55)

if VISTA == 'frente':
    cam_pos, mira = Vector((0.8, -3.05, 1.85)), Vector((0, -0.5, 1.42))
    lente = 42
else:
    # Primera persona: desde los ojos del personaje (su cabeza no se pinta).
    cam_pos, mira = Vector((0, -0.3, 1.95)), Vector((0, -1.0, 1.3))
    lente = 24
    for o in bpy.data.objects:
        p = o.parent
        while p is not None and p.name != 'TINKO_CORAL_CONTROL_CABEZA':
            p = p.parent
        cuerpo = ('Cabeza', 'Cuello', 'Poncho', 'Pierna', 'Zapato', 'Boton', 'Etiqueta', 'Manga')
        if p is not None or any(o.name.startswith('TINKO_CORAL_' + c) for c in cuerpo):
            o.hide_render = True
bpy.ops.object.camera_add(location=cam_pos)
cam = bpy.context.object
cam.rotation_mode = 'QUATERNION'
cam.rotation_quaternion = (mira - cam_pos).to_track_quat('-Z', 'Y')
cam.data.lens = lente
bpy.context.scene.camera = cam

sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.samples = 128
sc.cycles.use_denoising = False
sc.cycles.device = 'CPU'
sc.render.resolution_x = 900
sc.render.resolution_y = 900
sc.view_settings.view_transform = 'Filmic' if 'Filmic' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Standard'
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
