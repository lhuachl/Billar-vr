"""
Tablero del menú principal: una tabla de lotería de madera con marco, cuatro tachuelas de latón y una repisa
donde se apoyan las 7 cartas de la campaña. 1.34 x 1.06 m. Origen en el centro de la cara trasera;
el frente mira hacia -Y (= +Z en Unity; en Unity se gira 180° para que mire al jugador).
Medidas del canvas (Unity, 1 px = 1 mm, centro del tablero = 0,0):
  - repisa: cara superior a +0.055 m (las cartas, de 225 mm de alto, apoyan con su borde inferior en +57 mm)
  - superficie del tablero a 0.02 m del origen; marco hasta 0.04; repisa hasta 0.075
"""
import importlib, sys, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bmesh
from mathutils import Vector

bb.clear_scene()
M = {
    "tabla": bb.material("Tablero_Nogal", (0.36, 0.21, 0.11), roughness=0.6),
    "marco": bb.material("Tablero_Marco", (0.22, 0.12, 0.06), roughness=0.5),
    "repisa": bb.material("Tablero_Repisa", (0.50, 0.31, 0.15), roughness=0.55),
    "laton": bb.material("Tablero_Laton", (0.85, 0.66, 0.3), metallic=1.0, roughness=0.35),
}
parts = []


def add(name, bm, mat, smooth=False):
    parts.append(bb.new_object(name, bm, [M[mat]], smooth=smooth))


W, H = 1.34, 1.06       # exterior
F = 0.05                # ancho del marco
T = 0.02                # grosor de la tabla
D = 0.04                # fondo del marco
add("Tabla", bb.box((W - F, T, H - F), (0, -T / 2, 0)), "tabla")
add("Marco", bb.box((W, D, F), (0, -D / 2, H / 2 - F / 2), bevel=0.008), "marco")
add("Marco", bb.box((W, D, F), (0, -D / 2, -H / 2 + F / 2), bevel=0.008), "marco")
add("Marco", bb.box((F, D, H - 2 * F), (-W / 2 + F / 2, -D / 2, 0), bevel=0.008), "marco")
add("Marco", bb.box((F, D, H - 2 * F), (W / 2 - F / 2, -D / 2, 0), bevel=0.008), "marco")
# Repisa de las cartas: tabla con un labio delante para que no se caigan.
RW, RT = W - 2 * F - 0.02, 0.022
add("Repisa", bb.box((RW, 0.055, RT), (0, -T - 0.0275, 0.055 - RT / 2), bevel=0.005), "repisa")
add("Labio", bb.box((RW, 0.01, 0.018), (0, -T - 0.05, 0.055 + 0.006), bevel=0.003), "repisa")
# Escuadras bajo la repisa.
for x in (-0.5, 0.5):   # solo en los extremos: la del centro taparía la primera fila del menú
    add("Escuadra", bb.box((0.018, 0.045, 0.05), (x, -T - 0.0225, 0.055 - RT - 0.025), bevel=0.003), "repisa")
# Tachuelas de latón en las esquinas del marco.
for sx in (-1, 1):
    for sz in (-1, 1):
        c = bb.lathe([(0, 0.011), (0.004, 0.011), (0.007, 0.0)], segments=12, axis='Y')
        bmesh.ops.scale(c, vec=Vector((1, -1, 1)), verts=c.verts)  # que salga hacia -Y
        bmesh.ops.reverse_faces(c, faces=c.faces)
        bmesh.ops.translate(c, vec=Vector((sx * (W / 2 - F / 2), -D, sz * (H / 2 - F / 2))), verts=c.verts)
        add("Tachuela", c, "laton", smooth=True)

tablero = bb.join_into("TableroLoteria", parts)
print("Tablero:", len(tablero.data.vertices), "vértices, dims", tuple(round(d, 3) for d in tablero.dimensions))
print(bb.save_and_export("TableroLoteria", "UI", group="UI"))
