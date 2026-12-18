"""MANOS TINKO (variante D) PARA TUS CARTAS EN PRIMERA PERSONA, sin posar nada a mano.
Construye las dos manos (3 dedos gordos por detras, pulgar por delante) con su antebrazo de piel y un trozo de manga
remangada, colocadas sobre tus cuatro cartas tal y como estan en la escena Mesamus (CartasMano3D), y las exporta a
Assets/Resources/Manos/ManosCartas.fbx con los vacios Ref_* que usa PoseManosMus.

Uso (sin abrir Blender):
  blender -b --python Herramientas/Blender/manos_tinko_d.py -- <ruta del FBX de salida> [vista_previa.png]

Unidades: 1 = el alto de una carta. Ejes: X a tu derecha, Z hacia arriba (por donde suben las cartas), -Y hacia ti.
Materiales: "Piel" (se pinta con tu tono de piel) y "Manga" (el color de tu Tinko). PoseManosMus esconde la manga y
pone en su sitio un brazo que sale de tu hombro y acaba en el rodete de la manga remangada.
"""
import bpy, bmesh, sys, math
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
SALIDA = args[0] if args else None
PREVIA = args[1] if len(args) > 1 else None

bpy.ops.wm.read_factory_settings(use_empty=True)

# Tus cartas en la escena (CartasMano3D): 0.18 x 0.27, centros en x = -0.3, -0.1, 0.1, 0.3, giradas 15 y 5 grados
# con la parte de arriba hacia fuera. Ref_Origen es la media de los bordes de abajo.
ALTO_ESCENA = 0.27
ANCHO = 0.18 / ALTO_ESCENA
CARTAS = [(-0.3, -15.0), (-0.1, -5.0), (0.1, 5.0), (0.3, 15.0)]
MEDIA_ABAJO = sum(0.5 * math.cos(math.radians(a)) for _, a in CARTAS) / 4

HACIA_TI = Vector((0, -1, 0))

def carta(i):
    x, a = CARTAS[i]
    r = math.radians(a)
    arriba = Vector((math.sin(r), 0, math.cos(r)))
    derecha = Vector((math.cos(r), 0, -math.sin(r)))
    centro = Vector((x / ALTO_ESCENA, 0, MEDIA_ABAJO))
    return centro, derecha, arriba

def material(nombre, color):
    m = bpy.data.materials.new(nombre)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*[c ** 2.2 for c in color], 1)
    return m

M_PIEL = material('Piel', (1.0, 0.85, 0.72))
M_MANGA = material('Manga', (0.92, 0.5, 0.43))

def malla_skin(nombre, nodos, aristas, mat, sub=3):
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
    me.materials.append(mat)
    return ob

def pegar(p, lado, hueco):
    """Al plano de las cartas (y = 0): lado -1 = detras (+Y), +1 = delante, hacia ti (-Y)."""
    return Vector((p.x, 0, p.z)) + HACIA_TI * (lado * hueco)

S = 1.0 / 0.37 * 1.35      # la mano de la maqueta (brazos_v4_primera.png), algo mas grande: aqui las cartas van separadas

for lado, nombre in ((1, 'Derecha'), (-1, 'Izquierda')):
    centro, derecha_c, arriba = carta(3 if lado > 0 else 0)
    afuera = derecha_c * lado
    abajo_c = centro - arriba * 0.5
    # Muneca junto al borde de fuera de la carta, abajo; la mano sube por ese borde.
    muneca = pegar(abajo_c + afuera * (ANCHO * 0.4) + arriba * 0.02, -1, 0.012 * S)
    palma = pegar(muneca + arriba * 0.085 * S - afuera * 0.005 * S, -1, 0.058 * S)

    # Antebrazo de piel hasta el rodete, hacia abajo, hacia ti y algo hacia fuera (de ahi sale tu brazo).
    dir_brazo = (afuera * 0.35 - arriba * 1.0 + HACIA_TI * 0.55).normalized()
    remangue = muneca + dir_brazo * 0.42
    r = 0.034 * S
    nodos = [(remangue, 0.064 * S), (muneca.lerp(remangue, 0.5), 0.06 * S), (muneca, 0.056 * S), (palma, (0.085 * S, 0.055 * S))]
    aristas = [(0, 1), (1, 2), (2, 3)]

    def dedo(puntos, radios):
        base = len(nodos)
        nodos.extend(zip(puntos, radios))
        aristas.append((3, base))
        aristas.extend((base + k, base + k + 1) for k in range(len(puntos) - 1))

    # Tres dedos gordos por detras de la carta, hacia dentro.
    for dz in (0.07, 0.02, -0.03):
        nud = pegar(palma + arriba * dz * S - afuera * 0.06 * S, -1, 0.05 * S)
        mid = pegar(nud - afuera * 0.05 * S + arriba * 0.012 * S, -1, 0.04 * S)
        pun = pegar(mid - afuera * 0.035 * S - arriba * 0.004 * S, -1, 0.034 * S)
        dedo([nud, mid, pun], [r * 1.05, r, r * 0.9])
    # Pulgar por delante: rodea el borde y pisa la carta abajo, lejos del numero de la esquina de arriba.
    t0 = pegar(palma - arriba * 0.02 * S + afuera * 0.04 * S, -1, 0.035 * S)
    t1 = muneca.lerp(palma, 0.7) + afuera * 0.065 * S + arriba * 0.05 * S
    t1 = Vector((t1.x, 0, t1.z))
    t2 = pegar(t1 + arriba * 0.03 * S - afuera * 0.06 * S, 1, 0.04 * S)
    t3 = pegar(t2 + arriba * 0.015 * S - afuera * 0.04 * S, 1, 0.036 * S)
    dedo([t0, t1, t2, t3], [0.034 * S, 0.031 * S, 0.028 * S, 0.025 * S])
    malla_skin('Mano' + nombre + 'Malla', nodos, aristas, M_PIEL)

    # Trozo de manga remangada: un cilindro que sale del rodete hacia el codo. En el juego se esconde, pero de el
    # se saca donde acaba tu brazo (el extremo pegado a la piel), hacia donde va y lo gordo que es.
    largo = 0.5
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.075 * S, depth=largo, location=remangue + dir_brazo * (largo * 0.5))
    manga = bpy.context.object
    manga.name = 'Manga' + nombre
    manga.rotation_mode = 'QUATERNION'
    manga.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(dir_brazo)
    manga.data.materials.append(M_MANGA)

for nombre, pos in (('Ref_Origen', (0, 0, 0)), ('Ref_Derecha', (1, 0, 0)), ('Ref_Arriba', (0, 0, 1)), ('Ref_HaciaTi', (0, -1, 0))):
    vacio = bpy.data.objects.new(nombre, None)
    vacio.location = pos
    bpy.context.collection.objects.link(vacio)

bpy.context.view_layer.update()

# Se congelan los modificadores y los giros: el FBX lleva mallas quietas.
for ob in list(bpy.data.objects):
    if ob.type != 'MESH':
        continue
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    for mod in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

if SALIDA:
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=SALIDA, use_selection=True, object_types={'MESH', 'EMPTY'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE')
    print('Exportado a ' + SALIDA)

if PREVIA:
    # Vista previa: tus cuatro cartas (blancas) y las manos, desde donde mirarias.
    m_carta = material('Carta', (0.96, 0.93, 0.86))
    for i in range(4):
        c, d, a = carta(i)
        me = bpy.data.meshes.new('Carta')
        me.from_pydata([c - d * ANCHO / 2 - a / 2, c + d * ANCHO / 2 - a / 2, c + d * ANCHO / 2 + a / 2, c - d * ANCHO / 2 + a / 2], [], [(0, 1, 2, 3)])
        me.materials.append(m_carta)
        ob = bpy.data.objects.new('Carta', me)
        bpy.context.collection.objects.link(ob)
        # la esquina con el numero (arriba a la izquierda), para ver que no se tapa
        bpy.ops.mesh.primitive_plane_add(size=0.12, location=c - d * (ANCHO / 2 - 0.09) + a * 0.4 + HACIA_TI * 0.003)
        p = bpy.context.object; p.rotation_euler = (math.radians(90), math.radians(-CARTAS[i][1]), 0)
        p.data.materials.append(material('Numero', (0.15, 0.15, 0.6)))
    for o in [o for o in bpy.data.objects if o.name.startswith('Manga')]:
        o.hide_render = True    # en el juego se cambian por tu brazo
    w = bpy.data.worlds.new('W'); bpy.context.scene.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.05, 0.035, 0.03, 1)
    bpy.ops.object.light_add(type='AREA', location=(1.5, -3, 3))
    l = bpy.context.object; l.data.energy = 900; l.data.size = 3
    l.rotation_euler = (math.radians(45), math.radians(20), 0)
    bpy.ops.object.camera_add(location=(0, -3.4, 2.0))
    cam = bpy.context.object
    cam.rotation_euler = (Vector((0, 0, 0.35)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 30
    sc = bpy.context.scene
    sc.camera = cam
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 64; sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = 1600, 900
    sc.render.filepath = PREVIA
    bpy.ops.render.render(write_still=True)
