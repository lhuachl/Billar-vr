"""
Rival del bar: vaquero estilizado low-poly (~1.85 m con sombrero), con rig rígido por piezas y
animaciones Idle, Walk, Aim, Celebrate y Angry (30 fps).
Origen en el suelo entre los pies; mira hacia -Y de Blender (= +Z en Unity).
Brazos hacia delante como si sujetara el taco a la altura de la cadera.

Variantes (variable global VARIANTE antes de ejecutar el script):
  "Tex"          vaquero con sombrero (niveles del bar)
  "TexGolfista"  el mismo con gorra plana, chaleco verde y pantalón beige (nivel del minigolf)
"""
import importlib, sys, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
import rig_util as ru
importlib.reload(bb)
importlib.reload(ru)
import bpy
import bmesh
from mathutils import Vector, Matrix

VARIANTE = globals().get("VARIANTE", "Tex")
GOLF = VARIANTE == "TexGolfista"

bb.clear_scene()
ru.clear_actions()
MAT = {
    "piel": bb.material("Rival_Piel", (0.84, 0.62, 0.48), roughness=0.6),
    "camisa": bb.material("Rival_Camisa", (0.93, 0.93, 0.9) if GOLF else (0.82, 0.77, 0.66), roughness=0.8),
    "chaleco": bb.material("Rival_Chaleco", (0.16, 0.42, 0.24) if GOLF else (0.33, 0.18, 0.09), roughness=0.55),
    "vaquero": bb.material("Rival_Vaquero", (0.76, 0.68, 0.52) if GOLF else (0.14, 0.21, 0.37), roughness=0.85),
    "cinturon": bb.material("Rival_Cinturon", (0.12, 0.07, 0.04), roughness=0.5),
    "hebilla": bb.material("Rival_Hebilla", (0.85, 0.68, 0.32), metallic=1.0, roughness=0.3),
    "bota": bb.material("Rival_Bota", (0.92, 0.9, 0.86) if GOLF else (0.26, 0.13, 0.06), roughness=0.45),
    "sombrero": bb.material("Rival_Sombrero", (0.46, 0.4, 0.32) if GOLF else (0.38, 0.25, 0.14), roughness=0.75),
    "cinta": bb.material("Rival_Cinta", (0.10, 0.07, 0.05), roughness=0.6),
    "panuelo": bb.material("Rival_Panuelo", (0.92, 0.76, 0.2) if GOLF else (0.70, 0.10, 0.09), roughness=0.8),
    "pelo": bb.material("Rival_Pelo", (0.22, 0.13, 0.07), roughness=0.8),
    "ojo": bb.material("Rival_Ojo", (0.03, 0.03, 0.03), roughness=0.2),
}
parts = []


def add(name, bm, mat, smooth=True):
    ob = bb.new_object(name, bm, [MAT[mat]], smooth=smooth)
    parts.append(ob)
    return ob


def loft(rings, seg=16, cap_top=True, cap_bottom=True):
    """rings = [(z, rx, ry, cx, cy), ...] de abajo arriba; secciones elípticas."""
    bm = bmesh.new()
    loops = []
    for (z, rx, ry, cx, cy) in rings:
        loops.append([bm.verts.new((cx + math.cos(2 * math.pi * s / seg) * rx,
                                    cy + math.sin(2 * math.pi * s / seg) * ry, z)) for s in range(seg)])
    for i in range(len(loops) - 1):
        for s in range(seg):
            bm.faces.new((loops[i][s], loops[i][(s + 1) % seg], loops[i + 1][(s + 1) % seg], loops[i + 1][s]))
    if cap_bottom:
        bm.faces.new(list(reversed(loops[0])))
    if cap_top:
        bm.faces.new(loops[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def limb(p0, p1, r0, r1, seg=10):
    """Cilindro troncocónico de p0 a p1."""
    p0, p1 = Vector(p0), Vector(p1)
    axis = (p1 - p0)
    length = axis.length
    bm = bb.lathe([(0, r0), (length, r1)], segments=seg, axis='Z')
    rot = axis.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation(p0) @ rot, verts=bm.verts)
    return bm


def sphere(center, r, scale=(1, 1, 1), seg=16, rings=10):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=r)
    bmesh.ops.scale(bm, vec=Vector(scale), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(center), verts=bm.verts)
    return bm


# --- Piernas y botas ---
for sx in (-1, 1):
    x = 0.1 * sx
    add("Pierna", limb((x, 0.0, 0.27), (x * 0.95, 0.0, 0.90), 0.062, 0.088), "vaquero")
    add("CanaBota", limb((x, 0.0, 0.05), (x, 0.0, 0.32), 0.058, 0.066), "bota")
    add("Bota", bb.box((0.115, 0.27, 0.085), (x, -0.045, 0.0425), bevel=0.02), "bota", smooth=False)
    add("Tacon", bb.box((0.1, 0.06, 0.04), (x, 0.07, 0.02)), "bota", smooth=False)

# --- Cadera, cinturón y hebilla ---
add("Cadera", loft([(0.84, 0.165, 0.11, 0, 0), (0.93, 0.17, 0.115, 0, 0)]), "vaquero")
add("Cinturon", loft([(0.905, 0.178, 0.123, 0, 0), (0.955, 0.178, 0.123, 0, 0)]), "cinturon")
add("Hebilla", bb.box((0.07, 0.015, 0.05), (0, -0.125, 0.93), bevel=0.005), "hebilla", smooth=False)

# --- Torso (camisa) ---
add("Torso", loft([
    (0.93, 0.165, 0.11, 0, 0),
    (1.10, 0.175, 0.12, 0, -0.005),
    (1.30, 0.205, 0.125, 0, 0),
    (1.40, 0.200, 0.115, 0, 0.005),
    (1.45, 0.120, 0.080, 0, 0.01),
]), "camisa")

# --- Chaleco: la misma silueta algo más ancha, abierto por delante ---
vest = loft([
    (0.97, 0.178, 0.122, 0, 0),
    (1.10, 0.186, 0.131, 0, -0.005),
    (1.30, 0.214, 0.134, 0, 0),
    (1.39, 0.207, 0.123, 0, 0.005),
], seg=20, cap_top=False, cap_bottom=False)
abrir = [f for f in vest.faces if f.calc_center_median().y < -0.07 and abs(f.calc_center_median().x) < 0.05]
bmesh.ops.delete(vest, geom=abrir, context='FACES')
bmesh.ops.solidify(vest, geom=list(vest.faces), thickness=0.008)
add("Chaleco", vest, "chaleco")

# --- Brazos (sujetando el taco a la cadera) ---
hombro_d, codo_d, mano_d = (0.215, 0.0, 1.37), (0.25, -0.10, 1.13), (0.12, -0.30, 1.02)
hombro_i, codo_i, mano_i = (-0.215, 0.0, 1.37), (-0.22, -0.17, 1.17), (-0.05, -0.43, 1.07)
for (h, c, m) in ((hombro_d, codo_d, mano_d), (hombro_i, codo_i, mano_i)):
    add("Hombro", sphere(h, 0.062, seg=12, rings=8), "camisa")
    add("Brazo", limb(h, c, 0.058, 0.048), "camisa")
    add("Codo", sphere(c, 0.048, seg=10, rings=6), "camisa")
    add("Antebrazo", limb(c, m, 0.046, 0.036), "camisa")
    add("Mano", sphere(m, 0.042, scale=(1, 1.15, 0.9), seg=10, rings=7), "piel")

# --- Cuello, pañuelo y cabeza ---
add("Cuello", limb((0, 0.01, 1.42), (0, 0.01, 1.53), 0.052, 0.050), "piel")
add("Panuelo", loft([(1.455, 0.068, 0.062, 0, 0.005), (1.495, 0.064, 0.058, 0, 0.005)]), "panuelo")
pico = bmesh.new()
a, b, c = pico.verts.new((-0.05, -0.058, 1.475)), pico.verts.new((0.05, -0.058, 1.475)), pico.verts.new((0, -0.075, 1.39))
pico.faces.new((a, b, c))
bmesh.ops.solidify(pico, geom=list(pico.faces), thickness=0.01)
add("PicoPanuelo", pico, "panuelo", smooth=False)

add("Cabeza", sphere((0, 0.0, 1.635), 0.112, scale=(0.95, 1.0, 1.12), seg=20, rings=12), "piel")
add("Nariz", sphere((0, -0.108, 1.625), 0.022, scale=(0.9, 1.0, 1.2), seg=8, rings=6), "piel")
for sx in (-1, 1):
    add("Ojo", sphere((0.038 * sx, -0.098, 1.665), 0.011, seg=8, rings=6), "ojo")
    add("Ceja", bb.box((0.035, 0.012, 0.009), (0.04 * sx, -0.102, 1.69), bevel=0.003), "pelo", smooth=False)
    add("Oreja", sphere((0.105 * sx, 0.005, 1.635), 0.022, scale=(0.5, 1.0, 1.3), seg=8, rings=6), "piel")
bigote = bb.box((0.085, 0.02, 0.018), (0, -0.112, 1.592), bevel=0.007)
add("Bigote", bigote, "pelo")
add("Patillas", loft([(1.6, 0.108, 0.1, 0, 0.012), (1.70, 0.111, 0.104, 0, 0.012)], seg=16, cap_top=False, cap_bottom=False), "pelo")

# --- Sombrero vaquero: ala curvada hacia arriba en los lados, copa con hendidura ---
def sombrero_vaquero():
    ala = bmesh.new()
    seg, anillos = 28, 5
    verts = []
    for k in range(anillos + 1):
        r = 0.105 + (0.245 - 0.105) * k / anillos
        fila = []
        for s in range(seg):
            ang = 2 * math.pi * s / seg
            x, y = math.cos(ang) * r, math.sin(ang) * r * 1.08
            lado = (abs(x) / 0.245) ** 2
            z = 1.745 + 0.055 * lado * (k / anillos) - 0.012 * (abs(y) / 0.26) * (k / anillos)
            fila.append(ala.verts.new((x, y, z)))
        verts.append(fila)
    for k in range(anillos):
        for s in range(seg):
            ala.faces.new((verts[k][s], verts[k][(s + 1) % seg], verts[k + 1][(s + 1) % seg], verts[k + 1][s]))
    bmesh.ops.solidify(ala, geom=list(ala.faces), thickness=0.01)
    add("AlaSombrero", ala, "sombrero")
    copa = loft([
        (1.735, 0.112, 0.128, 0, 0),
        (1.80, 0.108, 0.122, 0, 0),
        (1.865, 0.095, 0.110, 0, 0),
        (1.885, 0.070, 0.085, 0, 0),
    ], seg=20, cap_top=True)
    # Hendidura: bajar el centro de la tapa.
    tapa = [v for v in copa.verts if v.co.z > 1.88]
    centro = bmesh.ops.poke(copa, faces=[f for f in copa.faces if all(v in tapa for v in f.verts)])
    for v in centro["verts"]:
        v.co.z = 1.855
    add("CopaSombrero", copa, "sombrero")
    add("CintaSombrero", loft([(1.745, 0.116, 0.132, 0, 0), (1.775, 0.114, 0.130, 0, 0)], seg=20), "cinta")


# --- Gorra plana de golf: copa baja inclinada hacia delante y visera corta ---
def gorra_plana():
    copa = loft([
        (1.715, 0.118, 0.13, 0, 0.0),
        (1.765, 0.122, 0.14, 0, -0.012),
        (1.795, 0.10, 0.125, 0, -0.022),
        (1.81, 0.06, 0.08, 0, -0.03),
    ], seg=22, cap_top=True)
    add("CopaGorra", copa, "sombrero")
    visera = bmesh.new()
    pts = []
    for s in range(13):
        a = math.pi + math.pi * s / 12            # semicírculo delantero (-Y)
        pts.append((math.cos(a) * 0.115, math.sin(a) * 0.075 - 0.10))
    fila_in = [visera.verts.new((x * 0.95, -0.10 + (y + 0.10) * 0.2, 1.722)) for (x, y) in pts]
    fila_out = [visera.verts.new((x, y, 1.712)) for (x, y) in pts]
    for i in range(len(pts) - 1):
        visera.faces.new((fila_in[i], fila_in[i + 1], fila_out[i + 1], fila_out[i]))
    bmesh.ops.solidify(visera, geom=list(visera.faces), thickness=0.008)
    add("ViseraGorra", visera, "sombrero")
    add("BotonGorra", bb.lathe([(1.808, 0.012), (1.82, 0.0)], segments=8, axis='Z'), "cinta")


if GOLF:
    gorra_plana()
else:
    sombrero_vaquero()

# ======================================================================= Rig
# Cada pieza va entera a un hueso. Lado: _L = +X (izquierda del personaje, que mira a -Y).
def hueso_de(o):
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    c = sum(vs, Vector()) / len(vs)
    lado = "_L" if c.x > 0 else "_R"
    n = o.name.split(".")[0]
    if n in ("Pierna", "CanaBota", "Bota", "Tacon"):
        return "Leg" + lado
    if n in ("Cadera", "Cinturon", "Hebilla"):
        return "Hips"
    if n in ("Torso", "Chaleco", "Panuelo", "PicoPanuelo"):
        return "Spine"
    if n in ("Hombro", "Brazo"):
        return "UpperArm" + lado
    if n in ("Codo", "Antebrazo", "Mano"):
        return "LowerArm" + lado
    return "Head"   # cuello, cara, pelo y sombrero


for o in parts:
    ru.assign_part(o, hueso_de(o))

hi, ci, mi = hombro_d, codo_d, mano_d          # brazo en +X
hd, cd, md = hombro_i, codo_i, mano_i          # brazo en -X
L_ = (hi, ci, mi) if hi[0] > 0 else (hd, cd, md)
R_ = (hd, cd, md) if hi[0] > 0 else (hi, ci, mi)
arm = ru.make_armature(VARIANTE, [
    ("Root", (0, 0, 0), (0, 0, 0.12), None),
    ("Hips", (0, 0, 0.84), (0, 0, 0.96), "Root"),
    ("Spine", (0, 0, 0.96), (0, 0, 1.42), "Hips"),
    ("Head", (0, 0.01, 1.43), (0, 0, 1.80), "Spine"),
    ("UpperArm_L", L_[0], L_[1], "Spine"),
    ("LowerArm_L", L_[1], L_[2], "UpperArm_L"),
    ("UpperArm_R", R_[0], R_[1], "Spine"),
    ("LowerArm_R", R_[1], R_[2], "UpperArm_R"),
    ("Leg_L", (0.1, 0, 0.9), (0.1, 0, 0.06), "Hips"),
    ("Leg_R", (-0.1, 0, 0.9), (-0.1, 0, 0.06), "Hips"),
])
rival = bb.join_into(VARIANTE, parts)
ru.bind(rival, arm)

# --- Animaciones (grados, espacio de cada hueso) ---
# Huesos verticales (Spine, Head): X = inclinarse hacia delante, Y = girar.
# Huesos que bajan (piernas, brazos): X positivo = hacia atrás, X negativo = hacia delante/arriba.
Z = (0, 0, 0)
ru.add_action(arm, "Idle", 60, {
    "Spine": [(0, (0, 0, 0)), (30, (2.5, 0, 0))],
    "Head": [(0, (0, -6, 0)), (30, (0, 6, 0))],
})
ru.add_action(arm, "Walk", 30, {
    "Leg_L": [(0, (-22, 0, 0)), (15, (22, 0, 0))],
    "Leg_R": [(0, (22, 0, 0)), (15, (-22, 0, 0))],
    "Root": [(0, Z, (0, 0, 0)), (7, Z, (0, 0.03, 0)), (15, Z, (0, 0, 0)), (22, Z, (0, 0.03, 0))],
    "Spine": [(0, (0, 4, 0)), (15, (0, -4, 0))],
    "UpperArm_L": [(0, (8, 0, 0)), (15, (-8, 0, 0))],
    "UpperArm_R": [(0, (-8, 0, 0)), (15, (8, 0, 0))],
})
ru.add_action(arm, "Aim", 30, {
    "Spine": [(0, Z), (15, (28, 0, 0)), (30, (28, 0, 0))],
    "Head": [(0, Z), (15, (-20, 0, 0)), (30, (-20, 0, 0))],
    "UpperArm_L": [(0, Z), (15, (-25, 0, 0)), (30, (-25, 0, 0))],
    "UpperArm_R": [(0, Z), (15, (-10, 0, 0)), (30, (-10, 0, 0))],
}, loop=False)
ru.add_action(arm, "Celebrate", 30, {
    "Root": [(0, Z, (0, 0, 0)), (8, Z, (0, 0.12, 0)), (15, Z, (0, 0, 0)), (23, Z, (0, 0.08, 0))],
    # Brazos en V: direcciones en el espacio del armature (+X = izquierda del personaje, +Z = arriba).
    "UpperArm_L": [(0, ru.rot_hacia(arm, "UpperArm_L", (0.45, -0.1, 0.89))), (15, ru.rot_hacia(arm, "UpperArm_L", (0.55, -0.05, 0.83)))],
    "UpperArm_R": [(0, ru.rot_hacia(arm, "UpperArm_R", (-0.45, -0.1, 0.89))), (15, ru.rot_hacia(arm, "UpperArm_R", (-0.55, -0.05, 0.83)))],
    "LowerArm_L": [(0, ru.rot_hacia(arm, "LowerArm_L", ru.rest_dir(arm, "UpperArm_L")))],
    "LowerArm_R": [(0, ru.rot_hacia(arm, "LowerArm_R", ru.rest_dir(arm, "UpperArm_R")))],
    "Head": [(0, (-10, 0, 0)), (15, (-15, 0, 0))],
})
ru.add_action(arm, "Angry", 36, {
    "Head": [(0, (0, -20, 0)), (9, (0, 20, 0)), (18, (0, -20, 0)), (27, (0, 20, 0))],
    "Spine": [(0, (6, 0, 0)), (18, (6, 0, 0))],
    "Leg_L": [(0, Z), (6, (-18, 0, 0)), (12, Z), (36, Z)],
    "LowerArm_L": [(0, (-55, 0, 0)), (18, (-60, 0, 0))],
    "LowerArm_R": [(0, (-55, 0, 0)), (18, (-60, 0, 0))],
})
arm.animation_data.action = bpy.data.actions["Idle"]
alto = max((rival.matrix_world @ Vector(v)).z for v in rival.bound_box)
print(VARIANTE + ":", len(rival.data.vertices), "vértices, alto", round(alto, 3), "m; acciones", [a.name for a in bpy.data.actions])
print(ru.export_rigged(VARIANTE, "Personajes", "Personajes"))
