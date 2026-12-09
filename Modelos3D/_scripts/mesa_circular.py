"""
Mesa alternativa 1: mesa CIRCULAR con obstáculos — temática "Club inglés".

Construida como una mesa de billar tradicional, con otra paleta:
  paño burdeos, madera de nogal, herrajes de latón, bolsas de cuero coñac y diamantes de nácar.
  - Zona de juego circular de 2.14 m de diámetro (nariz de la banda a RC = 1.07 m), paño a 0.785 m
    (misma altura que la mesa normal, para el modo sentado).
  - 6 troneras repartidas por el borde (cada 60°), con bolsa de cuero colgante y embocadura de cuero.
  - Obstáculos tipo "bumper pool": un tope central grande y 6 topes pequeños de goma negra con remate
    de nogal y latón, en un anillo a 0.62 m (entre tronera y tronera).
  - Baranda de nogal con 18 diamantes de nácar, faldón con molduras y 6 patas torneadas.

Origen en el suelo, en el centro de la mesa. Las medidas útiles para la física se guardan en
Mesas/MesaCircular/MesaCircular_geometria.json (en coordenadas de Blender y de Unity).
"""
import importlib, sys, math, os, json, shutil
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

NAME = "MesaCircular"
UNITY_SUB = "MesasAlternativas"
FOLDER = os.path.join(bb.ROOT, "Mesas", NAME)     # cada mesa en su carpeta, dentro de Modelos3D/Mesas
TEXDIR = os.path.join(FOLDER, "texturas")
os.makedirs(TEXDIR, exist_ok=True)

# --- Medidas ---------------------------------------------------------------
FELT = 0.785            # altura del paño
BALL_R = 0.028575
RC = 1.07               # radio de la zona de juego (nariz de la banda)
W = 0.17                # de la nariz al borde exterior de la baranda
SEG = 192
POCKET_R = 0.070
POCKET_OFF = 0.012      # el centro de la tronera queda 1.2 cm por fuera de la nariz
POCKET_ANGLES = [k * 60.0 for k in range(6)]
BUMPER_C_R, BUMPER_C_H = 0.095, 0.05          # tope central (radio y alto de la goma)
BUMPER_R, BUMPER_H = 0.045, 0.048             # topes pequeños
BUMPER_RING = 0.62
BUMPER_ANGLES = [30.0 + 60.0 * k for k in range(6)]
LEG_R = RC + W - 0.15
TEX_HALF = RC + 0.06
SIGHT_D = 0.05 + (W - 0.03 - 0.05) / 2      # centro de la cara plana de la baranda

bb.clear_scene()

# --- Texturas y materiales (colores sRGB) ------------------------------------------
def felt_texture(n=2048, base=(0.31, 0.035, 0.06), seed=11):
    rng = np.random.default_rng(seed)
    shade = 1 + 0.07 * (bb.fbm(n, rng, 6, 4) - 0.5) + 0.08 * (rng.random((n, n)) - 0.5)
    return np.array(base)[None, None, :] * shade[..., None]


felt_img = bb.save_png(os.path.join(TEXDIR, "pano_burdeos.png"), felt_texture())
wood_img = bb.save_png(os.path.join(TEXDIR, "madera_nogal.png"),
                       bb.wood_texture(1024, (0.13, 0.065, 0.035), (0.33, 0.18, 0.09), seed=3, rings=16))
M = {
    "pano": bb.textured_material("Pano_Burdeos", felt_img, roughness=0.95),
    "banda": bb.textured_material("Banda_Burdeos", felt_img, roughness=0.95),
    "nogal": bb.textured_material("Madera_Nogal", wood_img, roughness=0.35),
    "nogal_liso": bb.material("Nogal_Oscuro", (0.12, 0.06, 0.035), roughness=0.5),
    "laton": bb.material("Laton", (0.88, 0.68, 0.32), metallic=1.0, roughness=0.3),
    "cuero": bb.material("Cuero_Conac", (0.36, 0.17, 0.07), roughness=0.55),
    "hueco": bb.material("Tronera_Interior", (0.10, 0.05, 0.025), roughness=0.7),
    "nacar": bb.material("Nacar", (0.94, 0.92, 0.86), roughness=0.2),
    "goma": bb.material("Goma_Negra", (0.03, 0.03, 0.03), roughness=0.6),
}


# --- Contornos y barridos ---------------------------------------------------------
def outline(d):
    r = RC + d
    return [(r * math.cos(2 * math.pi * i / SEG), r * math.sin(2 * math.pi * i / SEG)) for i in range(SEG)]


def sweep(profile, uv_scale=None):
    rings = [[(x, y, FELT + z) for (x, y) in outline(d)] for (d, z) in profile]
    bm, vr = bb.loft_rings(rings, closed_profile=True)
    if uv_scale:
        bb.loft_uv(bm, vr, closed_profile=True, scale=uv_scale)
    return bb.finish_solid(bm)


POCKETS = [((RC + POCKET_OFF) * math.cos(math.radians(a)), (RC + POCKET_OFF) * math.sin(math.radians(a)))
           for a in POCKET_ANGLES]


def pocket_cutters():
    return [bb.new_object("corte", bb.cylinder(POCKET_R, FELT - 0.2, FELT + 0.1, c, 48)) for c in POCKETS]


# Paño (losa con la textura), recortado por las troneras
rings = [[(x, y, FELT + z) for (x, y) in outline(0.051)] for z in (-0.03, 0.0)]
bm, vr = bb.loft_rings(rings, closed_profile=False)
bb.fan_cap(bm, vr[1], (0, 0, FELT))
bb.fan_cap(bm, vr[0], (0, 0, FELT - 0.03))
pano = bb.new_object("Pano", bb.finish_solid(bm), [M["pano"]])
bb.planar_uv(pano, TEX_HALF)
bb.boolean_cut(pano, pocket_cutters(), M["hueco"])

# Bandas: perfil con la nariz a 36 mm sobre el paño (63 % del diámetro de la bola), forradas del mismo paño
CUSHION = [(0.010, 0.0), (0.0, 0.036), (0.004, 0.044), (0.052, 0.044), (0.052, 0.0)]
bandas = bb.new_object("Bandas", sweep(CUSHION), [M["banda"]])
bb.planar_uv(bandas, TEX_HALF)
bb.boolean_cut(bandas, pocket_cutters(), M["hueco"])

# Baranda de nogal: cara plana para los diamantes y canto redondeado
RAIL = [(0.05, -0.06), (0.05, 0.046), (W - 0.03, 0.046), (W - 0.014, 0.041), (W - 0.004, 0.030),
        (W, 0.014), (W, -0.035), (W - 0.010, -0.048), (W - 0.010, -0.06)]
baranda = bb.new_object("Baranda", sweep(RAIL, uv_scale=0.6), [M["nogal"]])
bb.boolean_cut(baranda, pocket_cutters(), M["hueco"])

# Faldón con moldura arriba y abajo, y tablero de fondo
SKIRT = [(W - 0.04, -0.06), (W - 0.012, -0.06), (W - 0.012, -0.072), (W - 0.022, -0.082), (W - 0.022, -0.185),
         (W - 0.010, -0.195), (W - 0.010, -0.215), (W - 0.04, -0.215)]
faldon = bb.new_object("Faldon", sweep(SKIRT, uv_scale=0.6), [M["nogal"]])
rings = [[(x, y, FELT + z) for (x, y) in outline(W - 0.035)] for z in (-0.21, -0.19)]
bm, vr = bb.loft_rings(rings, closed_profile=False)
bb.fan_cap(bm, vr[1], (0, 0, FELT - 0.19))
bb.fan_cap(bm, vr[0], (0, 0, FELT - 0.21))
fondo = bb.new_object("Fondo", bb.finish_solid(bm), [M["nogal_liso"]])


# --- Adornos de la baranda ---------------------------------------------------------
def arc_slab(center, out_angle, r0, r1, delta, z0, z1, segs=20):
    """Arco macizo (sector de corona) alrededor de 'center', centrado en out_angle y de semiancho delta."""
    bm = bmesh.new()
    cols = []
    for k in range(segs + 1):
        phi = out_angle - delta + 2 * delta * k / segs
        cx, cy = math.cos(phi), math.sin(phi)
        cols.append([bm.verts.new((center[0] + r * cx, center[1] + r * cy, z)) for (r, z) in
                     ((r0, z0), (r0, z1), (r1, z1), (r1, z0))])
    for k in range(segs):
        a, b2 = cols[k], cols[k + 1]
        for j in range(4):
            bm.faces.new((a[j], a[(j + 1) % 4], b2[(j + 1) % 4], b2[j]))
    bm.faces.new(cols[0])
    bm.faces.new(list(reversed(cols[-1])))
    return bb.finish_solid(bm)


def rail_arc_delta(c, out, rmid, min_r):
    """Semiancho angular del arco alrededor de la tronera que queda sobre la baranda (|p| >= min_r)."""
    delta = 0.0
    for k in range(1, 400):
        phi = math.pi * k / 400
        if math.hypot(c[0] + rmid * math.cos(out + phi), c[1] + rmid * math.sin(out + phi)) < min_r:
            break
        delta = phi
    return delta


z_top = FELT + 0.046
adornos = []
# Embocadura de cuero alrededor de cada tronera (sobre la baranda) con filete de latón
for c, ang in zip(POCKETS, POCKET_ANGLES):
    out = math.radians(ang)
    d1 = rail_arc_delta(c, out, POCKET_R + 0.012, RC + 0.052)
    adornos.append(bb.new_object("Embocadura", arc_slab(c, out, POCKET_R - 0.001, POCKET_R + 0.024, d1,
                                                        z_top - 0.002, z_top + 0.004, 28), [M["cuero"]]))
    d2 = rail_arc_delta(c, out, POCKET_R + 0.027, RC + 0.052)
    adornos.append(bb.new_object("FileteEmbocadura", arc_slab(c, out, POCKET_R + 0.024, POCKET_R + 0.029, d2,
                                                              z_top - 0.002, z_top + 0.005, 28), [M["laton"]]))
# 18 diamantes de nácar (3 entre cada par de troneras)
for k in range(6):
    for j in (1, 2, 3):
        a = math.radians(POCKET_ANGLES[k] + 15.0 * j)
        bm = bmesh.new()
        L, Wd = 0.016, 0.007
        low = [bm.verts.new(v) for v in ((0, L, 0), (-Wd, 0, 0), (0, -L, 0), (Wd, 0, 0))]
        top = [bm.verts.new((v.co.x, v.co.y, 0.0012)) for v in low]
        bm.faces.new(top)
        bm.faces.new(list(reversed(low)))
        for i in range(4):
            bm.faces.new((low[i], low[(i + 1) % 4], top[(i + 1) % 4], top[i]))
        bmesh.ops.rotate(bm, verts=bm.verts, matrix=Matrix.Rotation(a, 3, 'Z'))
        r = RC + SIGHT_D
        bmesh.ops.translate(bm, vec=Vector((r * math.cos(a), r * math.sin(a), z_top)), verts=bm.verts)
        adornos.append(bb.new_object("Diamante", bb.finish_solid(bm), [M["nacar"]]))
adornos_ob = bb.join_into("Adornos", adornos)

# --- Troneras (bolsas de cuero) -------------------------------------------------------
cups = []
for (px, py) in POCKETS:
    prof = [(FELT - 0.001, POCKET_R - 0.0008), (FELT - 0.03, POCKET_R - 0.0008), (FELT - 0.07, POCKET_R - 0.010),
            (FELT - 0.105, 0.047), (FELT - 0.122, 0.024)]
    rings = [[(px + r * math.cos(2 * math.pi * i / 40), py + r * math.sin(2 * math.pi * i / 40), z) for i in range(40)]
             for (z, r) in prof]
    bm, vr = bb.loft_rings(rings, closed_profile=False)
    bb.fan_cap(bm, vr[-1], (px, py, FELT - 0.127))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.003)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    cups.append(bb.new_object("Tronera", bm, [M["cuero"]]))
troneras = bb.join_into("Troneras", cups)


# --- Obstáculos: topes de goma tipo bumper pool ------------------------------------------
def sphere(center, r, seg=20, rings_=12):
    s = bmesh.new()
    bmesh.ops.create_uvsphere(s, u_segments=seg, v_segments=rings_, radius=r)
    bmesh.ops.translate(s, vec=Vector(center), verts=s.verts)
    return s


def bumper(name, cx, cy, r, h, big=False):
    parts = []
    z = FELT
    seg = 48 if big else 32
    # goma: anillo con el canto redondeado (la parte que golpea la bola, vertical a la altura del centro de la bola)
    goma = [(z + 0.003, r - 0.004), (z + 0.006, r), (z + h - 0.006, r), (z + h - 0.002, r - 0.005), (z + h, r - 0.012)]
    parts.append(bb.new_object("Goma", bb.lathe(goma, seg, 'Z'), [M["goma"]]))
    parts.append(bb.new_object("AroPie", bb.lathe([(z, r + 0.004), (z + 0.005, r + 0.004), (z + 0.007, r - 0.002)], seg, 'Z'), [M["laton"]]))
    if big:
        cap = [(z + h - 0.004, r - 0.01), (z + h + 0.008, r - 0.012), (z + h + 0.03, r - 0.035), (z + h + 0.05, 0.03),
               (z + h + 0.062, 0.016), (z + h + 0.07, 0.022), (z + h + 0.085, 0.022), (z + h + 0.095, 0.012)]
        parts.append(bb.new_object("Remate", bb.lathe(cap, seg, 'Z'), [M["nogal"]]))
        parts.append(bb.new_object("AroRemate", bb.lathe([(z + h + 0.004, r - 0.008), (z + h + 0.011, r - 0.010)], seg, 'Z'), [M["laton"]]))
        parts.append(bb.new_object("Pomo", sphere((0, 0, z + h + 0.105), 0.018), [M["laton"]]))
    else:
        cap = [(z + h - 0.004, r - 0.008), (z + h + 0.006, r - 0.010), (z + h + 0.016, r - 0.022), (z + h + 0.024, 0.012)]
        parts.append(bb.new_object("Remate", bb.lathe(cap, seg, 'Z'), [M["laton"]]))
        parts.append(bb.new_object("Pomo", sphere((0, 0, z + h + 0.03), 0.011, 16, 10), [M["laton"]]))
    for p in parts:
        p.location = (cx, cy, 0)
    ob = bb.join_into(name, parts)
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    return ob


bumper("Obstaculo_TopeCentral", 0, 0, BUMPER_C_R, BUMPER_C_H, big=True)
BUMPERS = []
for i, ang in enumerate(BUMPER_ANGLES):
    a = math.radians(ang)
    c = (BUMPER_RING * math.cos(a), BUMPER_RING * math.sin(a))
    BUMPERS.append(c)
    bumper(f"Obstaculo_Tope_{i + 1}", c[0], c[1], BUMPER_R, BUMPER_H)

# --- Patas torneadas (6, bajo las troneras) -------------------------------------------
LEG_TOP = FELT - 0.215
leg_prof = [(0.0, 0.055), (0.025, 0.07), (0.05, 0.066), (0.08, 0.05), (0.13, 0.058), (0.20, 0.082), (0.27, 0.092),
            (0.33, 0.082), (0.38, 0.058), (0.42, 0.048), (0.45, 0.056), (0.48, 0.070), (0.52, 0.074), (LEG_TOP, 0.074)]
leg_prof = [(z, r * 1.25) for (z, r) in leg_prof]   # patas robustas, proporcionadas a una mesa de 2.5 m
legs = []
for ang in POCKET_ANGLES:
    a = math.radians(ang)
    cx, cy = LEG_R * math.cos(a), LEG_R * math.sin(a)
    leg = bb.new_object("Pata", bb.lathe(leg_prof, 32, 'Z'), [M["nogal"]])
    leg.location = (cx, cy, 0)
    legs.append(leg)
    for (z, r, h) in ((0.012, 0.09, 0.014), (0.47, 0.091, 0.012)):
        ring = bb.new_object("AroPata", bb.lathe([(z - h / 2, r), (z + h / 2, r)], 32, 'Z'), [M["laton"]])
        ring.location = (cx, cy, 0)
        legs.append(ring)
for o in legs:
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
# UV cilíndrica de cada pata respecto a su propio eje antes de unirlas
for o in legs:
    if o.data.materials[0] == M["nogal"]:
        xs = [v.co.x for v in o.data.vertices]
        ys = [v.co.y for v in o.data.vertices]
        bb.cylindrical_uv(o, 0.6, ((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2))
patas = bb.join_into("Patas", legs)

# --- Acabado ---------------------------------------------------------------------------
for ob in [o for o in bpy.context.scene.objects if o.type == 'MESH']:
    bb.smooth_by_angle(ob, 40.0)


# --- Datos para la física ---------------------------------------------------------------
def to_unity(x, y):
    return [round(-x, 4), round(-y, 4)]   # Blender (x, y) -> Unity (x, z)


geo = {
    "descripcion": "Mesa circular Club ingles. Origen en el suelo, centro de la mesa. Unity (x,z) = (-x_blender, -y_blender).",
    "alturaPano": FELT, "radioBola": BALL_R,
    "zonaJuego": {"forma": "circulo", "radio": RC},
    "alturaNarizBanda": 0.036,
    "troneras": [{"blender": [round(x, 4), round(y, 4)], "unity": to_unity(x, y), "radio": POCKET_R} for (x, y) in POCKETS],
    "obstaculos": [{"tipo": "cilindro", "nombre": "Obstaculo_TopeCentral", "centro_blender": [0, 0], "centro_unity": [0, 0],
                    "radio": BUMPER_C_R, "alto": BUMPER_C_H}] +
                  [{"tipo": "cilindro", "nombre": f"Obstaculo_Tope_{i + 1}", "centro_blender": [round(c[0], 4), round(c[1], 4)],
                    "centro_unity": to_unity(*c), "radio": BUMPER_R, "alto": BUMPER_H} for i, c in enumerate(BUMPERS)],
}
with open(os.path.join(FOLDER, NAME + "_geometria.json"), "w", encoding="utf-8") as fh:
    json.dump(geo, fh, indent=2, ensure_ascii=False)

for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        print(o.name, len(o.data.polygons), "caras", tuple(round(v, 3) for v in o.dimensions))

if __name__ == "__main__" and not globals().get("SOLO_CONSTRUIR"):
    print(bb.save_and_export(NAME, UNITY_SUB, group="Mesas"))
    dest = os.path.join(bb.UNITY_ART, UNITY_SUB, "Textures")
    os.makedirs(dest, exist_ok=True)
    for f in os.listdir(TEXDIR):
        shutil.copy2(os.path.join(TEXDIR, f), os.path.join(dest, f))
