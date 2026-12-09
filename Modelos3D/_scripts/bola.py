"""Bola de billar: esfera UV de 2 1/4" con UVs equirectangulares (encajan con Ball_XX.png)."""
import importlib, sys
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bmesh

RADIO = 0.028575

bb.clear_scene()
bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=16, radius=RADIO, calc_uvs=True)
mat = bb.material("Bola", (0.95, 0.95, 0.92), roughness=0.15)
ob = bb.new_object("Bola", bm, [mat], smooth=True)
print("Bola:", len(ob.data.vertices), "vértices, radio", RADIO)
print(bb.save_and_export("Bola", "Balls"))
