"""
Mesa alternativa 4: CIRCUITO (la Gran Final, estética Tokyo night / JDM).

Una mesa de billar con forma de estadio, como una pista de carreras vista desde arriba:
  - Zona de juego en estadio: rectas de 1.40 m y curvas de radio 0.75 m (3.00 x 1.50 m de nariz a nariz).
  - Isla central concéntrica (radio 0.15 m): la pista queda de 0.60 m de ancho y las bolas la rodean.
    La isla es un obstáculo («Obstaculo_Isla») con bordillos rojos y blancos; encima, boxes y una grada
    en miniatura (bajos, para no tapar el tiro) y sitio para aparcar los coches teledirigidos.
  - 6 troneras en el contorno exterior: 2 a mitad de recta y 4 en las curvas (a 50° del eje).
  - 3 pilas de neumáticos («Obstaculo_Tope_Neumaticos_N»): son los topes de la rareza Pinball.
  - Paño gris «asfalto» con líneas de borde, línea central discontinua, bordillos en las curvas,
    meta a cuadros en la recta del fondo y los puntos de salida en la recta cercana.
  - Bandas lacadas en negro, faldón con vinilos magenta y cian y una tira de neón debajo.

Origen en el suelo, en el centro de la mesa. Unity (x, z) = (-x_blender, -y_blender).
La salida va por la recta cercana al jugador (Unity z < 0) y la meta, en la del fondo (Unity z > 0).
Las medidas para la física y la línea de carrera de los coches van en MesaCircuito_geometria.json.
"""
import importlib, sys, math, os, json, shutil
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

NAME = "MesaCircuito"
UNITY_SUB = "MesasAlternativas"
FOLDER = os.path.join(bb.ROOT, "Mesas", NAME)
TEXDIR = os.path.join(FOLDER, "texturas")
os.makedirs(TEXDIR, exist_ok=True)

# --- Medidas ---------------------------------------------------------------
FELT = 0.785
BALL_R = 0.028575
S = 0.70                # media recta (centros de las curvas en x = ±S)
R = 0.75                # radio de la zona de juego en las curvas (nariz de la banda)
RI = 0.15               # radio de la isla central
ISLA_H = 0.045          # alto de la isla sobre el paño (como la banda)
W = 0.15                # de la nariz al borde exterior de la baranda
CAP = 28                # segmentos por curva
POCKET_R = 0.068
POCKET_OFF = 0.012
RACE_R = (R + RI) / 2   # línea de carrera: por el centro de la pista
HX, HY = S + R + 0.07, R + 0.07     # media textura (cubre paño y bandas)

bb.clear_scene()


def to_unity(x, y):
    return [round(-x, 4), round(-y, 4)]


def stadium(d, r=R, n=CAP):
    """Contorno antihorario del estadio de radio r + d (curva derecha y luego izquierda)."""
    pts = []
    rr = r + d
    for i in range(n + 1):
        a = -math.pi / 2 + math.pi * i / n
        pts.append((S + rr * math.cos(a), rr * math.sin(a)))
    for i in range(n + 1):
        a = math.pi / 2 + math.pi * i / n
        pts.append((-S + rr * math.cos(a), rr * math.sin(a)))
    return pts


# Troneras: a mitad de cada recta y en las curvas a ±50° del eje largo.
RP = R + POCKET_OFF
A50 = math.radians(50)
POCKETS = [(0.0, RP), (0.0, -RP),
           (S + RP * math.cos(A50), RP * math.sin(A50)), (S + RP * math.cos(A50), -RP * math.sin(A50)),
           (-S - RP * math.cos(A50), RP * math.sin(A50)), (-S - RP * math.cos(A50), -RP * math.sin(A50))]
POCKET_RADII = [POCKET_R - 0.004, POCKET_R - 0.004, POCKET_R, POCKET_R, POCKET_R, POCKET_R]

# Neumáticos (Blender): en el vértice de cada curva, junto a la banda, y uno en la recta de la meta.
TIRES = [(S + R - 0.085, 0.0), (-S - R + 0.085, 0.0), (0.35, -0.62)]
TIRE_R, TIRE_H = 0.04, 0.05

# Salida (Unity): cabecera y pie en la recta cercana (z = -0.45 → Blender y = +0.45).
HEAD_U, FOOT_U = (-0.6, -0.45), (0.3, -0.45)


# --- Texturas (colores sRGB; fila 0 = abajo = Blender y mínima) -------------------------------
def srgb(c):
    return np.array(c, dtype=np.float32)


def felt_texture(w=2048):
    h = int(round(w * HY / HX))
    rng = np.random.default_rng(7)
    xs = (np.arange(w) + 0.5) / w * 2 * HX - HX
    ys = (np.arange(h) + 0.5) / h * 2 * HY - HY
    X, Y = np.meshgrid(xs, ys)
    px = np.maximum(np.abs(X) - S, 0.0)
    dc = np.sqrt(px * px + Y * Y)            # distancia al eje de la pista (centro de curva o recta)
    d_out = dc - R                           # < 0 dentro de la zona de juego
    d_isl = dc - RI                          # > 0 fuera de la isla
    curve = np.abs(X) > S
    # Parámetro a lo largo de la pista (para rayas y discontinuas)
    ang = np.arctan2(Y, X - np.sign(X) * S)
    along = np.where(curve, np.abs(ang) * dc, X)

    asphalt = srgb((0.165, 0.17, 0.185))
    grain = 1 + 0.10 * (rng.random((h, w)) - 0.5) + 0.06 * (bb.fbm(max(w, h), rng, 8, 4)[:h, :w] - 0.5)
    img = asphalt[None, None, :] * grain[..., None]
    speck = rng.random((h, w)) > 0.985
    img[speck] *= 1.6

    white = srgb((0.93, 0.93, 0.9))
    red = srgb((0.78, 0.12, 0.10))
    grey = srgb((0.6, 0.6, 0.6))

    def paint(mask, color, alpha=1.0):
        img[mask] = img[mask] * (1 - alpha) + color * alpha

    # Bordillos (curvas): junto a la banda y junto a la isla, rayas rojas y blancas de ~5 cm
    stripe_out = (np.floor(np.abs(ang) * R / 0.05) % 2 == 0)
    stripe_in = (np.floor(np.abs(ang) * RI / 0.035) % 2 == 0)
    curb_out = curve & (d_out > -0.03) & (d_out <= 0)
    curb_in = curve & (d_isl >= 0) & (d_isl < 0.025)
    paint(curb_out & stripe_out, red); paint(curb_out & ~stripe_out, white)
    paint(curb_in & stripe_in, red); paint(curb_in & ~stripe_in, white)
    # Bandas (fuera del contorno): rayas en las curvas, goma gris oscura en las rectas
    band = d_out > 0
    paint(band & curve & stripe_out, red); paint(band & curve & ~stripe_out, white)
    paint(band & ~curve, srgb((0.11, 0.11, 0.12)))
    # Líneas de borde (13 mm, a 4 cm de la banda y de la isla)
    paint((np.abs(d_out + 0.045) < 0.0065), white, 0.9)
    paint((np.abs(d_isl - 0.04) < 0.0065), white, 0.9)
    # Línea central discontinua
    dash = (np.floor(along / 0.06) % 2 == 0)
    paint((np.abs(dc - RACE_R) < 0.004) & dash & (d_out < 0), grey, 0.7)
    # Meta a cuadros: recta del fondo (Unity z > 0 → Blender y < 0), en x = 0
    meta = (np.abs(X) < 0.036) & (Y < -RI) & (d_out < 0)
    checker = ((np.floor((X + 0.036) / 0.024) + np.floor(Y / 0.024)) % 2 == 0)
    paint(meta & checker, white); paint(meta & ~checker, srgb((0.03, 0.03, 0.03)))
    # Puntos de salida (cabecera y pie)
    for (ux, uz) in (HEAD_U, FOOT_U):
        bx, by = -ux, -uz
        paint(((X - bx) ** 2 + (Y - by) ** 2) < 0.008 ** 2, white)
    return img


def curb_texture(w=512, h=32):
    """Rayas rojas y blancas para los costados de la isla (se repiten a lo largo del contorno)."""
    img = np.zeros((h, w, 3), dtype=np.float32)
    for i in range(w):
        img[:, i] = (0.78, 0.12, 0.10) if (i // 64) % 2 == 0 else (0.93, 0.93, 0.9)
    return img


felt_img = bb.save_png(os.path.join(TEXDIR, "pano_asfalto.png"), felt_texture())
curb_img = bb.save_png(os.path.join(TEXDIR, "bordillo.png"), curb_texture())
M = {
    "pano": bb.textured_material("Pano_Asfalto", felt_img, roughness=0.95),
    "banda": bb.textured_material("Banda_Asfalto", felt_img, roughness=0.95),
    "laca": bb.material("Laca_Negra", (0.025, 0.025, 0.03), roughness=0.22),
    "laca_mate": bb.material("Laca_Negra_Mate", (0.04, 0.04, 0.045), roughness=0.6),
    "metal": bb.material("Metal_Cromado", (0.8, 0.8, 0.82), metallic=1.0, roughness=0.2),
    "hueco": bb.material("Tronera_Interior", (0.03, 0.03, 0.035), roughness=0.7),
    "goma": bb.material("Goma_Negra", (0.025, 0.025, 0.025), roughness=0.65),
    "rayita": bb.material("Pintura_Blanca", (0.92, 0.92, 0.9), roughness=0.5),
    "vin_mag": bb.material("Vinilo_Magenta", (1.0, 0.18, 0.53), roughness=0.4),
    "vin_cian": bb.material("Vinilo_Cian", (0.18, 0.9, 1.0), roughness=0.4),
    "neon": bb.material("Neon_Magenta", (1.0, 0.18, 0.53), emission=(1.0, 0.18, 0.53), emission_strength=4.0),
    "bordillo": bb.textured_material("Bordillo_Isla", curb_img, roughness=0.6),
    "hormigon": bb.material("Hormigon_Isla", (0.36, 0.36, 0.38), roughness=0.85),
    "box": bb.material("Boxes_Pared", (0.85, 0.85, 0.88), roughness=0.5),
    "box_puerta": bb.material("Boxes_Puerta", (0.06, 0.06, 0.08), roughness=0.6),
    "box_luz": bb.material("Neon_Boxes", (1.0, 0.75, 0.35), emission=(1.0, 0.75, 0.35), emission_strength=3.0),
    "asiento_m": bb.material("Grada_Magenta", (0.9, 0.2, 0.5), roughness=0.5),
    "asiento_c": bb.material("Grada_Cian", (0.2, 0.75, 0.9), roughness=0.5),
    "asiento_a": bb.material("Grada_Ambar", (0.95, 0.7, 0.2), roughness=0.5),
}


# --- Barridos a lo largo del contorno --------------------------------------------------------
def sweep(profile, r=R, uv_scale=None):
    rings = [[(x, y, FELT + z) for (x, y) in stadium(d, r)] for (d, z) in profile]
    bm, vr = bb.loft_rings(rings, closed_profile=True)
    if uv_scale:
        bb.loft_uv(bm, vr, closed_profile=True, scale=uv_scale)
    return bb.finish_solid(bm)


def pocket_cutters():
    return [bb.new_object("corte", bb.cylinder(r, FELT - 0.2, FELT + 0.1, c, 48)) for c, r in zip(POCKETS, POCKET_RADII)]


# Paño: losa con la textura, recortada por las troneras
rings = [[(x, y, FELT + z) for (x, y) in stadium(0.051)] for z in (-0.03, 0.0)]
bm, vr = bb.loft_rings(rings, closed_profile=False)
bb.fan_cap(bm, vr[1], (0, 0, FELT))
bb.fan_cap(bm, vr[0], (0, 0, FELT - 0.03))
pano = bb.new_object("Pano", bb.finish_solid(bm), [M["pano"]])
bb.planar_uv(pano, HX, half_y=HY)
bb.boolean_cut(pano, pocket_cutters(), M["hueco"])

# Bandas (nariz a 36 mm), forradas con la misma textura (rayas de bordillo en las curvas)
CUSHION = [(0.010, 0.0), (0.0, 0.036), (0.004, 0.044), (0.052, 0.044), (0.052, 0.0)]
bandas = bb.new_object("Bandas", sweep(CUSHION), [M["banda"]])
bb.planar_uv(bandas, HX, half_y=HY)
bb.boolean_cut(bandas, pocket_cutters(), M["hueco"])

# Baranda lacada en negro
RAIL = [(0.05, -0.06), (0.05, 0.046), (W - 0.03, 0.046), (W - 0.014, 0.041), (W - 0.004, 0.030),
        (W, 0.014), (W, -0.035), (W - 0.010, -0.048), (W - 0.010, -0.06)]
baranda = bb.new_object("Baranda", sweep(RAIL), [M["laca"]])
bb.boolean_cut(baranda, pocket_cutters(), M["hueco"])

# Faldón negro con dos vinilos (magenta y cian) y tablero de fondo
SKIRT = [(W - 0.04, -0.06), (W - 0.012, -0.06), (W - 0.012, -0.215), (W - 0.04, -0.215)]
faldon = bb.new_object("Faldon", sweep(SKIRT), [M["laca_mate"]])
vinilos = [bb.new_object("Vinilo", sweep([(W - 0.0115, -0.115), (W - 0.0105, -0.115), (W - 0.0105, -0.10), (W - 0.0115, -0.10)]), [M["vin_mag"]]),
           bb.new_object("Vinilo", sweep([(W - 0.0115, -0.135), (W - 0.0105, -0.135), (W - 0.0105, -0.127), (W - 0.0115, -0.127)]), [M["vin_cian"]])]
vin = bb.join_into("Vinilos", vinilos)
rings = [[(x, y, FELT + z) for (x, y) in stadium(W - 0.035)] for z in (-0.21, -0.19)]
bm, vr = bb.loft_rings(rings, closed_profile=False)
bb.fan_cap(bm, vr[1], (0, 0, FELT - 0.19))
bb.fan_cap(bm, vr[0], (0, 0, FELT - 0.21))
fondo = bb.new_object("Fondo", bb.finish_solid(bm), [M["laca_mate"]])

# Tira de neón bajo el faldón (ilumina el suelo)
neon = bb.new_object("Neon_Bajos", sweep([(W - 0.034, -0.222), (W - 0.018, -0.222), (W - 0.018, -0.216), (W - 0.034, -0.216)]), [M["neon"]])


# --- Isla central -------------------------------------------------------------------------
def island_ring(d, z, n=12):
    return [(x, y, FELT + z) for (x, y) in stadium(d, RI, n)]


ring_lo, ring_hi = island_ring(0.0, 0.0), island_ring(0.0, ISLA_H)
bm, vr = bb.loft_rings([ring_lo, ring_hi], closed_profile=False)
bb.loft_uv(bm, vr, closed_profile=False, scale=0.25)
bb.fan_cap(bm, vr[1], (0, 0, FELT + ISLA_H), mat_index=1)
bb.fan_cap(bm, vr[0], (0, 0, FELT), mat_index=1)
isla = bb.new_object("Obstaculo_Isla", bb.finish_solid(bm), [M["bordillo"], M["hormigon"]])

z_top = FELT + ISLA_H
deco = []
# Boxes (Unity este = Blender x < 0): edificio bajo con tres puertas a cada lado y rótulo
bx0, bx1 = -0.75, -0.36
deco.append(bb.new_object("Boxes", bb.box((bx1 - bx0, 0.17, 0.03), ((bx0 + bx1) / 2, 0, z_top + 0.015), bevel=0.002), [M["box"]]))
deco.append(bb.new_object("BoxesTejado", bb.box((bx1 - bx0 + 0.02, 0.2, 0.006), ((bx0 + bx1) / 2, 0, z_top + 0.033)), [M["laca"]]))
for side in (1, -1):
    for k in range(3):
        cx = bx0 + (bx1 - bx0) * (k + 0.5) / 3
        deco.append(bb.new_object("Puerta", bb.box((0.09, 0.004, 0.022), (cx, side * 0.0855, z_top + 0.012)), [M["box_puerta"]]))
        deco.append(bb.new_object("LuzPuerta", bb.box((0.09, 0.005, 0.003), (cx, side * 0.0858, z_top + 0.025)), [M["box_luz"]]))
rot = bb.text_object("BOXES", 0.022, "RotuloBoxes")
rot.data.materials.append(M["box_luz"])
rot.rotation_euler = (math.radians(90), 0, math.radians(180))   # de cara al jugador (Blender +Y = Unity -Z)
rot.location = ((bx0 + bx1) / 2, 0.1005, z_top + 0.045)
deco.append(rot)
# Grada (Unity oeste = Blender x > 0): tres escalones a cada lado, cada fila de un color
gx0, gx1 = 0.36, 0.75
for side in (1, -1):
    for k, mat in enumerate((M["asiento_a"], M["asiento_c"], M["asiento_m"])):
        depth = 0.04
        y_out = side * (0.13 - k * depth)
        h = 0.012 * (k + 1)
        deco.append(bb.new_object("Grada", bb.box((gx1 - gx0, depth, h), ((gx0 + gx1) / 2, y_out - side * depth / 2, z_top + h / 2)), [mat]))
deco_ob = bb.join_into("Isla_Decoracion", deco)


# --- Pilas de neumáticos (topes de la rareza Pinball) -----------------------------------------
def tire_stack(name, cx, cy):
    parts = []
    n = 3
    h = TIRE_H / n
    for k in range(n):
        z = FELT + k * h
        prof = [(z + 0.001, TIRE_R - 0.004), (z + 0.004, TIRE_R), (z + h - 0.004, TIRE_R), (z + h - 0.001, TIRE_R - 0.004),
                (z + h - 0.001, 0.022), (z + 0.001, 0.022)]
        parts.append(bb.new_object("Neumatico", bb.lathe(prof, 28, 'Z'), [M["goma"]]))
    # Franja blanca en el de arriba
    zt = FELT + TIRE_H
    parts.append(bb.new_object("Franja", bb.lathe([(zt - 0.0005, TIRE_R - 0.012), (zt + 0.0008, TIRE_R - 0.012), (zt + 0.0008, TIRE_R - 0.007), (zt - 0.0005, TIRE_R - 0.007)], 28, 'Z'), [M["rayita"]]))
    for p in parts:
        p.location = (cx, cy, 0)
    ob = bb.join_into(name, parts)
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    return ob


for i, (tx, ty) in enumerate(TIRES):
    tire_stack(f"Obstaculo_Tope_Neumaticos_{i + 1}", tx, ty)

# --- Troneras (bolsas de goma negra) -----------------------------------------------------------
cups = []
for (px, py), pr in zip(POCKETS, POCKET_RADII):
    prof = [(FELT - 0.001, pr - 0.0008), (FELT - 0.03, pr - 0.0008), (FELT - 0.07, pr - 0.010),
            (FELT - 0.105, 0.047), (FELT - 0.122, 0.024)]
    rings = [[(px + r * math.cos(2 * math.pi * i / 40), py + r * math.sin(2 * math.pi * i / 40), z) for i in range(40)]
             for (z, r) in prof]
    bm, vr = bb.loft_rings(rings, closed_profile=False)
    bb.fan_cap(bm, vr[-1], (px, py, FELT - 0.127))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.003)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    cups.append(bb.new_object("Tronera", bm, [M["goma"]]))
troneras = bb.join_into("Troneras", cups)

# --- Marcas blancas en la baranda (para apuntar), en las rectas -------------------------------
marks = []
for sx in (-0.525, -0.175, 0.175, 0.525):
    for sy in (1, -1):
        y = sy * (R + 0.05 + (W - 0.08) / 2)
        marks.append(bb.new_object("Marca", bb.box((0.024, 0.007, 0.0012), (sx, y, FELT + 0.0466)), [M["rayita"]]))
marcas = bb.join_into("Marcas", marks)

# --- Patas: columnas negras con pie cromado ----------------------------------------------------
LEG_TOP = FELT - 0.215
legs = []
for (cx, cy) in ((0.55, 0.55), (-0.55, 0.55), (0.55, -0.55), (-0.55, -0.55), (1.25, 0.0), (-1.25, 0.0)):
    leg = bb.new_object("Pata", bb.lathe([(0.0, 0.07), (0.03, 0.07), (0.05, 0.055), (LEG_TOP - 0.03, 0.055), (LEG_TOP, 0.065)], 28, 'Z'), [M["laca"]])
    pie = bb.new_object("PiePata", bb.lathe([(0.0, 0.085), (0.012, 0.085), (0.02, 0.072)], 28, 'Z'), [M["metal"]])
    for o in (leg, pie):
        o.location = (cx, cy, 0)
        legs.append(o)
for o in legs:
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
patas = bb.join_into("Patas", legs)

for ob in [o for o in bpy.context.scene.objects if o.type == 'MESH']:
    bb.smooth_by_angle(ob, 40.0)


# --- Datos para la física y los coches teledirigidos -------------------------------------------
def race_line_unity(n=16):
    """Bucle por el centro de la pista (Unity), antihorario visto desde arriba, empezando en la meta."""
    pts = [(0.0, RACE_R)]
    for i in range(n + 1):
        a = math.pi / 2 + math.pi * i / n
        pts.append((-S + RACE_R * math.cos(a), RACE_R * math.sin(a)))
    for i in range(n + 1):
        a = -math.pi / 2 + math.pi * i / n
        pts.append((S + RACE_R * math.cos(a), RACE_R * math.sin(a)))
    return [[round(x, 4), round(z, 4)] for (x, z) in pts]


contour_unity = [to_unity(x, y) for (x, y) in stadium(0.0)]
geo = {
    "descripcion": "Mesa Circuito (estadio con isla central). Origen en el suelo, centro de la mesa. Unity (x,z) = (-x_blender, -y_blender).",
    "alturaPano": FELT, "radioBola": BALL_R,
    "zonaJuego": {"forma": "poligono", "contorno_unity": contour_unity, "rectaMedia": S, "radioCurva": R, "radioIsla": RI},
    "alturaNarizBanda": 0.036,
    "troneras": [{"blender": [round(x, 4), round(y, 4)], "unity": to_unity(x, y), "radio": r} for (x, y), r in zip(POCKETS, POCKET_RADII)],
    "obstaculos": [{"tipo": "estadio", "nombre": "Obstaculo_Isla", "centro_unity": [0, 0], "rectaMedia": S, "radio": RI, "alto": ISLA_H}] +
                  [{"tipo": "cilindro", "nombre": f"Obstaculo_Tope_Neumaticos_{i + 1}", "centro_blender": [round(x, 4), round(y, 4)],
                    "centro_unity": to_unity(x, y), "radio": TIRE_R, "alto": TIRE_H} for i, (x, y) in enumerate(TIRES)],
    "puntoCabeza_unity": list(HEAD_U), "puntoPie_unity": list(FOOT_U), "direccionTriangulo_unity": [1, 0],
    "lineaCarrera_unity": race_line_unity(),
}
with open(os.path.join(FOLDER, NAME + "_geometria.json"), "w", encoding="utf-8") as fh:
    json.dump(geo, fh, indent=2, ensure_ascii=False)

total = 0
for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        total += sum(len(p.vertices) - 2 for p in o.data.polygons)
        print(o.name, len(o.data.polygons), "caras", tuple(round(v, 3) for v in o.dimensions))
print("triángulos aprox.:", total)

if __name__ == "__main__" and not globals().get("SOLO_CONSTRUIR"):
    print(bb.save_and_export(NAME, UNITY_SUB, group="Mesas"))
    if bb.copiar_activo():
        dest = os.path.join(bb.UNITY_ART, UNITY_SUB, "Textures")
        os.makedirs(dest, exist_ok=True)
        for f in os.listdir(TEXDIR):
            shutil.copy2(os.path.join(TEXDIR, f), os.path.join(dest, f))
