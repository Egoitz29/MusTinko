"""MANOS TINKO (variante D) PARA TUS CARTAS EN PRIMERA PERSONA, sin posar nada a mano.
Como la maqueta Docs/Renders/brazos_v4_primera.png: cada mano agarra su carta de fuera por el borde, abajo, con la
palma y los tres dedos gordos por detras y el pulgar gordo por delante pisando la carta. De la muneca baja el
antebrazo de piel hasta el rodete de la manga remangada, y la manga sigue hacia ti hasta salir de la pantalla por
las esquinas de abajo. Se exporta a Assets/Resources/Manos/ManosCartas.fbx con los vacios Ref_* que usa PoseManosMus.

Uso (sin abrir Blender):
  blender -b --python Herramientas/Blender/manos_tinko_d.py -- <ruta del FBX de salida> [vista_previa.png]

Unidades: 1 = el alto de una carta. Ejes: X a tu derecha, Z hacia arriba (por donde suben las cartas), -Y hacia ti.
Materiales: "Piel" (se pinta con tu tono de piel), "Manga" (el color de tu Tinko) y "MangaRodete" (el rodete, que el
juego pinta algo mas oscuro que la manga).
Cada mano son bolas, elipsoides y capsulas fundidas en una sola malla blandita (remallado por voxeles y suavizado).
"""
import bpy, sys, math
from mathutils import Vector, Matrix, Quaternion

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
SALIDA = args[0] if args else None
PREVIA = args[1] if len(args) > 1 else None

bpy.ops.wm.read_factory_settings(use_empty=True)

# Tus cartas en la escena (CartasMano3D): 0.18 x 0.27, centros en x = -0.3, -0.1, 0.1, 0.3, giradas 15 y 5 grados
# con la parte de arriba hacia fuera. Ref_Origen es la media de los bordes de abajo.
ALTO_ESCENA = 0.27
ANCHO = 0.18 / ALTO_ESCENA
CARTAS = [(-0.3, 15.0), (-0.1, 5.0), (0.1, -5.0), (0.3, -15.0)]   # giro en Y de Blender: + = arriba hacia la izquierda
MEDIA_ABAJO = sum(0.5 * math.cos(math.radians(a)) for _, a in CARTAS) / 4

# La camara del jugador mirando sus cartas (sale de Unity: Mus TINKO > Manos > 1. Exportar referencia).
CAMARA_POS = Vector((0, -2.00617, -0.12675))
CAMARA_DELANTE = Vector((0, 0.95578, 0.29409)).normalized()
CAMARA_ARRIBA = Vector((0, -0.29409, 0.95578)).normalized()
CAMARA_DERECHA = CAMARA_DELANTE.cross(CAMARA_ARRIBA).normalized()
if CAMARA_DERECHA.x < 0:
    CAMARA_DERECHA = -CAMARA_DERECHA
CAMARA_FOV = 70                 # vertical
PANTALLA = (1600, 761)
TAN_V = math.tan(math.radians(CAMARA_FOV) * 0.5)
TAN_H = TAN_V * PANTALLA[0] / PANTALLA[1]

HACIA_TI = Vector((0, -1, 0))


def en_pantalla(sx, sy, distancia):
    """El punto que se ve en (sx, sy) de la pantalla (-1..1, +1 = derecha / arriba) a esa distancia de la camara."""
    return (CAMARA_POS + CAMARA_DELANTE * distancia + CAMARA_DERECHA * (sx * TAN_H * distancia)
            + CAMARA_ARRIBA * (sy * TAN_V * distancia))


def carta(i):
    x, a = CARTAS[i]
    r = math.radians(a)
    arriba = Vector((-math.sin(r), 0, math.cos(r)))
    derecha = Vector((math.cos(r), 0, math.sin(r)))
    centro = Vector((x / ALTO_ESCENA, 0, MEDIA_ABAJO))
    return centro, derecha, arriba


def material(nombre, color):
    m = bpy.data.materials.new(nombre)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    bsdf = m.node_tree.nodes['Principled BSDF']
    bsdf.inputs['Base Color'].default_value = (*[c ** 2.2 for c in color], 1)
    bsdf.inputs['Roughness'].default_value = 0.55
    return m


M_PIEL = material('Piel', (1.0, 0.86, 0.72))
M_MANGA = material('Manga', (0.93, 0.52, 0.45))
M_RODETE = material('MangaRodete', (0.72, 0.36, 0.33))


def en_plano(p, lado, hueco):
    """Lleva p al plano de las cartas (y = 0) y lo separa: lado +1 = por detras (+Y), -1 = por delante, hacia ti."""
    return Vector((p.x, 0, p.z)) + Vector((0, lado * hueco, 0))


class Blandito:
    """Bolas, elipsoides y capsulas que se funden en una sola malla, como plastilina. Radios de verdad."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.piezas = []

    def elipsoide(self, p, tam, giro=Quaternion()):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=1.0, location=p)
        ob = bpy.context.object
        ob.rotation_mode = 'QUATERNION'
        ob.rotation_quaternion = giro
        ob.scale = tam
        self.piezas.append(ob)

    def bola(self, p, r):
        self.elipsoide(p, (r, r, r))

    def capsula(self, a, b, r, r_b=None):
        r_b = r if r_b is None else r_b
        self.bola(a, r)
        self.bola(b, r_b)
        bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=r, radius2=r_b, depth=(b - a).length, location=(a + b) * 0.5)
        ob = bpy.context.object
        ob.rotation_mode = 'QUATERNION'
        ob.rotation_quaternion = Vector((0, 0, 1)).rotation_difference((b - a).normalized())
        self.piezas.append(ob)

    def a_malla(self, mat, voxel=0.008, suavizado=10, ratio=0.15):
        bpy.ops.object.select_all(action='DESELECT')
        for ob in self.piezas:
            ob.select_set(True)
        bpy.context.view_layer.objects.active = self.piezas[0]
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        bpy.ops.object.join()
        ob = bpy.context.view_layer.objects.active
        ob.name = self.nombre
        r = ob.modifiers.new('Junta', 'REMESH')
        r.mode = 'VOXEL'
        r.voxel_size = voxel
        bpy.ops.object.modifier_apply(modifier=r.name)
        s = ob.modifiers.new('Blando', 'CORRECTIVE_SMOOTH')
        s.iterations = suavizado
        s.use_only_smooth = True
        bpy.ops.object.modifier_apply(modifier=s.name)
        d = ob.modifiers.new('Menos', 'DECIMATE')   # menos poligonos para el movil
        d.ratio = ratio
        bpy.ops.object.modifier_apply(modifier=d.name)
        ob.data.materials.clear()
        ob.data.materials.append(mat)
        bpy.ops.object.shade_smooth()
        return ob


def tubo(nombre, a, b, r, mat, lados=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=r, depth=(b - a).length, location=(a + b) * 0.5)
    ob = bpy.context.object
    ob.name = nombre
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = Vector((0, 0, 1)).rotation_difference((b - a).normalized())
    ob.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return ob


def rodete(nombre, centro, eje, r_mayor, r_menor, mat):
    bpy.ops.mesh.primitive_torus_add(major_radius=r_mayor, minor_radius=r_menor, major_segments=32, minor_segments=14,
                                     location=centro)
    ob = bpy.context.object
    ob.name = nombre
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(eje.normalized())
    ob.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return ob


# ---------- Las dos manos ----------
# Medidas de la maqueta (brazos_v4_primera.png), en altos de carta.
PALMA = (0.23, 0.11, 0.23)      # semiejes: hacia fuera, grueso, hacia arriba
R_DEDO = 0.085
R_PULGAR = 0.105
R_MUNECA = 0.16
R_ANTEBRAZO = 0.19
HUECO = 0.008                   # lo que se separa la piel de la carta (que no la atraviese)
DETRAS, DELANTE = 1, -1

# Donde queda el rodete en tu pantalla (x hacia fuera, y hacia arriba, -1..1) y a que distancia de la camara;
# y por donde sale la manga de la pantalla.
RODETE_PANTALLA = (0.74, -0.92, 1.2)
MANGA_SALE = (1.15, -1.35, 0.85)

for lado, nombre in ((1, 'Derecha'), (-1, 'Izquierda')):
    centro, derecha_c, arriba = carta(3 if lado > 0 else 0)
    afuera = derecha_c * lado
    abajo_c = centro - arriba * 0.5
    # Donde agarra: el borde de fuera de la carta, en su cuarto de abajo.
    borde = abajo_c + afuera * (ANCHO * 0.5) + arriba * 0.25

    m = Blandito('Mano' + nombre)

    # Palma por detras, asomando por fuera del borde (se ve su canto junto a la carta, como en la maqueta).
    palma = en_plano(borde + afuera * 0.19 - arriba * 0.05, DETRAS, PALMA[1] * 0.55)
    giro_palma = Matrix((afuera, Vector((0, 1, 0)), arriba)).transposed().to_quaternion()
    m.elipsoide(palma, PALMA, giro_palma)

    # Tres dedos gordos por detras de la carta, hacia dentro y pegados a ella.
    for dz, largo in ((0.15, 0.2), (0.0, 0.24), (-0.15, 0.19)):
        a = en_plano(palma - afuera * 0.17 + arriba * dz, DETRAS, R_DEDO + HUECO)
        b = en_plano(a - afuera * largo + arriba * 0.02, DETRAS, R_DEDO * 0.95 + HUECO)
        m.capsula(a, b, R_DEDO, R_DEDO * 0.95)

    # Pulgar gordo: sale del canto de la palma, rodea el borde y se apoya en la cara de la carta apuntando hacia
    # dentro y algo hacia arriba (lejos del numero de la esquina de arriba).
    p0 = en_plano(borde + afuera * 0.17 - arriba * 0.1, DELANTE, 0.03)
    p1 = en_plano(borde + afuera * 0.05 - arriba * 0.03, DELANTE, R_PULGAR + HUECO)
    p2 = en_plano(borde - afuera * 0.12 + arriba * 0.07, DELANTE, R_PULGAR * 0.85 + HUECO)
    m.capsula(p0, p1, R_PULGAR * 1.1, R_PULGAR)
    m.capsula(p1, p2, R_PULGAR, R_PULGAR * 0.9)

    # Muneca y antebrazo de piel hasta el rodete, que queda hacia la esquina de abajo de tu pantalla.
    muneca = palma + afuera * 0.02 - arriba * 0.26 + HACIA_TI * 0.1
    sx, sy, d = RODETE_PANTALLA
    remangue = en_pantalla(sx * lado, sy, d)
    dir_brazo = (remangue - muneca).normalized()
    m.capsula(palma - arriba * 0.06, muneca, R_MUNECA * 1.05, R_MUNECA)
    m.capsula(muneca, remangue, R_MUNECA, R_ANTEBRAZO)
    m.a_malla(M_PIEL)

    # El rodete de la manga remangada y la manga, que sigue hasta salir de la pantalla.
    sx, sy, d = MANGA_SALE
    fuera = en_pantalla(sx * lado, sy, d)
    dir_manga = (fuera - remangue).normalized()
    rodete('MangaRodete' + nombre, remangue + dir_manga * 0.02, dir_brazo.lerp(dir_manga, 0.5),
           R_ANTEBRAZO * 1.12, R_ANTEBRAZO * 0.5, M_RODETE)
    tubo('Manga' + nombre, remangue + dir_manga * 0.04, fuera, R_ANTEBRAZO * 1.3, M_MANGA)

for nombre, pos in (('Ref_Origen', (0, 0, 0)), ('Ref_Derecha', (1, 0, 0)), ('Ref_Arriba', (0, 0, 1)), ('Ref_HaciaTi', (0, -1, 0))):
    vacio = bpy.data.objects.new(nombre, None)
    vacio.location = pos
    bpy.context.collection.objects.link(vacio)

bpy.context.view_layer.update()

# Se congelan los giros: el FBX lleva mallas quietas.
for ob in list(bpy.data.objects):
    if ob.type != 'MESH':
        continue
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

for ob in bpy.data.objects:
    if ob.type == 'MESH':
        print('%s: %d triangulos, %s' % (ob.name, sum(len(p.vertices) - 2 for p in ob.data.polygons), tuple(round(v, 3) for v in ob.dimensions)))

if SALIDA:
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=SALIDA, use_selection=True, object_types={'MESH', 'EMPTY'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE')
    print('Exportado a ' + SALIDA)

if PREVIA:
    # Vista previa: tus cuatro cartas (con la esquina del numero) y las manos, por la camara del juego.
    m_carta = material('Carta', (0.96, 0.93, 0.86))
    m_num = material('Numero', (0.15, 0.15, 0.6))
    for i in range(4):
        c, d, a = carta(i)
        me = bpy.data.meshes.new('Carta')
        me.from_pydata([c - d * ANCHO / 2 - a / 2, c + d * ANCHO / 2 - a / 2, c + d * ANCHO / 2 + a / 2, c - d * ANCHO / 2 + a / 2], [], [(0, 1, 2, 3)])
        me.materials.append(m_carta)
        ob = bpy.data.objects.new('Carta', me)
        bpy.context.collection.objects.link(ob)
        ob.modifiers.new('Grosor', 'SOLIDIFY').thickness = 0.004
        n = c - d * (ANCHO / 2 - 0.08) + a * 0.41 + HACIA_TI * 0.003
        me = bpy.data.meshes.new('Numero')
        me.from_pydata([n - d * 0.04 - a * 0.05, n + d * 0.04 - a * 0.05, n + d * 0.04 + a * 0.05, n - d * 0.04 + a * 0.05], [], [(0, 1, 2, 3)])
        me.materials.append(m_num)
        bpy.context.collection.objects.link(bpy.data.objects.new('Numero', me))
    w = bpy.data.worlds.new('W'); bpy.context.scene.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.05, 0.035, 0.03, 1)
    bpy.ops.object.light_add(type='AREA', location=(1.5, -3, 3))
    l = bpy.context.object; l.data.energy = 900; l.data.size = 3
    l.rotation_euler = (math.radians(45), math.radians(20), 0)
    cam_datos = bpy.data.cameras.new('CamaraJugador')
    cam_datos.sensor_fit = 'VERTICAL'
    cam_datos.angle = math.radians(CAMARA_FOV)
    cam_datos.clip_start = 0.05
    cam = bpy.data.objects.new('CamaraJugador', cam_datos)
    z = -CAMARA_DELANTE
    x = CAMARA_ARRIBA.cross(z).normalized()
    y = z.cross(x)
    cam.matrix_world = Matrix.Translation(CAMARA_POS) @ Matrix((x, y, z)).transposed().to_4x4()
    bpy.context.collection.objects.link(cam)
    sc = bpy.context.scene
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = PANTALLA
    sc.render.filepath = PREVIA
    bpy.ops.render.render(write_still=True)
