"""
Lámpara de mesa de billar: pantalla trapezoidal verde con molduras de latón, difusor luminoso
y dos cadenas hasta el techo. Origen en el centro del difusor (cara inferior).
Las cadenas miden lo justo para llegar al techo del bar si el origen está a 1.88 m (techo a 3.25 m).
"""
import importlib, sys, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
import bmesh
from mathutils import Vector, Matrix

bb.clear_scene()
M = {
    "pantalla": bb.material("Lampara_Pantalla", (0.08, 0.32, 0.16), roughness=0.3),
    "interior": bb.material("Lampara_Interior", (0.92, 0.88, 0.78), roughness=0.6),
    "laton": bb.material("Lampara_Laton", (0.86, 0.66, 0.30), metallic=1.0, roughness=0.3),
    "difusor": bb.material("Lampara_Difusor", (1.0, 0.92, 0.75), roughness=0.4, emission=(1.0, 0.85, 0.6), emission_strength=2.0),
    "cadena": bb.material("Lampara_Cadena", (0.22, 0.19, 0.15), metallic=1.0, roughness=0.45),
}
parts = []


def add(name, bm, mat, smooth=False):
    ob = bb.new_object(name, bm, [M[mat]], smooth=smooth)
    parts.append(ob)
    return ob


L, W, H = 0.75, 0.18, 0.14   # semilargo, semiancho inferior, alto
LT, WT = 0.70, 0.11           # semilargo y semiancho superior
TECHO = 1.37                  # altura del techo sobre el origen

# --- Pantalla (caja abierta por abajo, con grosor) ---
bm = bmesh.new()
b = [bm.verts.new(v) for v in ((-L, -W, 0), (L, -W, 0), (L, W, 0), (-L, W, 0))]
t = [bm.verts.new(v) for v in ((-LT, -WT, H), (LT, -WT, H), (LT, WT, H), (-LT, WT, H))]
for i in range(4):
    bm.faces.new((b[i], b[(i + 1) % 4], t[(i + 1) % 4], t[i]))
bm.faces.new(t)
bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.008)
# La cáscara ya es cerrada: recalcular deja todas las normales hacia fuera del sólido.
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
pantalla = add("Pantalla", bm, "pantalla")
pantalla.data.materials.append(M["interior"])
# Las caras interiores (las que miran hacia dentro) en color claro.
for p in pantalla.data.polygons:
    c = Vector(p.center)
    if p.normal.dot(c - Vector((0, 0, H * 0.4))) < 0:
        p.material_index = 1

# --- Difusor luminoso ---
add("Difusor", bb.box((2 * L - 0.03, 2 * W - 0.03, 0.004), (0, 0, 0.006)), "difusor")

# --- Molduras de latón ---
for sy in (-1, 1):
    add("Moldura", bb.box((2 * L + 0.02, 0.014, 0.022), (0, sy * (W + 0.004), 0.011), bevel=0.003), "laton")
    add("MolduraSup", bb.box((2 * LT + 0.02, 0.012, 0.014), (0, sy * (WT + 0.004), H), bevel=0.002), "laton")
for sx in (-1, 1):
    add("MolduraLado", bb.box((0.014, 2 * W + 0.02, 0.022), (sx * (L + 0.004), 0, 0.011), bevel=0.003), "laton")
    add("MolduraLadoSup", bb.box((0.012, 2 * WT + 0.02, 0.014), (sx * (LT + 0.004), 0, H), bevel=0.002), "laton")

# --- Remates y anclajes ---
def sphere(center, r, seg=12, rings=8):
    s = bmesh.new()
    bmesh.ops.create_uvsphere(s, u_segments=seg, v_segments=rings, radius=r)
    bmesh.ops.translate(s, vec=Vector(center), verts=s.verts)
    return s

add("Remate", sphere((0, 0, H + 0.03), 0.028), "laton", smooth=True)
add("BaseRemate", bb.lathe([(H, 0.04), (H + 0.012, 0.03)], segments=16, axis='Z'), "laton", smooth=True)
for sx in (-1, 1):
    x = sx * 0.6
    add("Anclaje", bb.lathe([(H, 0.025), (H + 0.02, 0.012), (H + 0.03, 0.008)], segments=12, axis='Z'), "laton", smooth=True)
    parts[-1].location.x = x
    # Florón del techo
    add("Floron", bb.lathe([(TECHO - 0.03, 0.02), (TECHO - 0.012, 0.05), (TECHO, 0.055)], segments=16, axis='Z'), "laton", smooth=True)
    parts[-1].location.x = x

# --- Cadenas de eslabones ---
def eslabon(z, girado):
    """Toro aproximado: barrido de un círculo pequeño alrededor de una elipse vertical."""
    s = bmesh.new()
    seg_a, seg_b, ra, rb, alargado = 8, 4, 0.009, 0.0022, 1.6
    rings = []
    for i in range(seg_a):
        a = 2 * math.pi * i / seg_a
        cx, cz = math.cos(a) * ra, math.sin(a) * ra * alargado
        anillo = []
        for j in range(seg_b):
            bang = 2 * math.pi * j / seg_b
            nx, nz = math.cos(a), math.sin(a) * alargado
            n = Vector((nx, 0, nz)).normalized()
            p = Vector((cx, 0, cz)) + n * math.cos(bang) * rb + Vector((0, 1, 0)) * math.sin(bang) * rb
            anillo.append(s.verts.new(p))
        rings.append(anillo)
    for i in range(seg_a):
        for j in range(seg_b):
            s.faces.new((rings[i][j], rings[(i + 1) % seg_a][j], rings[(i + 1) % seg_a][(j + 1) % seg_b], rings[i][(j + 1) % seg_b]))
    m = Matrix.Translation((0, 0, z)) @ (Matrix.Rotation(math.pi / 2, 4, 'Z') if girado else Matrix())
    bmesh.ops.transform(s, matrix=m, verts=s.verts)
    return s

paso = 0.022
for sx in (-1, 1):
    cadena = bmesh.new()
    z = H + 0.04
    k = 0
    links = []
    while z < TECHO - 0.03:
        links.append(eslabon(z, k % 2 == 1))
        z += paso
        k += 1
    for e in links:
        me = bpy.data.meshes.new("tmp")
        e.to_mesh(me)
        e.free()
        cadena.from_mesh(me)
        bpy.data.meshes.remove(me)
    ob = add("Cadena", cadena, "cadena", smooth=True)
    ob.location.x = sx * 0.6

lampara = bb.join_into("LamparaMesa", parts)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
print("Lámpara:", len(lampara.data.vertices), "vértices")
print(bb.save_and_export("LamparaMesa", "Lamp"))
