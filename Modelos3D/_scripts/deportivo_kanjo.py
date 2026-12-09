"""
Deportivo de Kanjo para «La Gran Final» (entra estrellándose en el bar).
Origen: C:\\Users\\alex\\Toyota_Supra_MK4_Game.blend, usando solo sus mallas de juego LOD0.

SIN MARCAS: se quitan en Blender el emblema ovalado del morro (islas de la malla de detalles dentro de
la caja de los objetos «Toyota oval emblem» / «Toyota inner oval») y no se exporta ningún rótulo
(«Rear SUPRA badge», «Windscreen SUPRA banner lettering», «Rear plate lettering» son objetos de texto aparte
que se descartan). Se comprueba al final que no queda geometría en esas zonas.

Salida: carrocería (una malla) + 4 ruedas con el origen en su eje (Unity las hace girar).
Mira hacia -Y como el resto de modelos. Se guarda en Modelos3D/Props/DeportivoKanjo/.
"""
import importlib, sys
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy, bmesh
from mathutils import Vector, Matrix
import math

SRC = r"C:\Users\alex\Toyota_Supra_MK4_Game.blend"
MARCAS = ["Toyota oval emblem", "Toyota oval emblem.001", "Toyota inner oval",
          "Rear SUPRA badge", "Windscreen SUPRA banner lettering", "Rear plate lettering"]
RUEDAS = {"Supra_MK4_Wheel_Front_L_LOD0": "Rueda_DelanteraIzq", "Supra_MK4_Wheel_Front_R_LOD0": "Rueda_DelanteraDer",
          "Supra_MK4_Wheel_Rear_L_LOD0": "Rueda_TraseraIzq", "Supra_MK4_Wheel_Rear_R_LOD0": "Rueda_TraseraDer"}
CARROCERIA = ["Supra_MK4_Body_LOD0", "Supra_MK4_Glass_LOD0", "Supra_MK4_Details_LOD0"]

bb.clear_scene()
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
with bpy.data.libraries.load(SRC, link=False) as (df, dt):
    dt.scenes = ["WheelRoll_Loop"]
sc = dt.scenes[0]
objs = list(sc.objects)
for o in objs:
    for c in list(o.users_collection):
        c.objects.unlink(o)
    bpy.context.scene.collection.objects.link(o)
bpy.data.scenes.remove(sc)
bpy.context.scene.frame_set(1)


def caja_mundo(o, pad=0.004):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))) - Vector((pad,) * 3)
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))) + Vector((pad,) * 3)
    return mn, mx


cajas = [caja_mundo(bpy.data.objects[n]) for n in MARCAS]
dentro = lambda p, c: all(c[0][i] <= p[i] <= c[1][i] for i in range(3))

# Mallas que se quedan, con su transformación de mundo horneada (sin padres animados).
keep = CARROCERIA + list(RUEDAS)
for n in keep:
    o = bpy.data.objects[n]
    mw = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = mw
    o.animation_data_clear()
for o in list(bpy.context.scene.objects):
    if o.name not in keep:
        bpy.data.objects.remove(o, do_unlink=True)

# Quitar el emblema: islas de la malla de detalles con todos sus vértices dentro de una caja de marca.
det = bpy.data.objects["Supra_MK4_Details_LOD0"]
bm = bmesh.new()
bm.from_mesh(det.data)
bm.verts.ensure_lookup_table()
mw = det.matrix_world
visit = set()
quitar = []
for v in bm.verts:
    if v.index in visit:
        continue
    isla, pila = [], [v]
    visit.add(v.index)
    while pila:
        x = pila.pop()
        isla.append(x)
        for e in x.link_edges:
            y = e.other_vert(x)
            if y.index not in visit:
                visit.add(y.index)
                pila.append(y)
    if any(all(dentro(mw @ q.co, c) for q in isla) for c in cajas):
        quitar.extend(isla)
print("vértices de marca quitados:", len(quitar))
bmesh.ops.delete(bm, geom=quitar, context='VERTS')
bm.to_mesh(det.data)
bm.free()

# Comprobación: ninguna malla conserva vértices dentro de las cajas del emblema.
for n in keep:
    o = bpy.data.objects[n]
    resto = sum(1 for v in o.data.vertices if any(dentro(o.matrix_world @ v.co, c) for c in cajas[:3]))
    assert resto == 0, f"{n}: quedan {resto} vértices del emblema"

# Carrocería en una malla; ruedas con su origen en el centro.
body = bb.join_into("Carroceria", [bpy.data.objects[n] for n in CARROCERIA])
for src, dst in RUEDAS.items():
    w = bpy.data.objects[src]
    w.name = w.data.name = dst
    bpy.ops.object.select_all(action='DESELECT')
    w.select_set(True)
    bpy.context.view_layer.objects.active = w
    bpy.ops.object.origin_set(type='ORIGIN_GEOMETRY', center='BOUNDS')

# Girar todo para que el morro (-X en el original) mire a -Y, y apoyar en el suelo.
root = bpy.data.objects.new("DeportivoKanjo", None)
bpy.context.scene.collection.objects.link(root)
piezas = [body] + [bpy.data.objects[d] for d in RUEDAS.values()]
rot = Matrix.Rotation(math.radians(90), 4, 'Z')
for o in piezas:
    o.matrix_world = rot @ o.matrix_world
zmin = min((o.matrix_world @ Vector(c)).z for o in piezas for c in o.bound_box)
for o in piezas:
    o.location.z -= zmin
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.parent = root

# Menos polígonos para Quest: la carrocería se diezma al 60 %.
mod = body.modifiers.new("Diezmar", 'DECIMATE')
mod.ratio = 0.6
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.modifier_apply(modifier=mod.name)

total = sum(len(o.data.vertices) for o in piezas)
dims = [round(x, 2) for x in body.dimensions]
print("vértices:", total, "medidas carrocería:", dims)
print(bb.save_and_export("DeportivoKanjo", "Props", preview=True, group="Props"))
