"""
Plano de 1 x 1 m para los efectos de confort pegados a la cámara (parpadeo y viñeta).
Visible desde -Z en Unity (como el Quad de Unity): su normal apunta a +Y de Blender (= -Z en Unity).
UVs de 0 a 1 para la textura de la viñeta.
"""
import importlib, sys
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bmesh

bb.clear_scene()
bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
v = [bm.verts.new(c) for c in ((-0.5, 0, -0.5), (0.5, 0, -0.5), (0.5, 0, 0.5), (-0.5, 0, 0.5))]
# Orden de vértices para que la normal salga hacia +Y.
f = bm.faces.new((v[0], v[3], v[2], v[1]))
f.normal_update()
if f.normal.y < 0:
    f.normal_flip()
for loop in f.loops:
    co = loop.vert.co
    loop[uv].uv = (co.x + 0.5, co.z + 0.5)
mat = bb.material("Overlay", (0, 0, 0))
ob = bb.new_object("PlanoOverlay", bm, [mat])
print("normal:", tuple(round(x, 2) for x in ob.data.polygons[0].normal))
print(bb.save_and_export("PlanoOverlay", "Overlay", preview=False))
