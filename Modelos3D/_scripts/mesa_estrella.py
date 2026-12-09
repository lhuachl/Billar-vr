"""
Mesa alternativa 2: mesa en forma de ESTRELLA de 5 puntas con una tronera en cada punta — temática "Mística".

Construida como una mesa de billar tradicional (bandas de paño, baranda de madera, bolsas, faldón y patas),
con una paleta propia:
  paño índigo-violeta con un estampado plateado muy suave (sol central, fases de la luna, polvo de estrellas),
  madera oscura de wengué, herrajes de plata, bolsas de terciopelo violeta, racimos de cristal de amatista
  detrás de cada tronera, marcas de estrellas y lunas en la baranda y patas torneadas sobre bolas de cristal.
  - Puntas a R_TIP = 1.40 m del centro y vértices interiores a R_IN = 0.66 m (unos 2.7 m² de juego).
  - Paño a 0.785 m (como la mesa normal, para el modo sentado). Una punta mira a +Y (al fondo):
    el jugador, en -Y, queda frente a una entrada entre dos puntas.

Origen en el suelo, en el centro de la mesa. Las medidas útiles para la física se guardan en
Mesas/MesaEstrella/MesaEstrella_geometria.json (en coordenadas de Blender y de Unity).
"""
import importlib, sys, math, os, json, shutil
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

NAME = "MesaEstrella"
UNITY_SUB = "MesasAlternativas"
FOLDER = os.path.join(bb.ROOT, "Mesas", NAME)     # cada mesa en su carpeta, dentro de Modelos3D/Mesas
TEXDIR = os.path.join(FOLDER, "texturas")
os.makedirs(TEXDIR, exist_ok=True)

# --- Medidas ---------------------------------------------------------------
FELT = 0.785
BALL_R = 0.028575
NP = 5
R_TIP, R_IN = 1.40, 0.66
TIP0 = 90.0                 # ángulo de la primera punta (grados)
W = 0.18                    # de la nariz de la banda al borde exterior de la baranda
POCKET_R = 0.09
POCKET_BACK = 0.075         # el centro de la tronera queda 7.5 cm por dentro del vértice de la punta
N_ARC, N_EDGE = 28, 8       # subdivisiones del redondeo de cada punta y de cada lado recto
TEX_HALF = R_TIP + 0.06
SIGHT_D = 0.05 + (W - 0.03 - 0.05) / 2
LEG_R = 1.28


def unit(deg):
    return Vector((math.cos(math.radians(deg)), math.sin(math.radians(deg))))


TIPS = [unit(TIP0 + 72.0 * k) * R_TIP for k in range(NP)]
INNER = [unit(TIP0 + 36.0 + 72.0 * k) * R_IN for k in range(NP)]
POLY = [p for k in range(NP) for p in (TIPS[k], INNER[k])]       # contorno de juego (CCW)


def out_normal(a, b):
    e = (b - a).normalized()
    return Vector((e.y, -e.x))       # hacia fuera en un polígono CCW


N_OUT = [out_normal(TIPS[k], INNER[k]) for k in range(NP)]                 # lado que sale de la punta k
N_IN = [out_normal(INNER[k - 1], TIPS[k]) for k in range(NP)]              # lado que llega a la punta k
POCKETS = [unit(TIP0 + 72.0 * k) * (R_TIP - POCKET_BACK) for k in range(NP)]
DIST0 = N_OUT[0].dot(TIPS[0]) - N_OUT[0].dot(POCKETS[0])   # distancia del centro de la tronera a los lados


def inner_vertex(k, d):
    """Vértice interior k del contorno desplazado d hacia fuera (intersección de los dos lados desplazados)."""
    n1, n2 = N_OUT[k], N_IN[(k + 1) % NP]
    c1, c2 = n1.dot(TIPS[k]) + d, n2.dot(INNER[k]) + d
    det = n1.x * n2.y - n1.y * n2.x
    return Vector(((c1 * n2.y - n1.y * c2) / det, (n1.x * c2 - c1 * n2.x) / det))


def tip_arc(k, rho):
    a0 = math.atan2(N_IN[k].y, N_IN[k].x)
    a1 = math.atan2(N_OUT[k].y, N_OUT[k].x)
    if a1 < a0:
        a1 += 2 * math.pi
    return [POCKETS[k] + rho * Vector((math.cos(a0 + (a1 - a0) * j / N_ARC), math.sin(a0 + (a1 - a0) * j / N_ARC)))
            for j in range(N_ARC + 1)]


def outline(d):
    """
    Contorno de la estrella desplazado d hacia fuera de la nariz de la banda. Las puntas se redondean con
    arcos concéntricos a la tronera (radio DIST0 + d), así todos los contornos son paralelos y se pueden unir.
    Todos tienen el mismo número de puntos.
    """
    rho = DIST0 + d
    pts = []
    for k in range(NP):
        pts += tip_arc(k, rho)
        p, v = pts[-1], inner_vertex(k, d)
        q = POCKETS[(k + 1) % NP] + rho * N_IN[(k + 1) % NP]
        pts += [p + (v - p) * j / N_EDGE for j in range(1, N_EDGE)]
        pts.append(v)
        pts += [v + (q - v) * j / N_EDGE for j in range(1, N_EDGE)]
    return [(p.x, p.y) for p in pts]


bb.clear_scene()


# --- Texturas y materiales (colores sRGB) ------------------------------------------
def felt_texture(n=2048):
    S = TEX_HALF
    xs = (-S + (np.arange(n) + 0.5) * (2 * S / n)).astype(np.float32)
    X, Y = np.meshgrid(xs, xs)
    R = np.hypot(X, Y)
    A = np.degrees(np.arctan2(Y, X))
    px = 2 * S / n
    rng = np.random.default_rng(21)
    base = np.array([0.17, 0.09, 0.32])
    shade = 1 + 0.05 * (bb.fbm(n, rng, 8, 4) - 0.5) + 0.07 * (rng.random((n, n)) - 0.5)
    neb = bb.fbm(n, rng, 3, 5)
    glow = np.clip((neb - 0.5) / 0.3, 0, 1) ** 2
    rgb = base[None, None, :] * shade[..., None] + glow[..., None] * np.array([0.06, 0.03, 0.10])
    silver = np.array([0.80, 0.78, 0.92])
    alpha = np.zeros((n, n), dtype=np.float32)

    def line(dist, hw):
        return np.clip(1 - (np.abs(dist) - hw) / px, 0, 1)

    # Círculo doble y círculo del sol
    for r0, hw, k in ((0.50, 0.0012, 0.5), (0.515, 0.0007, 0.4), (0.12, 0.0009, 0.45)):
        alpha = np.maximum(alpha, k * line(R - r0, hw))
    # Sol central: disco y 12 rayos
    alpha = np.maximum(alpha, 0.45 * np.clip((0.045 - R) / px + 0.5, 0, 1))
    da = np.abs(((A + 15.0) % 30.0) - 15.0)
    half_w = 0.006 * np.clip(1 - (R - 0.055) / 0.05, 0, 1)
    rays = np.clip((half_w - R * np.radians(da)) / px + 0.5, 0, 1) * ((R > 0.055) & (R < 0.105))
    alpha = np.maximum(alpha, 0.45 * rays)
    # Fases de la luna en un anillo
    m = 0.034
    for i in range(8):
        a = math.radians(TIP0 + 45.0 * i)
        cx, cy = 0.33 * math.cos(a), 0.33 * math.sin(a)
        j0, j1 = int((cx - m - 0.01 + S) / px), int((cx + m + 0.01 + S) / px) + 1
        i0, i1 = int((cy - m - 0.01 + S) / px), int((cy + m + 0.01 + S) / px) + 1
        Xs, Ys = X[i0:i1, j0:j1], Y[i0:i1, j0:j1]
        U = (Xs - cx) * -math.sin(a) + (Ys - cy) * math.cos(a)
        V = (Xs - cx) * math.cos(a) + (Ys - cy) * math.sin(a)
        dist = np.hypot(U, V)
        h = np.sqrt(np.maximum(m * m - V * V, 0))
        p = i / 8.0
        c = math.cos(2 * math.pi * p)
        lit = np.clip(((U - h * c) if p < 0.5 else (-h * c - U)) / px + 0.5, 0, 1)
        disc = np.clip((m - dist) / px + 0.5, 0, 1)
        win = np.maximum(0.55 * disc * lit, 0.4 * line(dist - m, 0.0007))
        alpha[i0:i1, j0:j1] = np.maximum(alpha[i0:i1, j0:j1], win)
    # Polvo de estrellas
    for _ in range(1400):
        i, j = rng.integers(1, n - 1, size=2)
        b = 0.15 + 0.5 * rng.random() ** 3
        alpha[i, j] = max(alpha[i, j], b)
        alpha[i - 1:i + 2, j - 1:j + 2] = np.maximum(alpha[i - 1:i + 2, j - 1:j + 2], b * 0.35)
    return rgb * (1 - alpha[..., None]) + silver * alpha[..., None]


felt_img = bb.save_png(os.path.join(TEXDIR, "pano_indigo.png"), felt_texture())
wood_img = bb.save_png(os.path.join(TEXDIR, "madera_wengue.png"),
                       bb.wood_texture(1024, (0.06, 0.04, 0.045), (0.20, 0.13, 0.12), seed=8, rings=18))
M = {
    "pano": bb.textured_material("Pano_Indigo", felt_img, roughness=0.95),
    "banda": bb.material("Banda_Indigo", (0.16, 0.085, 0.30), roughness=0.95),
    "madera": bb.textured_material("Madera_Wengue", wood_img, roughness=0.3),
    "madera_lisa": bb.material("Wengue_Oscuro", (0.06, 0.04, 0.045), roughness=0.5),
    "plata": bb.material("Metal_Plata", (0.82, 0.83, 0.86), metallic=1.0, roughness=0.25),
    "terciopelo": bb.material("Terciopelo_Violeta", (0.22, 0.06, 0.30), roughness=0.8),
    "hueco": bb.material("Tronera_Interior", (0.09, 0.03, 0.12), roughness=0.8),
    "amatista": bb.material("Cristal_Amatista", (0.62, 0.32, 0.95), roughness=0.08,
                            emission=(0.55, 0.25, 0.95), emission_strength=1.5),
    "bola_cristal": bb.material("Cristal_Bola", (0.55, 0.45, 0.85), roughness=0.05,
                                emission=(0.35, 0.2, 0.7), emission_strength=0.6),
    "nacar": bb.material("Nacar", (0.94, 0.92, 0.96), roughness=0.2),
}


# --- Barridos ---------------------------------------------------------------------------
def sweep(profile, uv_scale=None):
    rings = [[(x, y, FELT + z) for (x, y) in outline(d)] for (d, z) in profile]
    bm, vr = bb.loft_rings(rings, closed_profile=True)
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
    return [bb.new_object("corte", bb.cylinder(POCKET_R, FELT - 0.2, FELT + 0.1, (c.x, c.y), 56)) for c in POCKETS]


pano = slab(0.051, -0.03, 0.0, M["pano"], "Pano")
bb.planar_uv(pano, TEX_HALF)
bb.boolean_cut(pano, pocket_cutters(), M["hueco"])

CUSHION = [(0.010, 0.0), (0.0, 0.036), (0.004, 0.044), (0.052, 0.044), (0.052, 0.0)]
bandas = bb.new_object("Bandas", sweep(CUSHION), [M["banda"]])
bb.boolean_cut(bandas, pocket_cutters(), M["hueco"])

RAIL = [(0.05, -0.06), (0.05, 0.046), (W - 0.03, 0.046), (W - 0.014, 0.041), (W - 0.004, 0.030),
        (W, 0.014), (W, -0.035), (W - 0.010, -0.048), (W - 0.010, -0.06)]
baranda = bb.new_object("Baranda", sweep(RAIL, uv_scale=0.6), [M["madera"]])
bb.boolean_cut(baranda, pocket_cutters(), M["hueco"])

SKIRT = [(W - 0.04, -0.06), (W - 0.012, -0.06), (W - 0.012, -0.072), (W - 0.022, -0.082), (W - 0.022, -0.185),
         (W - 0.010, -0.195), (W - 0.010, -0.215), (W - 0.04, -0.215)]
faldon = bb.new_object("Faldon", sweep(SKIRT, uv_scale=0.6), [M["madera"]])
filete = bb.new_object("FileteFaldon", sweep([(W - 0.012, -0.0905), (W - 0.016, -0.0905), (W - 0.016, -0.0865),
                                               (W - 0.012, -0.0865)]), [M["plata"]])
fondo = slab(W - 0.035, -0.21, -0.19, M["madera_lisa"], "Fondo")


# --- Adornos de la baranda ---------------------------------------------------------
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


CUSHION_BACK = [Vector(p) for p in outline(0.052)]    # borde trasero de las bandas (con las puntas redondeadas)


def inside(poly, p):
    res = False
    for i in range(len(poly)):
        a, b = poly[i], poly[i - 1]
        if (a.y > p.y) != (b.y > p.y) and p.x < a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y):
            res = not res
    return res


def rail_arc_delta(c, out, rmid):
    """Semiancho angular del arco alrededor de la tronera que queda sobre la baranda (fuera de las bandas)."""
    delta = 0.0
    for k in range(1, 400):
        phi = math.pi * k / 400
        if inside(CUSHION_BACK, Vector((c.x + rmid * math.cos(out + phi), c.y + rmid * math.sin(out + phi)))):
            break
        delta = phi
    return delta


def flat_shape(points2d, thickness, mat, name, z0):
    """Pieza plana (polígono, puede ser cóncavo) con grosor, triangulada."""
    bm = bmesh.new()
    low = [bm.verts.new((x, y, z0)) for (x, y) in points2d]
    top = [bm.verts.new((x, y, z0 + thickness)) for (x, y) in points2d]
    n = len(points2d)
    bm.faces.new(top)
    bm.faces.new(list(reversed(low)))
    for i in range(n):
        bm.faces.new((low[i], low[(i + 1) % n], top[(i + 1) % n], top[i]))
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    return bb.new_object(name, bb.finish_solid(bm), [mat])


def star_pts(cx, cy, ro, ri, rot):
    return [(cx + (ro if i % 2 == 0 else ri) * math.cos(rot + math.pi * i / 5),
             cy + (ro if i % 2 == 0 else ri) * math.sin(rot + math.pi * i / 5)) for i in range(10)]


def crescent_pts(cx, cy, m, rot, seg=24):
    """Luna creciente: disco de radio m menos otro igual desplazado 0.45 m; abierta hacia 'rot'."""
    off = 0.45 * m
    xi = off / 2
    yi = math.sqrt(m * m - xi * xi)
    a_out = math.atan2(yi, xi)
    pts = []
    for j in range(seg + 1):     # arco exterior, por el lado contrario al desplazamiento
        a = a_out + (2 * math.pi - 2 * a_out) * j / seg
        pts.append((m * math.cos(a), m * math.sin(a)))
    a_in = math.atan2(yi, xi - off)
    for j in range(1, seg):      # arco interior de vuelta (lado izquierdo del disco desplazado, dentro del exterior)
        a = (2 * math.pi - a_in) - (2 * math.pi - 2 * a_in) * j / seg
        pts.append((off + m * math.cos(a), m * math.sin(a)))
    c, s = math.cos(rot), math.sin(rot)
    return [(cx + x * c - y * s, cy + x * s + y * c) for (x, y) in pts]


def crystal(base, r, h, tilt, tilt_dir):
    bm = bmesh.new()
    low = [bm.verts.new((r * math.cos(math.pi / 3 * i), r * math.sin(math.pi / 3 * i), 0)) for i in range(6)]
    top = [bm.verts.new((v.co.x, v.co.y, h)) for v in low]
    apex = bm.verts.new((0, 0, h + r * 1.4))
    for i in range(6):
        j = (i + 1) % 6
        bm.faces.new((low[i], low[j], top[j], top[i]))
        bm.faces.new((top[i], top[j], apex))
    bm.faces.new(list(reversed(low)))
    axis = Vector((-math.sin(tilt_dir), math.cos(tilt_dir), 0))
    bmesh.ops.rotate(bm, verts=bm.verts, matrix=Matrix.Rotation(tilt, 3, axis))
    bmesh.ops.translate(bm, vec=Vector(base), verts=bm.verts)
    return bb.finish_solid(bm)


z_top = FELT + 0.046
adornos, cristales = [], []
for k, c in enumerate(POCKETS):
    out = math.radians(TIP0 + 72.0 * k)
    # embocadura de terciopelo y filete de plata alrededor de la tronera
    d1 = rail_arc_delta(c, out, POCKET_R + 0.013)
    adornos.append(bb.new_object("Embocadura", arc_slab(c, out, POCKET_R - 0.001, POCKET_R + 0.026, d1,
                                                        z_top - 0.002, z_top + 0.004, 32), [M["terciopelo"]]))
    d2 = rail_arc_delta(c, out, POCKET_R + 0.029)
    adornos.append(bb.new_object("FileteEmbocadura", arc_slab(c, out, POCKET_R + 0.026, POCKET_R + 0.031, d2,
                                                              z_top - 0.002, z_top + 0.005, 32), [M["plata"]]))
    # racimo de cristales de amatista detrás de la tronera, sobre una peana de plata
    g = c + unit(TIP0 + 72.0 * k) * (POCKET_R + 0.058)
    peana = bb.lathe([(z_top - 0.001, 0.026), (z_top + 0.004, 0.026), (z_top + 0.008, 0.02)], 24, 'Z')
    bmesh.ops.translate(peana, vec=Vector((g.x, g.y, 0)), verts=peana.verts)
    adornos.append(bb.new_object("Peana", peana, [M["plata"]]))
    zc = z_top + 0.006
    cristales.append(bb.new_object("Cristal", crystal((g.x, g.y, zc), 0.011, 0.036, 0.12, out), [M["amatista"]]))
    for s in (-1, 1):
        dirv = unit(TIP0 + 72.0 * k + s * 100)
        cristales.append(bb.new_object("Cristal", crystal((g.x + dirv.x * 0.011, g.y + dirv.y * 0.011, zc), 0.007, 0.02,
                                                          0.45, out + s * math.radians(100)), [M["amatista"]]))
    # estrellas de nácar a lo largo de los dos lados que salen de esta entrada, y luna en el vértice interior
    v = inner_vertex(k, SIGHT_D)
    a_end = POCKETS[k] + (DIST0 + SIGHT_D) * N_OUT[k]
    b_end = POCKETS[(k + 1) % NP] + (DIST0 + SIGHT_D) * N_IN[(k + 1) % NP]
    for (p0, nrm) in ((a_end, N_OUT[k]), (b_end, N_IN[(k + 1) % NP])):
        for t in (1 / 3, 2 / 3):
            p = p0 + (v - p0) * t
            adornos.append(flat_shape(star_pts(p.x, p.y, 0.015, 0.0062, math.atan2(nrm.y, nrm.x)), 0.0012,
                                      M["nacar"], "Estrella", z_top))
    adornos.append(flat_shape(crescent_pts(v.x, v.y, 0.022, math.atan2(v.y, v.x) + math.pi), 0.0012,
                              M["plata"], "Luna", z_top))
adornos_ob = bb.join_into("Adornos", adornos)
cristales_ob = bb.join_into("Cristales", cristales)

# --- Troneras (bolsas de terciopelo) -----------------------------------------------------
cups = []
for c in POCKETS:
    prof = [(FELT - 0.001, POCKET_R - 0.0008), (FELT - 0.03, POCKET_R - 0.0008), (FELT - 0.075, POCKET_R - 0.014),
            (FELT - 0.11, 0.055), (FELT - 0.128, 0.028)]
    rings = [[(c.x + r * math.cos(2 * math.pi * i / 48), c.y + r * math.sin(2 * math.pi * i / 48), z) for i in range(48)]
             for (z, r) in prof]
    bm, vr = bb.loft_rings(rings, closed_profile=False)
    bb.fan_cap(bm, vr[-1], (c.x, c.y, FELT - 0.133))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.003)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    cups.append(bb.new_object("Tronera", bm, [M["terciopelo"]]))
troneras = bb.join_into("Troneras", cups)

# --- Patas torneadas sobre bolas de cristal (una bajo cada punta) ------------------------
LEG_TOP = FELT - 0.215
leg_prof = [(0.125, 0.05), (0.15, 0.072), (0.19, 0.064), (0.24, 0.07), (0.31, 0.1), (0.37, 0.108), (0.42, 0.092),
            (0.46, 0.066), (0.49, 0.06), (0.515, 0.075), (0.54, 0.09), (LEG_TOP, 0.09)]
cup_prof = [(0.088, 0.035), (0.098, 0.056), (0.112, 0.062), (0.128, 0.055)]
legs, balls = [], []
for k in range(NP):
    p = unit(TIP0 + 72.0 * k) * LEG_R
    leg = bb.new_object("Pata", bb.lathe(leg_prof, 32, 'Z'), [M["madera"]])
    leg.location = (p.x, p.y, 0)
    cupo = bb.new_object("Garra", bb.lathe(cup_prof, 32, 'Z'), [M["plata"]])
    cupo.location = (p.x, p.y, 0)
    ring = bb.new_object("AroPata", bb.lathe([(0.525, 0.094), (0.537, 0.094)], 32, 'Z'), [M["plata"]])
    ring.location = (p.x, p.y, 0)
    s = bmesh.new()
    bmesh.ops.create_uvsphere(s, u_segments=32, v_segments=16, radius=0.062)
    bmesh.ops.translate(s, vec=Vector((p.x, p.y, 0.062)), verts=s.verts)
    balls.append(bb.new_object("BolaCristal", s, [M["bola_cristal"]]))
    legs += [leg, cupo, ring]
for o in legs:
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    if o.data.materials[0] == M["madera"]:
        xs = [v.co.x for v in o.data.vertices]
        ys = [v.co.y for v in o.data.vertices]
        bb.cylindrical_uv(o, 0.6, ((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2))
patas = bb.join_into("Patas", legs + balls)

# --- Acabado ---------------------------------------------------------------------------
for ob in [o for o in bpy.context.scene.objects if o.type == 'MESH']:
    bb.smooth_by_angle(ob, 40.0 if ob.name != "Cristales" else 5.0)


# --- Datos para la física ---------------------------------------------------------------
def to_unity(x, y):
    return [round(-x, 4), round(-y, 4)]   # Blender (x, y) -> Unity (x, z)


# Boca de la tronera: distancia entre los puntos donde la banda corta el círculo de la tronera
t_tip = (TIPS[0] - POCKETS[0]).length
cos_a = (TIPS[0] - INNER[0]).normalized().dot(TIPS[0].normalized())
tt = t_tip * cos_a + math.sqrt((t_tip * cos_a) ** 2 - (t_tip ** 2 - POCKET_R ** 2))
half_angle = math.acos(cos_a)
mouth = 2 * tt * math.sin(half_angle)

geo = {
    "descripcion": "Mesa en estrella Mistica. Origen en el suelo, centro de la mesa. Unity (x,z) = (-x_blender, -y_blender).",
    "alturaPano": FELT, "radioBola": BALL_R,
    "zonaJuego": {"forma": "estrella", "puntas": NP, "radioPuntas": R_TIP, "radioInterior": R_IN,
                  "contorno_blender": [[round(p.x, 4), round(p.y, 4)] for p in POLY],
                  "contorno_unity": [to_unity(p.x, p.y) for p in POLY]},
    "alturaNarizBanda": 0.036,
    "troneras": [{"blender": [round(c.x, 4), round(c.y, 4)], "unity": to_unity(c.x, c.y), "radio": POCKET_R} for c in POCKETS],
    "bocaTronera": round(mouth, 4),
    "obstaculos": [],
}
with open(os.path.join(FOLDER, NAME + "_geometria.json"), "w", encoding="utf-8") as fh:
    json.dump(geo, fh, indent=2, ensure_ascii=False)
print("boca de tronera (m):", round(mouth, 4), " ángulo de la punta (grados):", round(2 * math.degrees(half_angle), 1),
      " area de juego (m2):", round(5 * R_TIP * R_IN * math.sin(math.radians(36)), 2))

for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        print(o.name, len(o.data.polygons), "caras", tuple(round(v, 3) for v in o.dimensions))

if __name__ == "__main__" and not globals().get("SOLO_CONSTRUIR"):
    print(bb.save_and_export(NAME, UNITY_SUB, group="Mesas"))
    dest = os.path.join(bb.UNITY_ART, UNITY_SUB, "Textures")
    os.makedirs(dest, exist_ok=True)
    for f in os.listdir(TEXDIR):
        shutil.copy2(os.path.join(TEXDIR, f), os.path.join(dest, f))
