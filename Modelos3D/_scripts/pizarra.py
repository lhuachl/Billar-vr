"""
Pizarra del marcador: marco de madera, superficie de pizarra, repisa con tizas y borrador.
Origen en el plano de la pared (centro de la pizarra); el frente mira hacia -Y (= +Z en Unity).
La superficie útil mide 1.30 x 0.68 m (coincide con el canvas del marcador en Unity) y está a 2 cm de la pared.
"""
import importlib, sys, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bmesh
from mathutils import Vector, Matrix

bb.clear_scene()
M = {
    "marco": bb.material("Pizarra_Marco", (0.34, 0.19, 0.09), roughness=0.55),
    "superficie": bb.material("Pizarra_Superficie", (0.13, 0.16, 0.14), roughness=0.95),
    "tiza": bb.material("Pizarra_Tiza", (0.95, 0.94, 0.9), roughness=0.95),
    "tiza_amarilla": bb.material("Pizarra_TizaAmarilla", (0.95, 0.85, 0.35), roughness=0.95),
    "fieltro": bb.material("Pizarra_Fieltro", (0.22, 0.22, 0.24), roughness=1.0),
    "clavo": bb.material("Pizarra_Clavo", (0.5, 0.48, 0.45), metallic=1.0, roughness=0.4),
}
parts = []


def add(name, bm, mat, smooth=False):
    parts.append(bb.new_object(name, bm, [M[mat]], smooth=smooth))


W, H = 1.30, 0.68        # superficie útil
F = 0.055                # ancho del marco
D = 0.035                # fondo del marco
add("Superficie", bb.box((W, 0.02, H), (0, -0.01, 0)), "superficie")
# Marco: cuatro listones con bisel.
add("Marco", bb.box((W + 2 * F, D, F), (0, -D / 2, H / 2 + F / 2), bevel=0.006), "marco")
add("Marco", bb.box((W + 2 * F, D, F), (0, -D / 2, -H / 2 - F / 2), bevel=0.006), "marco")
add("Marco", bb.box((F, D, H), (-W / 2 - F / 2, -D / 2, 0), bevel=0.006), "marco")
add("Marco", bb.box((F, D, H), (W / 2 + F / 2, -D / 2, 0), bevel=0.006), "marco")
# Repisa para la tiza.
add("Repisa", bb.box((W * 0.9, 0.07, 0.018), (0, -D - 0.03, -H / 2 - F + 0.009), bevel=0.004), "marco")
add("Labio", bb.box((W * 0.9, 0.008, 0.02), (0, -D - 0.064, -H / 2 - F + 0.025), bevel=0.002), "marco")
# Tizas y borrador.
ytop = -H / 2 - F + 0.018
for (x, mat) in ((-0.35, "tiza"), (-0.28, "tiza_amarilla"), (0.42, "tiza")):
    t = bb.lathe([(0, 0.0055), (0.07, 0.0055)], segments=8, axis='X')
    bmesh.ops.translate(t, vec=Vector((x - 0.035, -D - 0.03, ytop + 0.0055)), verts=t.verts)
    add("Tiza", t, mat, smooth=True)
add("Borrador", bb.box((0.13, 0.05, 0.018), (0.15, -D - 0.032, ytop + 0.009), bevel=0.003), "fieltro")
add("BorradorTapa", bb.box((0.13, 0.05, 0.016), (0.15, -D - 0.032, ytop + 0.026), bevel=0.004), "marco")
# Clavos de los que cuelga.
for x in (-0.45, 0.45):
    c = bb.lathe([(0, 0.006), (0.012, 0.006), (0.014, 0.0)], segments=8, axis='Y')
    bmesh.ops.scale(c, vec=Vector((1, -1, 1)), verts=c.verts)  # que salga hacia -Y
    bmesh.ops.reverse_faces(c, faces=c.faces)
    bmesh.ops.translate(c, vec=Vector((x, -D, H / 2 + F * 0.5)), verts=c.verts)
    add("Clavo", c, "clavo", smooth=True)

pizarra = bb.join_into("Pizarra", parts)
print("Pizarra:", len(pizarra.data.vertices), "vértices")
print(bb.save_and_export("Pizarra", "Scoreboard"))
