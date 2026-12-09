"""
Mesa alternativa 3: mesa de forma ESTÁNDAR (rectangular) que imita un MINIGOLF, con obstáculos en el paño.

Paleta seria de club de golf: césped natural, caoba, verde inglés, latón y marfil.
  - Zona de juego de 2.80 x 1.40 m (más grande que la mesa normal), paño a 0.785 m (modo sentado).
    Troneras de esquina r 0.075 y laterales r 0.066 = hoyos de golf con copa blanca, aro de latón y bandera.
  - El recorrido de un hoyo de minigolf sobre el paño:
      tee (punto de cabeza, +X)  ->  embudo de dos troncos  ->  MOLINO central con túnel bajo la torre
      (las aspas, objeto aparte "Molino_Aspas", barren la boca del túnel)  ->  la zona del triángulo (-X).
    Además, un FARO dentro de un lago estampado junto al pie y un grupo de ROCAS. Lago y bunkers de arena
    estampados en el paño (decorativos; candidatos a mecánica).
  - Baranda de caoba con 18 pelotitas de golf de marfil como diamantes, faldón verde inglés con filetes de latón,
    placas de latón "¡HOYO EN UNO!" y "PAR 3" en los extremos.
  - Sorpresa: la mesa se apoya en 6 pelotas de golf gigantes sobre tees de arce. Debajo, un estanque con patito.

Origen en el suelo, en el centro de la mesa; eje largo = X. Punto de cabeza en +X (Unity -X).
Medidas, troneras y obstáculos para la física en Mesas/MesaMinigolf/MesaMinigolf_geometria.json (Blender y Unity).
"""
import importlib, sys, math, os, json, shutil
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

NAME = "MesaMinigolf"
UNITY_SUB = "MesasAlternativas"
FOLDER = os.path.join(bb.ROOT, "Mesas", NAME)     # cada mesa en su carpeta, dentro de Modelos3D/Mesas
TEXDIR = os.path.join(FOLDER, "texturas")
os.makedirs(TEXDIR, exist_ok=True)

# --- Medidas ---------------------------------------------------------------------
FELT = 0.785
BALL_R = 0.028575
HL, HW = 1.40, 0.70
W = 0.18
R0 = 0.01
N_ARC, N_LONG, N_SHORT = 12, 48, 24
POCKETS = [Vector((sx * HL, sy * HW)) for sy in (-1, 1) for sx in (-1, 1)] + [Vector((0, -(HW + 0.044))), Vector((0, HW + 0.044))]
POCKET_RADII = [0.075, 0.075, 0.075, 0.075, 0.066, 0.066]
TEX_HX, TEX_HY = 1.52, 0.76
SIGHT_D = 0.05 + (W - 0.03 - 0.05) / 2
APRON_D = W - 0.022
APRON_X = HL + APRON_D
APRON_TOP, APRON_BOT = FELT - 0.06, FELT - 0.215
LEG_POS = [(sx * 1.36, sy * 0.64) for sx in (-1, 1) for sy in (-1, 1)] + [(0.0, -0.64), (0.0, 0.64)]

# Obstáculos (coordenadas de Blender, sobre el paño)
MILL_HX, MILL_HY, MILL_H = 0.15, 0.12, 0.14          # base de piedra
TUNNEL_HW, TUNNEL_RECT, TUNNEL_TOP = 0.055, 0.035, 0.09
HUB = Vector((0.175, 0.0, FELT + 0.27))
BLADE_L = 0.21
LIGHTHOUSE = Vector((-1.0, 0.40))
LOGS = [(Vector((0.82, s * 0.46)), Vector((0.40, s * 0.17))) for s in (-1, 1)]
LOG_R = 0.032
ROCKS = Vector((-0.40, -0.42))

# Zonas estampadas (decorativas)
WATER = [(-1.0, 0.40, 0.22, 0.15), (-0.80, 0.47, 0.12, 0.09), (-1.12, 0.30, 0.10, 0.08)]
BUNKERS = [[(-0.25, 0.47, 0.17, 0.08), (-0.10, 0.50, 0.09, 0.06)],
           [(0.20, -0.50, 0.15, 0.075), (0.33, -0.47, 0.08, 0.05)]]


def unit(deg):
    return Vector((math.cos(math.radians(deg)), math.sin(math.radians(deg))))


bb.clear_scene()


# --- Texturas ------------------------------------------------------------------------
def blob_dist(X, Y, parts):
    d = None
    for (cx, cy, a, b) in parts:
        di = (np.sqrt(((X - cx) / a) ** 2 + ((Y - cy) / b) ** 2) - 1) * min(a, b)
        d = di if d is None else np.minimum(d, di)
    return d


def turf_texture(nx=2048, ny=1024):
    xs = (-TEX_HX + (np.arange(nx) + 0.5) * (2 * TEX_HX / nx)).astype(np.float32)
    ys = (-TEX_HY + (np.arange(ny) + 0.5) * (2 * TEX_HY / ny)).astype(np.float32)
    X, Y = np.meshgrid(xs, ys)
    px = 2 * TEX_HX / nx
    rng = np.random.default_rng(31)
    grain = rng.random((ny, nx))
    big = bb.fbm(nx, rng, 10, 4)[:ny]

    def inside(dist):
        return np.clip(0.5 - dist / px, 0, 1)[..., None]

    stripes = np.where(np.floor((X + TEX_HX) / 0.20).astype(int) % 2 == 0, 0.95, 1.04)
    rgb = np.array([0.16, 0.40, 0.14]) * (stripes * (1 + 0.14 * (grain - 0.5) + 0.07 * (big - 0.5)))[..., None]
    for c in POCKETS:                                   # greens con su collar
        d = np.hypot(X - c.x, Y - c.y)
        rgb = rgb * (1 - inside(d - 0.24)) + np.array([0.12, 0.32, 0.10]) * (1 + 0.1 * (grain - 0.5))[..., None] * inside(d - 0.24)
        rgb = rgb * (1 - inside(d - 0.22)) + np.array([0.21, 0.48, 0.17]) * (1 + 0.05 * (grain - 0.5))[..., None] * inside(d - 0.22)
    for parts in BUNKERS:                               # bunkers de arena rastrillada
        d = blob_dist(X, Y, parts)
        sand = np.array([0.80, 0.72, 0.55]) * ((1 + 0.12 * (grain - 0.5)) * (0.97 + 0.03 * np.sin(X * 260)))[..., None]
        rgb = rgb * (1 - inside(d)) + np.array([0.52, 0.45, 0.32]) * inside(d)
        rgb = rgb * (1 - inside(d + 0.008)) + sand * inside(d + 0.008)
    d = blob_dist(X, Y, WATER)                          # lago
    t = np.clip(-d / 0.07, 0, 1)[..., None]
    water = np.array([0.20, 0.42, 0.46]) * (1 - t) + np.array([0.07, 0.24, 0.32]) * t
    water = water * (0.95 + 0.05 * np.sin(d * 380))[..., None]
    water = np.where((grain > 0.997)[..., None], np.array([0.80, 0.86, 0.88]), water)
    rgb = rgb * (1 - inside(d)) + np.array([0.36, 0.32, 0.26]) * inside(d)
    rgb = rgb * (1 - inside(d + 0.007)) + water * inside(d + 0.007)
    # línea de salida (por el punto de cabeza), punto de cabeza y marcador de bola en el de pie
    alpha = np.zeros((ny, nx), dtype=np.float32)
    xh = HL / 2
    alpha = np.maximum(alpha, 0.85 * np.clip(1 - (np.abs(X - xh) - 0.0015) / px, 0, 1))
    alpha = np.maximum(alpha, np.clip((0.006 - np.hypot(X - xh, Y)) / px + 0.5, 0, 1))
    alpha = np.maximum(alpha, np.clip((0.015 - np.hypot(X + xh, Y)) / px + 0.5, 0, 1))
    return rgb * (1 - alpha[..., None]) + np.array([0.93, 0.91, 0.84]) * alpha[..., None]


turf_img = bb.save_png(os.path.join(TEXDIR, "cesped_club.png"), turf_texture())
wood_img = bb.save_png(os.path.join(TEXDIR, "madera_caoba.png"),
                       bb.wood_texture(1024, (0.17, 0.055, 0.03), (0.40, 0.15, 0.07), seed=12, rings=15))

# --- Materiales (colores sRGB) ---------------------------------------------------------
M = {
    "pano": bb.textured_material("Pano_Cesped", turf_img, roughness=0.95),
    "banda": bb.material("Banda_Cesped", (0.14, 0.36, 0.12), roughness=0.95),
    "cesped": bb.material("Cesped", (0.15, 0.36, 0.12), roughness=0.9),
    "caoba": bb.textured_material("Madera_Caoba", wood_img, roughness=0.3),
    "verde": bb.material("Laca_Verde_Ingles", (0.07, 0.20, 0.11), roughness=0.3),
    "fondo": bb.material("Fondo_Oscuro", (0.05, 0.08, 0.05), roughness=0.8),
    "laton": bb.material("Laton", (0.85, 0.66, 0.32), metallic=1.0, roughness=0.3),
    "marfil": bb.material("Marfil", (0.92, 0.89, 0.80), roughness=0.4),
    "copa": bb.material("Copa_Blanca", (0.93, 0.93, 0.91), roughness=0.4),
    "pelota": bb.material("Pelota_Golf", (0.96, 0.96, 0.94), roughness=0.3),
    "arce": bb.material("Madera_Arce", (0.84, 0.70, 0.50), roughness=0.4),
    "piedra": bb.material("Piedra", (0.58, 0.55, 0.50), roughness=0.85),
    "piedra_osc": bb.material("Piedra_Oscura", (0.25, 0.24, 0.22), roughness=0.9),
    "madera_osc": bb.material("Madera_Oscura", (0.20, 0.13, 0.08), roughness=0.6),
    "lona": bb.material("Lona_Aspas", (0.88, 0.84, 0.74), roughness=0.8),
    "pizarra": bb.material("Pizarra_Tejado", (0.22, 0.24, 0.27), roughness=0.6),
    "cobre": bb.material("Cobre_Verde", (0.32, 0.52, 0.45), roughness=0.5),
    "luz": bb.material("Faro_Luz", (1.0, 0.90, 0.62), roughness=0.1, emission=(1.0, 0.82, 0.5), emission_strength=2.5),
    "corteza": bb.material("Corteza", (0.30, 0.22, 0.15), roughness=0.9),
    "corte": bb.material("Madera_Corte", (0.76, 0.60, 0.40), roughness=0.7),
    "agua": bb.material("Agua", (0.08, 0.26, 0.32), roughness=0.05),
    "nenufar": bb.material("Nenufar", (0.20, 0.42, 0.18), roughness=0.5),
    "flor": bb.material("Flor_Loto", (0.92, 0.78, 0.80), roughness=0.5),
    "pato": bb.material("Pato_Amarillo", (1.0, 0.85, 0.10), roughness=0.3),
    "pico": bb.material("Pico_Naranja", (1.0, 0.50, 0.0), roughness=0.4),
    "negro": bb.material("Negro_Brillo", (0.02, 0.02, 0.02), roughness=0.1),
    "letras": bb.material("Letras_Verde", (0.05, 0.16, 0.09), roughness=0.4),
}


# --- Contorno (rectángulo con esquinas redondeadas concéntricas) ---------------------------
def outline(d):
    rho = R0 + d
    corners = [(1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)]
    counts = [N_LONG, N_SHORT, N_LONG, N_SHORT]
    pts = []
    for i, (sx, sy, a0) in enumerate(corners):
        c = Vector((sx * (HL - R0), sy * (HW - R0)))
        arc = [c + rho * unit(a0 + 90.0 * j / N_ARC) for j in range(N_ARC + 1)]
        pts += arc
        nsx, nsy, na0 = corners[(i + 1) % 4]
        q = Vector((nsx * (HL - R0), nsy * (HW - R0))) + rho * unit(na0)
        p = arc[-1]
        pts += [p + (q - p) * j / counts[i] for j in range(1, counts[i])]
    return [(p.x, p.y) for p in pts]


def sweep(profile, mat_indices=None, uv_scale=None):
    rings = [[(x, y, FELT + z) for (x, y) in outline(d)] for (d, z) in profile]
    bm, vr = bb.loft_rings(rings, closed_profile=True, mat_indices=mat_indices)
    if uv_scale:
        bb.loft_uv(bm, vr, closed_profile=True, scale=uv_scale)
    return bb.finish_solid(bm)


def slab(d, z0, z1, mat, name):
    rings = [[(x, y, FELT + z) for (x, y) in outline(d)] for z in (z0, z1)]
    bm, vr = bb.loft_rings(rings, closed_profile=False)
    bb.fan_cap(bm, vr[1], (0, 0, FELT + z1))
    bb.fan_cap(bm, vr[0], (0, 0, FELT + z0))
    return bb.new_object(name, bb.finish_solid(bm), [mat])


def pocket_cutters():
    return [bb.new_object("corte", bb.cylinder(r, FELT - 0.2, FELT + 0.1, (c.x, c.y), 48))
            for c, r in zip(POCKETS, POCKET_RADII)]


pano = slab(0.051, -0.03, 0.0, M["pano"], "Pano")
bb.planar_uv(pano, TEX_HX, half_y=TEX_HY)
bb.boolean_cut(pano, pocket_cutters(), M["copa"])

CUSHION = [(0.010, 0.0), (0.0, 0.036), (0.004, 0.044), (0.052, 0.044), (0.052, 0.0)]
bandas = bb.new_object("Bandas", sweep(CUSHION), [M["banda"]])
bb.boolean_cut(bandas, pocket_cutters(), M["copa"])

RAIL = [(0.05, -0.06), (0.05, 0.046), (W - 0.03, 0.046), (W - 0.014, 0.041), (W - 0.004, 0.030),
        (W, 0.014), (W, -0.035), (W - 0.010, -0.048), (W - 0.010, -0.06)]
baranda = bb.new_object("Baranda", sweep(RAIL, uv_scale=0.6), [M["caoba"]])
bb.boolean_cut(baranda, pocket_cutters(), M["copa"])

SKIRT = [(W - 0.04, -0.06), (W - 0.012, -0.06), (W - 0.012, -0.072), (W - 0.022, -0.082), (W - 0.022, -0.185),
         (W - 0.010, -0.195), (W - 0.010, -0.215), (W - 0.04, -0.215)]
faldon = bb.new_object("Faldon", sweep(SKIRT, mat_indices=[1, 1, 1, 0, 1, 1, 1, 1], uv_scale=0.6), [M["verde"], M["caoba"]])
filetes = []
for zf in (-0.09, -0.177):                         # filetes de latón sobre el panel verde
    filetes.append(bb.new_object("FileteFaldon", sweep([(W - 0.022, zf - 0.003), (W - 0.018, zf - 0.003), (W - 0.018, zf + 0.003),
                                              (W - 0.022, zf + 0.003)]), [M["laton"]]))
faldon = bb.join_into("Faldon", [faldon] + filetes)
fondo = slab(W - 0.035, -0.21, -0.19, M["fondo"], "Fondo")


# --- Piezas auxiliares ------------------------------------------------------------------
def sphere(center, r, seg=20, rings_=12, scale=(1, 1, 1)):
    s = bmesh.new()
    bmesh.ops.create_uvsphere(s, u_segments=seg, v_segments=rings_, radius=r)
    bmesh.ops.scale(s, vec=Vector(scale), verts=s.verts)
    bmesh.ops.translate(s, vec=Vector(center), verts=s.verts)
    return s


def at(bm, center):
    bmesh.ops.translate(bm, vec=Vector(center), verts=bm.verts)
    return bm


def oriented(bm, direction, base):
    """Gira un bmesh hecho a lo largo de +Z para que apunte en 'direction' y lo lleva a 'base'."""
    q = Vector((0, 0, 1)).rotation_difference(Vector(direction).normalized())
    bmesh.ops.rotate(bm, verts=bm.verts, matrix=q.to_matrix())
    return at(bm, base)


def frame(origin, right, up):
    n = right.cross(up)
    return Matrix(((right.x, up.x, n.x, origin.x), (right.y, up.y, n.y, origin.y),
                   (right.z, up.z, n.z, origin.z), (0, 0, 0, 1)))


def rock(center, r, rng, squash=0.7, subdiv=2):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=r)
    for v in bm.verts:
        v.co *= 0.85 + 0.3 * rng.random()
        v.co.z *= squash
    return at(bm, center)


def flat_shape(points2d, thickness, mat, name, mtx):
    bm = bmesh.new()
    low = [bm.verts.new((x, y, 0)) for (x, y) in points2d]
    top = [bm.verts.new((x, y, thickness)) for (x, y) in points2d]
    n = len(points2d)
    bm.faces.new(top)
    bm.faces.new(list(reversed(low)))
    for i in range(n):
        bm.faces.new((low[i], low[(i + 1) % n], top[(i + 1) % n], top[i]))
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bmesh.ops.transform(bm, matrix=mtx, verts=bm.verts)
    return bb.new_object(name, bb.finish_solid(bm), [mat])


def text_at(body, size, mat, mtx, extrude=0.0):
    t = bb.text_object(body, size, "Texto")
    if extrude:
        bm = bmesh.new()
        bm.from_mesh(t.data)
        ret = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
        bmesh.ops.translate(bm, vec=Vector((0, 0, extrude)), verts=[g for g in ret["geom"] if isinstance(g, bmesh.types.BMVert)])
        bm.to_mesh(t.data)
        bm.free()
    t.data.materials.append(mat)
    t.matrix_world = mtx
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    t.select_set(True)
    bpy.context.view_layer.objects.active = t
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return t


def golf_ball(center, R, subdiv=5, n_dimples=150):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=R)
    k = np.arange(n_dimples) + 0.5
    phi = np.arccos(1 - 2 * k / n_dimples)
    th = np.pi * (1 + 5 ** 0.5) * k
    C = np.stack([np.cos(th) * np.sin(phi), np.sin(th) * np.sin(phi), np.cos(phi)], 1)
    V = np.array([v.co[:] for v in bm.verts])
    Vn = V / np.linalg.norm(V, axis=1)[:, None]
    ang = np.arccos(np.clip((Vn @ C.T).max(1), -1, 1))
    ang_r = 0.45 * math.sqrt(4 * math.pi / n_dimples)
    depth = R * 0.03 * np.clip(1 - (ang / ang_r) ** 2, 0, 1)
    for v, p in zip(bm.verts, Vn * (R - depth)[:, None]):
        v.co = Vector(p)
    return at(bm, center)


def arc_slab(center, out_angle, r0, r1, delta, z0, z1, segs=24):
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


CUSHION_BACK = [Vector(p) for p in outline(0.052)]


def inside_poly(poly, p):
    res = False
    for i in range(len(poly)):
        a, b = poly[i], poly[i - 1]
        if (a.y > p.y) != (b.y > p.y) and p.x < a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y):
            res = not res
    return res


def rail_arc_delta(c, out, rmid):
    delta = 0.0
    for k in range(1, 400):
        phi = math.pi * k / 400
        if inside_poly(CUSHION_BACK, Vector((c.x + rmid * math.cos(out + phi), c.y + rmid * math.sin(out + phi)))):
            break
        delta = phi
    return delta


def pocket_out(i):
    c = POCKETS[i]
    return Vector((0, math.copysign(1, c.y))) if abs(c.x) < 0.01 else Vector((math.copysign(1, c.x), math.copysign(1, c.y))).normalized()


z_top = FELT + 0.046
rng = np.random.default_rng(5)

# --- Adornos de la baranda: aros de latón en los hoyos y 18 pelotitas de marfil ----------------
adornos = []
for i, (c, r) in enumerate(zip(POCKETS, POCKET_RADII)):
    o = pocket_out(i)
    out = math.atan2(o.y, o.x)
    d1 = rail_arc_delta(c, out, r + 0.008)
    adornos.append(bb.new_object("AroHoyo", arc_slab(c, out, r - 0.001, r + 0.016, d1, z_top - 0.002, z_top + 0.003, 28), [M["laton"]]))
sights = [(-HL + k * HL / 4, sy * (HW + SIGHT_D)) for k in (1, 2, 3, 5, 6, 7) for sy in (-1, 1)] + \
         [(sx * (HL + SIGHT_D), -HW + k * HW / 2) for k in (1, 2, 3) for sx in (-1, 1)]
for (x, y) in sights:
    adornos.append(bb.new_object("Pelotita", golf_ball((x, y, z_top + 0.003), 0.0095, 2, 30), [M["marfil"]]))
adornos_ob = bb.join_into("Adornos", adornos)

# --- Troneras: copas de golf blancas ----------------------------------------------------
cups = []
for c, r in zip(POCKETS, POCKET_RADII):
    prof = [(FELT - 0.001, r - 0.0008), (FELT - 0.108, r - 0.0008), (FELT - 0.114, r - 0.006)]
    rings = [[(c.x + rr * math.cos(2 * math.pi * i / 40), c.y + rr * math.sin(2 * math.pi * i / 40), z) for i in range(40)]
             for (z, rr) in prof]
    bm, vr = bb.loft_rings(rings, closed_profile=False)
    bb.fan_cap(bm, vr[-1], (c.x, c.y, FELT - 0.115))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.003)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    cups.append(bb.new_object("Copa", bm, [M["copa"]]))
troneras = bb.join_into("Troneras", cups)

# --- Banderas de marfil numeradas en cada hoyo ---------------------------------------------
flags = []
for i, (c, r) in enumerate(zip(POCKETS, POCKET_RADII)):
    o2 = pocket_out(i)
    o = Vector((o2.x, o2.y, 0))
    base = Vector((c.x, c.y, z_top)) + o * (r + (0.045 if abs(c.x) > 0.01 else 0.03))
    pd = (Vector((0, 0, 1)) + 0.28 * o).normalized()
    L = 0.25
    flags.append(bb.new_object("Mastil", oriented(bb.cylinder(0.0035, 0, L, (0, 0), 12), pd, base), [M["marfil"]]))
    flags.append(bb.new_object("Casquillo", at(bb.lathe([(0, 0.009), (0.006, 0.009), (0.012, 0.006)], 16, 'Z'), base), [M["laton"]]))
    flags.append(bb.new_object("Remate", sphere(base + pd * (L + 0.005), 0.006, 12, 8), [M["laton"]]))
    t = Vector((o.y, -o.x, 0))
    n = t.cross(pd)
    top, bot = base + pd * (L - 0.005), base + pd * (L - 0.07)
    tip = base + pd * (L - 0.0375) + t * 0.09
    fl = bmesh.new()
    vs = [fl.verts.new(p + n * s) for s in (-0.001, 0.001) for p in (top, bot, tip)]
    fl.faces.new(vs[0:3]); fl.faces.new(vs[3:6][::-1])
    for a, b2 in ((0, 1), (1, 2), (2, 0)):
        fl.faces.new((vs[a], vs[b2], vs[b2 + 3], vs[a + 3]))
    flags.append(bb.new_object("Bandera", bb.finish_solid(fl), [M["marfil"]]))
    ctr = base + pd * (L - 0.0375) + t * 0.032
    for rgt in (t, -t):
        nn = rgt.cross(pd)
        flags.append(text_at(str(i + 1), 0.04, M["letras"], frame(ctr + nn * 0.0016, rgt, pd)))
banderas = bb.join_into("Banderas", flags)

# --- OBSTÁCULOS EN EL PAÑO -------------------------------------------------------------
# Molino: base de piedra con túnel a lo largo de X, torre octogonal de marfil, galería y caperuza de pizarra
base = bb.new_object("Obstaculo_Molino", bb.box((2 * MILL_HX, 2 * MILL_HY, MILL_H), (0, 0, FELT + MILL_H / 2), bevel=0.008), [M["piedra"]])
cut_box = bb.new_object("corte", bb.box((0.5, 2 * TUNNEL_HW, TUNNEL_RECT + 0.02), (0, 0, FELT + (TUNNEL_RECT - 0.02) / 2)))
cut_arch = bb.new_object("corte", oriented(bb.cylinder(TUNNEL_HW, 0, 0.5, (0, 0), 32), (1, 0, 0), (-0.25, 0, FELT + TUNNEL_RECT)))
bb.boolean_cut(base, [cut_box, cut_arch], M["piedra_osc"])
mill = [base]
for sx in (-1, 1):                                  # dovelas de piedra oscura alrededor de cada boca
    arch = []
    for j in range(13):
        a = math.pi * j / 12
        arch.append((sx * (MILL_HX + 0.004), TUNNEL_HW * math.cos(a), TUNNEL_RECT + TUNNEL_HW * math.sin(a)))
    ring = bmesh.new()
    pts_in = [Vector(p) for p in arch]
    rv = []
    for p in pts_in:
        dirv = Vector((0, p.y, p.z - TUNNEL_RECT)).normalized()
        rv.append((p, p + dirv * 0.018))
    vin = [ring.verts.new((p.x, p.y, FELT + p.z)) for p, q in rv]
    vout = [ring.verts.new((q.x, q.y, FELT + q.z)) for p, q in rv]
    vin2 = [ring.verts.new((p.x - sx * 0.006, p.y, FELT + p.z)) for p, q in rv]
    vout2 = [ring.verts.new((q.x - sx * 0.006, q.y, FELT + q.z)) for p, q in rv]
    for j in range(12):
        ring.faces.new((vin[j], vin[j + 1], vout[j + 1], vout[j]))
        ring.faces.new((vin2[j], vout2[j], vout2[j + 1], vin2[j + 1]))
        ring.faces.new((vout[j], vout[j + 1], vout2[j + 1], vout2[j]))
        ring.faces.new((vin[j], vin2[j], vin2[j + 1], vin[j + 1]))
    mill.append(bb.new_object("Dovelas", bb.finish_solid(ring), [M["piedra_osc"]]))
tower = bb.lathe([(FELT + MILL_H, 0.105), (FELT + 0.30, 0.075)], 8, 'Z')
bmesh.ops.rotate(tower, verts=tower.verts, matrix=Matrix.Rotation(math.radians(22.5), 3, 'Z'))
mill.append(bb.new_object("Torre", tower, [M["marfil"]]))
mill.append(bb.new_object("Galeria", bb.lathe([(FELT + MILL_H, 0.135), (FELT + MILL_H + 0.012, 0.135)], 8, 'Z'), [M["madera_osc"]]))
for k in range(8):                                  # postes de la barandilla de la galería
    p = unit(22.5 + 45 * k) * 0.128
    mill.append(bb.new_object("Poste", bb.cylinder(0.003, FELT + MILL_H + 0.012, FELT + MILL_H + 0.04, (p.x, p.y), 6), [M["madera_osc"]]))
mill.append(bb.new_object("Pasamanos", bb.lathe([(FELT + MILL_H + 0.038, 0.13), (FELT + MILL_H + 0.043, 0.13)], 8, 'Z'), [M["madera_osc"]]))
cap = bb.lathe([(FELT + 0.296, 0.088), (FELT + 0.33, 0.07), (FELT + 0.36, 0.035), (FELT + 0.372, 0.008)], 16, 'Z')
mill.append(bb.new_object("Caperuza", cap, [M["pizarra"]]))
for sy in (-1, 1):                                  # ventanas en las caras laterales
    zc = FELT + 0.235
    rr = (0.105 - (0.235 - MILL_H) / (0.30 - MILL_H) * 0.03) * math.cos(math.radians(22.5))
    mill.append(bb.new_object("Ventana", bb.box((0.03, 0.006, 0.04), (0, sy * (rr + 0.001), zc)), [M["madera_osc"]]))
mill.append(bb.new_object("EjeMolino", oriented(bb.cylinder(0.011, 0, 0.11, (0, 0), 16), (1, 0, 0), (0.07, 0, HUB.z)), [M["madera_osc"]]))
molino = bb.join_into("Obstaculo_Molino", mill)

# Aspas del molino: objeto aparte con el origen en el eje (en Unity giran sobre su eje X local).
# En el punto más bajo pasan 6 cm por encima del paño, delante de la boca del túnel.
asp = [bb.new_object("Buje", sphere((0, 0, 0), 0.02, 16, 10), [M["laton"]])]
for k in range(4):
    rot = Matrix.Rotation(math.radians(45 + 90 * k), 3, 'X')
    pieces = [(bb.box((0.008, 0.009, BLADE_L), (0.004, 0, BLADE_L / 2 + 0.01)), "madera_osc"),
              (bb.box((0.003, 0.05, BLADE_L * 0.72), (0.0, 0.03, BLADE_L * 0.62)), "lona")]
    for zz in np.linspace(BLADE_L * 0.3, BLADE_L * 0.95, 5):
        pieces.append((bb.box((0.005, 0.054, 0.004), (0.003, 0.03, zz)), "madera_osc"))
    pieces.append((bb.box((0.005, 0.004, BLADE_L * 0.72), (0.003, 0.056, BLADE_L * 0.62)), "madera_osc"))
    for bm, mat in pieces:
        bmesh.ops.rotate(bm, verts=bm.verts, matrix=rot)
        asp.append(bb.new_object("Aspa", bm, [M[mat]]))
aspas = bb.join_into("Molino_Aspas", asp)
aspas.location = HUB

# Faro dentro del lago: base de piedra (lo que choca), torre a franjas marfil / verde inglés, linterna encendida
lx, ly = LIGHTHOUSE
far = []
far.append(bb.new_object("BaseFaro", at(bb.lathe([(FELT, 0.085), (FELT + 0.03, 0.082), (FELT + 0.035, 0.074)], 32, 'Z'), (lx, ly, 0)), [M["piedra"]]))
tw = [(FELT + 0.035 + 0.215 * i / 6, 0.065 - 0.02 * i / 6) for i in range(7)]
far.append(bb.new_object("FaroTorre", at(bb.lathe(tw, 32, 'Z', mat_index_per_ring=[0, 1, 0, 1, 0, 1]), (lx, ly, 0)), [M["marfil"], M["verde"]]))
far.append(bb.new_object("Galeria", at(bb.lathe([(FELT + 0.25, 0.058), (FELT + 0.26, 0.058)], 32, 'Z'), (lx, ly, 0)), [M["verde"]]))
far.append(bb.new_object("Barandilla", at(bb.lathe([(FELT + 0.28, 0.054), (FELT + 0.284, 0.054)], 32, 'Z'), (lx, ly, 0)), [M["laton"]]))
for k in range(12):
    p = unit(30 * k) * 0.052
    far.append(bb.new_object("Balaustre", bb.cylinder(0.0016, FELT + 0.26, FELT + 0.282, (lx + p.x, ly + p.y), 6), [M["laton"]]))
far.append(bb.new_object("Linterna", at(bb.lathe([(FELT + 0.26, 0.032), (FELT + 0.305, 0.032)], 24, 'Z'), (lx, ly, 0)), [M["luz"]]))
for k in range(6):                                  # montantes de la linterna
    p = unit(60 * k) * 0.033
    far.append(bb.new_object("Montante", bb.cylinder(0.002, FELT + 0.26, FELT + 0.305, (lx + p.x, ly + p.y), 6), [M["verde"]]))
far.append(bb.new_object("Cupula", at(bb.lathe([(FELT + 0.305, 0.04), (FELT + 0.318, 0.034), (FELT + 0.333, 0.018), (FELT + 0.345, 0.004)], 24, 'Z'), (lx, ly, 0)), [M["cobre"]]))
far.append(bb.new_object("Veleta", sphere((lx, ly, FELT + 0.352), 0.006, 12, 8), [M["laton"]]))
far.append(bb.new_object("PuertaFaro", bb.box((0.008, 0.026, 0.045), (lx + 0.066, ly, FELT + 0.058)), [M["madera_osc"]]))
for (dx, dy, r) in ((0.09, -0.04, 0.03), (0.07, 0.06, 0.025), (-0.08, 0.07, 0.028), (-0.06, -0.08, 0.022)):
    far.append(bb.new_object("RocaFaro", rock((lx + dx, ly + dy, FELT + 0.008), r, rng, 0.55), [M["piedra"]]))
faro = bb.join_into("Obstaculo_Faro", far)

# Troncos en embudo hacia el túnel
for i, (a, b) in enumerate(LOGS):
    d = (b - a)
    L = d.length - 2 * LOG_R
    dirv = Vector((d.x, d.y, 0)).normalized()
    start = Vector((a.x, a.y, FELT + LOG_R)) + dirv * LOG_R
    parts = [bb.new_object("Corteza", oriented(bb.cylinder(LOG_R, 0, L, (0, 0), 20), dirv, start), [M["corteza"]])]
    for e in (start, start + dirv * L):
        parts.append(bb.new_object("Anillos", oriented(bb.cylinder(LOG_R - 0.003, -0.002, 0.002, (0, 0), 20), dirv, e), [M["corte"]]))
    br = start + dirv * (L * 0.6)                   # muñón de una rama
    parts.append(bb.new_object("Rama", oriented(bb.cylinder(0.008, 0, 0.03, (0, 0), 10), (0, 0, 1), br + Vector((0, 0, LOG_R - 0.005))), [M["corteza"]]))
    bb.join_into(f"Obstaculo_Tronco_{i + 1}", parts)

# Grupo de rocas
rk = []
for (dx, dy, r) in ((0.0, 0.0, 0.075), (0.085, 0.045, 0.05), (-0.06, 0.07, 0.042), (0.03, -0.075, 0.038)):
    rk.append(bb.new_object("Roca", rock((ROCKS.x + dx, ROCKS.y + dy, FELT + r * 0.35), r, rng, 0.75, 2), [M["piedra"]]))
rk.append(bb.new_object("Musgo", rock((ROCKS.x + 0.01, ROCKS.y - 0.005, FELT + 0.05), 0.04, rng, 0.35, 2), [M["cesped"]]))
bb.join_into("Obstaculo_Rocas", rk)

# --- Placas de latón en los extremos ---------------------------------------------------
def rrect(hu, hv, r, n=6):
    pts = []
    for cu, cv, a0 in ((hu - r, hv - r, 0), (-(hu - r), hv - r, 90), (-(hu - r), -(hv - r), 180), (hu - r, -(hv - r), 270)):
        for j in range(n + 1):
            a = math.radians(a0 + 90 * j / n)
            pts.append((cu + r * math.cos(a), cv + r * math.sin(a)))
    return pts


placas = []
zc = (APRON_TOP + APRON_BOT) / 2
for sx, txt in ((1, "¡HOYO EN UNO!"), (-1, "PAR 3")):
    mtx = frame(Vector((sx * APRON_X, 0, zc)), Vector((0, sx, 0)), Vector((0, 0, 1)))
    hu, hv = 0.36, 0.045
    rings = [[(u, v, z) for (u, v) in rrect(hu, hv, 0.015)] for z in (0.0, 0.006)]
    bm, vr = bb.loft_rings(rings, closed_profile=False)
    bb.fan_cap(bm, vr[1], (0, 0, 0.006))
    bb.fan_cap(bm, vr[0], (0, 0, 0.0))
    bmesh.ops.transform(bm, matrix=mtx, verts=bm.verts)
    placas.append(bb.new_object("Placa", bb.finish_solid(bm), [M["laton"]]))
    tube = [(-0.002, 0.006), (0.002, 0.006), (0.002, 0.009), (-0.002, 0.009)]
    rings = [[(u, v, z) for (u, v) in rrect(hu - 0.008 + du, hv - 0.008 + du, 0.01 + du)] for (du, z) in tube]
    bm, vr = bb.loft_rings(rings, closed_profile=True)
    bmesh.ops.transform(bm, matrix=mtx, verts=bm.verts)
    placas.append(bb.new_object("MarcoPlaca", bb.finish_solid(bm), [M["letras"]]))
    placas.append(text_at(txt, 0.05, M["letras"], mtx @ Matrix.Translation((0, -0.002, 0.0062)), extrude=0.002))
placas_ob = bb.join_into("Placas", placas)

# --- Patas: pelotas de golf gigantes sobre tees de arce --------------------------------
tee_prof = [(0.0, 0.004), (0.03, 0.018), (0.07, 0.027), (0.33, 0.034), (0.37, 0.046), (0.395, 0.072), (0.405, 0.074),
            (0.41, 0.066)]
BALL_BIG = 0.09
legs = []
for (x, y) in LEG_POS:
    legs.append(bb.new_object("Tee", at(bb.lathe(tee_prof, 32, 'Z'), (x, y, 0)), [M["arce"]]))
    legs.append(bb.new_object("PelotaGigante", golf_ball((x, y, 0.405 + BALL_BIG - 0.012), BALL_BIG), [M["pelota"]]))
    legs.append(bb.new_object("MataCesped", at(bb.lathe([(0.0, 0.14), (0.012, 0.135), (0.02, 0.11)], 32, 'Z'), (x, y, 0)), [M["cesped"]]))
patas = bb.join_into("Patas", legs)

# --- Bajo la mesa: estanque con nenúfares y patito de goma ---------------------------------
est = []
outl = []
for i in range(64):
    a = 2 * math.pi * i / 64
    r = 0.50 * (1 + 0.16 * math.cos(2 * a) + 0.07 * math.sin(3 * a + 0.5))
    outl.append((r * math.cos(a), 0.62 * r * math.sin(a)))
rings = [[(x, y, z) for (x, y) in outl] for z in (0.0, 0.006)]
bm, vr = bb.loft_rings(rings, closed_profile=False)
bb.fan_cap(bm, vr[1], (0, 0, 0.006))
bb.fan_cap(bm, vr[0], (0, 0, 0.0))
est.append(bb.new_object("Agua", bb.finish_solid(bm), [M["agua"]]))
for i in range(0, 64, 3):
    x, y = outl[i]
    est.append(bb.new_object("Piedra", rock((x * 1.03, y * 1.03, 0.01), 0.028 + 0.012 * rng.random(), rng, 0.6), [M["piedra"]]))
for (x, y, r, a) in ((-0.26, 0.07, 0.045, 20), (-0.14, -0.11, 0.035, 140), (0.30, -0.09, 0.04, 260), (0.06, 0.15, 0.03, 80)):
    pad = [(0.0, 0.0)] + [(r * math.cos(math.radians(a + 20 + 320 * j / 24)), r * math.sin(math.radians(a + 20 + 320 * j / 24))) for j in range(25)]
    est.append(flat_shape(pad, 0.002, M["nenufar"], "Nenufar", Matrix.Translation((x, y, 0.0065))))
est.append(bb.new_object("FlorLoto", at(bb.lathe([(0, 0.004), (0.006, 0.012), (0.014, 0.016), (0.02, 0.01)], 12, 'Z'), (-0.26, 0.07, 0.008)), [M["flor"]]))
duck = Vector((0.14, 0.02, 0.006))
est.append(bb.new_object("PatoCuerpo", sphere(duck + Vector((0, 0, 0.03)), 0.05, 24, 14, (1.25, 0.95, 0.75)), [M["pato"]]))
est.append(bb.new_object("PatoCola", sphere(duck + Vector((-0.06, 0, 0.05)), 0.018, 12, 8, (1.0, 0.8, 1.2)), [M["pato"]]))
est.append(bb.new_object("PatoCabeza", sphere(duck + Vector((0.035, 0, 0.085)), 0.032, 20, 12), [M["pato"]]))
est.append(bb.new_object("PatoPico", sphere(duck + Vector((0.07, 0, 0.08)), 0.018, 12, 8, (1.3, 1.0, 0.45)), [M["pico"]]))
for sy in (-1, 1):
    est.append(bb.new_object("PatoOjo", sphere(duck + Vector((0.058, sy * 0.016, 0.094)), 0.006, 10, 6), [M["negro"]]))
estanque = bb.join_into("Estanque", est)

# --- Acabado ---------------------------------------------------------------------------
for ob in [o for o in bpy.context.scene.objects if o.type == 'MESH']:
    bb.smooth_by_angle(ob, 40.0)


# --- Datos para la física ---------------------------------------------------------------
def to_unity(x, y):
    return [round(-x, 4), round(-y, 4)]


geo = {
    "descripcion": "Mesa minigolf (rectangular, 2.80 x 1.40). Origen en el suelo, centro de la mesa. "
                   "Unity (x,z) = (-x_blender, -y_blender). Punto de cabeza en Unity x = -semiLargo/2.",
    "alturaPano": FELT, "radioBola": BALL_R,
    "zonaJuego": {"forma": "rectangulo", "semiLargo": HL, "semiAncho": HW},
    "alturaNarizBanda": 0.036,
    "troneras": [{"unity": to_unity(c.x, c.y), "blender": [round(c.x, 4), round(c.y, 4)], "radio": r,
                  "tipo": "lateral" if abs(c.x) < 0.01 else "esquina"} for c, r in zip(POCKETS, POCKET_RADII)],
    "obstaculos": [
        {"nombre": "Obstaculo_Molino", "tipo": "caja_con_tunel", "centro_unity": [0, 0], "semiTamano": [MILL_HX, MILL_HY],
         "alto": MILL_H, "tunel": {"eje": "x", "semiAncho": TUNNEL_HW, "altoRecto": TUNNEL_RECT, "altoArco": TUNNEL_TOP}},
        {"nombre": "Molino_Aspas", "tipo": "aspas_giratorias", "eje": "X local (Unity)", "buje_unity": [round(-HUB.x, 4), round(HUB.z - FELT, 4), 0],
         "largoAspa": BLADE_L, "alturaMinimaSobrePano": round(HUB.z - FELT - BLADE_L - 0.01, 3)},
        {"nombre": "Obstaculo_Faro", "tipo": "cilindro", "centro_unity": to_unity(lx, ly), "radio": 0.085, "alto": 0.30},
        {"nombre": "Obstaculo_Tronco_1", "tipo": "capsula", "a_unity": to_unity(*LOGS[0][0]), "b_unity": to_unity(*LOGS[0][1]), "radio": LOG_R},
        {"nombre": "Obstaculo_Tronco_2", "tipo": "capsula", "a_unity": to_unity(*LOGS[1][0]), "b_unity": to_unity(*LOGS[1][1]), "radio": LOG_R},
        {"nombre": "Obstaculo_Rocas", "tipo": "circulo", "centro_unity": to_unity(ROCKS.x + 0.015, ROCKS.y), "radio": 0.12},
    ],
    "zonasEstampadas": {
        "agua": [{"centro_unity": to_unity(cx, cy), "semiejes": [a, b]} for (cx, cy, a, b) in WATER],
        "arena": [[{"centro_unity": to_unity(cx, cy), "semiejes": [a, b]} for (cx, cy, a, b) in parts] for parts in BUNKERS],
    },
}
with open(os.path.join(FOLDER, NAME + "_geometria.json"), "w", encoding="utf-8") as fh:
    json.dump(geo, fh, indent=2, ensure_ascii=False)

tot = 0
for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        tot += sum(len(p.vertices) - 2 for p in o.data.polygons)
        print(o.name, len(o.data.polygons), "caras", tuple(round(v, 3) for v in o.dimensions))
print("triangulos totales:", tot)

if __name__ == "__main__" and not globals().get("SOLO_CONSTRUIR"):
    print(bb.save_and_export(NAME, UNITY_SUB, group="Mesas"))
    dest = os.path.join(bb.UNITY_ART, UNITY_SUB, "Textures")
    os.makedirs(dest, exist_ok=True)
    for f in os.listdir(TEXDIR):
        shutil.copy2(os.path.join(TEXDIR, f), os.path.join(dest, f))
