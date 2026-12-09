"""
Pingüino rival (niveles del bar ártico): el pingüino decorativo de bar_artico.blend escalado a ~1.30 m,
con rig rígido por piezas y animaciones Idle, Walk, Aim, Celebrate y Angry (30 fps).
Mira hacia -Y de Blender (= +Z en Unity); origen en el suelo entre las patas.
"""
import importlib, sys, os, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
import rig_util as ru
importlib.reload(bb)
importlib.reload(ru)
import bpy
import bmesh
from mathutils import Vector, Matrix

SRC = r"C:\Users\alex\modelos-3d\bar_artico.blend"
ALTO = 1.30

bb.clear_scene()
ru.clear_actions()
with bpy.data.libraries.load(SRC, link=False) as (df, dt):
    dt.objects = ["Art_Pinguino_A"]
src = dt.objects[0]
bpy.context.scene.collection.objects.link(src)
bpy.ops.object.select_all(action='DESELECT')
src.select_set(True)
bpy.context.view_layer.objects.active = src
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

me = src.data
pico_idx = next(i for i, m in enumerate(me.materials) if "Pico" in m.name)
# Orientación: el eje lateral pasa por las dos aletas (las islas a media altura más alejadas del centro),
# y el pico decide cuál de los dos lados es el frente (-Y).
bm = bmesh.new()
bm.from_mesh(me)
islas, vistos = [], set()
for v in bm.verts:
    if v.index in vistos:
        continue
    pila, isla = [v], []
    vistos.add(v.index)
    while pila:
        a = pila.pop()
        isla.append(a.co.copy())
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vistos:
                vistos.add(b.index)
                pila.append(b)
    islas.append(isla)
bm.free()
zmin = min(v.co.z for v in me.vertices); zmax = max(v.co.z for v in me.vertices)
centro = sum((v.co for v in me.vertices), Vector()) / len(me.vertices)
medias = []
for isla in islas:
    c = sum(isla, Vector()) / len(isla)
    t = (c.z - zmin) / (zmax - zmin)
    if 0.3 < t < 0.75 and len(isla) < len(me.vertices) * 0.3:
        medias.append(c)
medias.sort(key=lambda c: -Vector((c.x - centro.x, c.y - centro.y)).length)
a, b = medias[0], medias[1]
lateral = Vector((a.x - b.x, a.y - b.y, 0)).normalized()
ang = -math.atan2(lateral.y, lateral.x)          # lleva el eje lateral a X
rot = Matrix.Translation(Vector((centro.x, centro.y, 0))) @ Matrix.Rotation(ang, 4, 'Z') @ Matrix.Translation(-Vector((centro.x, centro.y, 0)))
me.transform(rot)
pico = [p.center for p in me.polygons if p.material_index == pico_idx]
pico_c = sum(pico, Vector()) / len(pico)
if pico_c.y > centro.y:                          # el pico debe quedar en -Y
    me.transform(Matrix.Translation(Vector((centro.x, centro.y, 0))) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Translation(-Vector((centro.x, centro.y, 0))))
# Al suelo, centrado y a escala.
zs = [v.co.z for v in me.vertices]
xs = [v.co.x for v in me.vertices]
ys = [v.co.y for v in me.vertices]
me.transform(Matrix.Translation(Vector((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, -min(zs)))))
k = ALTO / (max(zs) - min(zs))
me.transform(Matrix.Scale(k, 4))
me.update()

# Separar en piezas sueltas para asignarlas a los huesos.
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.separate(type='LOOSE')
bpy.ops.object.mode_set(mode='OBJECT')
partes = [o for o in bpy.context.scene.objects if o.type == 'MESH']


def info(o):
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    c = sum(vs, Vector()) / len(vs)
    mn = Vector(map(min, *[(v.x, v.y, v.z) for v in vs]))
    mx = Vector(map(max, *[(v.x, v.y, v.z) for v in vs]))
    return c, mn, mx


cuerpo = max(partes, key=lambda o: len(o.data.vertices))
cc, cmn, cmx = info(cuerpo)
semiancho = (cmx.x - cmn.x) / 2
cuello = ALTO * 0.70
hombro = ALTO * 0.66

for o in partes:
    c, mn, mx = info(o)
    if o is cuerpo:
        # Cuerpo y cabeza pueden ser la misma pieza: se reparte por altura.
        vb = o.vertex_groups.new(name="Body")
        vh = o.vertex_groups.new(name="Head")
        for v in o.data.vertices:
            (vh if v.co.z > cuello else vb).add([v.index], 1.0, 'REPLACE')
    elif c.z < ALTO * 0.12:
        ru.assign_part(o, "Foot_L" if c.x > 0 else "Foot_R")
    elif c.z > cuello:
        ru.assign_part(o, "Head")
    elif abs(c.x) > semiancho * 0.6:
        ru.assign_part(o, "Flipper_L" if c.x > 0 else "Flipper_R")
    else:
        ru.assign_part(o, "Body")
    print(f"  {o.name}: centro {tuple(round(x, 2) for x in c)} -> {[g.name for g in o.vertex_groups]}")

H = ALTO
fx = semiancho * 1.02
arm = ru.make_armature("Pinguino", [
    ("Root", (0, 0, 0), (0, 0, 0.15), None),
    ("Body", (0, 0, 0.10 * H), (0, 0, cuello), "Root"),
    ("Head", (0, 0, cuello), (0, 0, H), "Body"),
    ("Flipper_L", (fx, 0, hombro), (fx * 1.05, 0, hombro - 0.28 * H), "Body"),
    ("Flipper_R", (-fx, 0, hombro), (-fx * 1.05, 0, hombro - 0.28 * H), "Body"),
    ("Foot_L", (semiancho * 0.45, 0, 0.05 * H), (semiancho * 0.45, -0.12 * H, 0.02 * H), "Root"),
    ("Foot_R", (-semiancho * 0.45, 0, 0.05 * H), (-semiancho * 0.45, -0.12 * H, 0.02 * H), "Root"),
])
pinguino = bb.join_into("Pinguino", partes)
ru.bind(pinguino, arm)
for p in pinguino.data.polygons:
    p.use_smooth = True

# --- Animaciones (rotaciones en grados en el espacio de cada hueso) ---
# Huesos verticales: X = inclinarse hacia delante, Y = girar, Z = balancearse de lado.
# Aletas (apuntan hacia abajo): Z negativo abre la izquierda hacia fuera, positivo la derecha; X negativo = hacia delante.
Z = (0, 0, 0)
ru.add_action(arm, "Idle", 60, {
    "Body": [(0, (0, 0, 3)), (30, (0, 0, -3))],
    "Head": [(0, (0, -6, 0)), (30, (0, 8, 0))],
    "Flipper_L": [(0, (0, 0, -4)), (30, (0, 0, -9))],
    "Flipper_R": [(0, (0, 0, 4)), (30, (0, 0, 9))],
})
ru.add_action(arm, "Walk", 30, {
    "Body": [(0, (0, 0, 10)), (15, (0, 0, -10))],
    "Root": [(0, Z, (0, 0, 0)), (7, Z, (0, 0.035, 0)), (15, Z, (0, 0, 0)), (22, Z, (0, 0.035, 0))],
    "Foot_L": [(0, (-25, 0, 0)), (15, (12, 0, 0))],
    "Foot_R": [(0, (12, 0, 0)), (15, (-25, 0, 0))],
    "Flipper_L": [(0, (0, 0, -18)), (15, (0, 0, -6))],
    "Flipper_R": [(0, (0, 0, 6)), (15, (0, 0, 18))],
})
ru.add_action(arm, "Aim", 30, {
    "Body": [(0, Z), (15, (18, 0, 0)), (30, (18, 0, 0))],
    "Head": [(0, Z), (15, (-12, 0, 0)), (30, (-12, 0, 0))],
    "Flipper_L": [(0, Z), (15, (-65, 0, -8)), (30, (-65, 0, -8))],
    "Flipper_R": [(0, Z), (15, (-65, 0, 8)), (30, (-65, 0, 8))],
}, loop=False)
ru.add_action(arm, "Celebrate", 24, {
    "Root": [(0, Z, (0, 0, 0)), (6, Z, (0, 0.18, 0)), (12, Z, (0, 0, 0)), (18, Z, (0, 0.12, 0))],
    "Flipper_L": [(0, (0, 0, -20)), (3, (0, 0, -75)), (9, (0, 0, -25)), (15, (0, 0, -75)), (21, (0, 0, -25))],
    "Flipper_R": [(0, (0, 0, 20)), (3, (0, 0, 75)), (9, (0, 0, 25)), (15, (0, 0, 75)), (21, (0, 0, 25))],
    "Head": [(0, (0, -10, 0)), (12, (0, 10, 0))],
})
ru.add_action(arm, "Angry", 36, {
    "Head": [(0, (0, -22, 0)), (9, (0, 22, 0)), (18, (0, -22, 0)), (27, (0, 22, 0))],
    "Body": [(0, (6, 0, 0)), (18, (6, 0, 0))],
    "Foot_L": [(0, Z), (6, (-30, 0, 0)), (12, Z), (36, Z)],
    "Foot_R": [(0, Z), (18, Z), (24, (-30, 0, 0)), (30, Z)],
    "Flipper_L": [(0, (0, 0, -3)), (18, (0, 0, -3))],
    "Flipper_R": [(0, (0, 0, 3)), (18, (0, 0, 3))],
})
arm.animation_data.action = bpy.data.actions["Idle"]
print("Pingüino:", len(pinguino.data.vertices), "vértices, alto", ALTO, "m; acciones", [a.name for a in bpy.data.actions])
print(ru.export_rigged("Pinguino", "Personajes", "Personajes"))
