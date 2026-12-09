"""
Rifle sci-fi que Kanjo usa como taco en «La Gran Final».
Origen: C:\\Users\\alex\\intento-integrador\\weapon_scifi.blend (cuerpo, mira, cargador y bayoneta).

Se colocan como el taco (Modelos3D/_scripts/taco.py): pivote en la punta de la bayoneta y el arma
extendiéndose hacia +Y de Blender (= -Z en Unity, de la punta hacia la culata), mira hacia arriba.
Se unen las piezas en una malla y se reducen polígonos para Quest.
Se guarda en Modelos3D/Props/RifleTaco/ y se exporta a Assets/_Billar/Art/Props/RifleTaco.fbx.
"""
import importlib, sys, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
from mathutils import Vector, Matrix

SRC = r"C:\Users\alex\intento-integrador\weapon_scifi.blend"
PIEZAS = {"Rifle_Body": 0.35, "Rifle_Optic": 0.4, "Rifle_Magazine": 0.6, "Rifle_Bayonet": 1.0}

bb.clear_scene()
with bpy.data.libraries.load(SRC, link=False) as (df, dt):
    dt.objects = ["WeaponRoot"] + list(PIEZAS)
for o in dt.objects:
    bpy.context.scene.collection.objects.link(o)

piezas = []
for n, ratio in PIEZAS.items():
    o = bpy.data.objects[n]
    mw = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = mw
    if ratio < 1.0:
        m = o.modifiers.new("Diezmar", 'DECIMATE')
        m.ratio = ratio
    piezas.append(o)
bpy.data.objects.remove(bpy.data.objects["WeaponRoot"], do_unlink=True)
for o in piezas:
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)

rifle = bb.join_into("RifleTaco", piezas)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# Punta de la bayoneta = vértice con mayor X; se lleva al origen y el arma se gira hacia +Y.
me = rifle.data
tip_x = max(v.co.x for v in me.vertices)
cerca = [v.co for v in me.vertices if v.co.x > tip_x - 0.01]
tip = Vector((tip_x, sum(c.y for c in cerca) / len(cerca), sum(c.z for c in cerca) / len(cerca)))
me.transform(Matrix.Rotation(math.radians(-90), 4, 'Z') @ Matrix.Translation(-tip))
me.update()

ys = [v.co.y for v in me.vertices]
print("vértices:", len(me.vertices), "largo:", round(max(ys) - min(ys), 3), "y min:", round(min(ys), 3))
print(bb.save_and_export("RifleTaco", "Props", preview=True, group="Props"))
