"""
Bloque de hielo que envuelve una bola congelada (rareza «Bolas congeladas»).
Cubo irregular de unos 7.4 cm con aristas biseladas y algo deformado, origen en su centro
(= centro de la bola). Material translúcido azulado; Unity lo convierte en transparente en el builder.
Se guarda en Modelos3D/Props/BloqueHielo/ y se exporta a Assets/_Billar/Art/Props/.
"""
import importlib, sys, random
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bmesh
from mathutils import Vector

random.seed(11)
bb.clear_scene()

S = 0.074
bm = bb.box((S, S, S * 0.95), bevel=0.006)
bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=1, use_grid_fill=True)
# Deformación suave: el hielo no es un cubo perfecto.
for v in bm.verts:
    n = v.co.normalized()
    v.co += n * random.uniform(-0.0025, 0.0025)
    v.co.z += random.uniform(-0.001, 0.001)
# Escarcha en la base: algo más ancha abajo.
for v in bm.verts:
    if v.co.z < -S * 0.3:
        v.co.x *= 1.04
        v.co.y *= 1.04

hielo = bb.material("Hielo", (0.78, 0.92, 1.0), roughness=0.08, alpha=0.45)
grieta = bb.material("Hielo_Grieta", (0.95, 0.98, 1.0), roughness=0.3, alpha=0.8)
for f in bm.faces:
    f.material_index = 1 if random.random() < 0.12 else 0

ob = bb.new_object("BloqueHielo", bm, [hielo, grieta], smooth=False)
bb.smooth_by_angle(ob, 40)
print(bb.save_and_export("BloqueHielo", "Props", preview=True, group="Props"))
