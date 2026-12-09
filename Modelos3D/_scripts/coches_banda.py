"""
Coches de la banda de Kanjo (Gran Final, estética Tokyo night / JDM). Diseños originales, sin marcas ni logos.

  - «Hatch»: compacto cuadrado, cabina adelantada, portón casi vertical, aletas anchas y spoiler de techo.
  - «Ancho»: cupé bajo y ensanchado, capó largo, trasera fastback, alerón grande sobre soportes y canards.

La carrocería es un «loft» de secciones (estilo low-poly facetado): el cristal sale de las caras del habitáculo
(tintado, envolvente), con franja de vinilo por el centro del capó, techo y maletero, dorsales en las puertas,
faros y pilotos emisivos («Neon_…») y una tira de luz bajo el chasis. Las ruedas son objetos aparte con el
origen en su eje (Unity las hace girar) y se llaman «Rueda_…».

Mira hacia -Y (como el resto de modelos). build_car() lo reutiliza coche_rc.py para la miniatura teledirigida.
Se guardan en Modelos3D/Props/CochesBanda/<Nombre>/.
"""
import importlib, sys, math, os
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
import bmesh
from mathutils import Vector, Matrix

# Secciones: (y desde el morro en fracción de la longitud, alto del bajo, semiancho bajo, alto de la cintura,
#             semiancho de la cintura, alto del techo, semiancho del techo). Techo <= cintura+0.06 = sin habitáculo.
HATCH = dict(
    name="CocheHatch", length=3.9, width=1.78, wheelbase=2.42, wheel_r=0.31, wheel_w=0.22, flare=0.07,
    paint=(0.95, 0.76, 0.18), stripe=(0.05, 0.05, 0.06), glow=(0.18, 0.9, 1.0), number="07",
    sections=[(0.00, 0.30, 0.70, 0.62, 0.78, 0.66, 0.68),
              (0.05, 0.24, 0.80, 0.78, 0.84, 0.82, 0.76),
              (0.20, 0.22, 0.82, 0.86, 0.84, 0.90, 0.78),
              (0.30, 0.22, 0.82, 0.90, 0.84, 1.08, 0.70),
              (0.42, 0.22, 0.82, 0.92, 0.84, 1.40, 0.64),
              (0.60, 0.22, 0.82, 0.92, 0.84, 1.42, 0.64),
              (0.82, 0.22, 0.82, 0.92, 0.84, 1.40, 0.62),
              (0.95, 0.24, 0.80, 0.92, 0.82, 1.30, 0.58),
              (1.00, 0.30, 0.72, 0.86, 0.72, 1.20, 0.50)],
    wing="techo",
)
ANCHO = dict(
    name="CocheAncho", length=4.5, width=1.98, wheelbase=2.6, wheel_r=0.33, wheel_w=0.27, flare=0.10,
    paint=(0.90, 0.19, 0.48), stripe=(0.95, 0.95, 0.95), glow=(1.0, 0.18, 0.53), number="22",
    sections=[(0.00, 0.20, 0.72, 0.50, 0.76, 0.52, 0.62),
              (0.04, 0.16, 0.86, 0.62, 0.88, 0.66, 0.80),
              (0.25, 0.16, 0.90, 0.72, 0.90, 0.76, 0.84),
              (0.38, 0.16, 0.90, 0.76, 0.90, 0.82, 0.80),
              (0.48, 0.16, 0.90, 0.80, 0.90, 1.18, 0.62),
              (0.62, 0.16, 0.90, 0.82, 0.92, 1.22, 0.60),
              (0.78, 0.16, 0.92, 0.84, 0.92, 1.04, 0.62),
              (0.92, 0.18, 0.92, 0.86, 0.90, 0.92, 0.84),
              (1.00, 0.24, 0.86, 0.80, 0.82, 0.86, 0.70)],
    wing="gt",
)


def mats(p, prefix="Coche"):
    n = p["name"]
    return {
        "pintura": bb.material(f"{n}_Pintura" if prefix == "Coche" else "RC_Pintura", p["paint"], roughness=0.25),
        "vinilo": bb.material(f"{n}_Vinilo", p["stripe"], roughness=0.35),
        "cristal": bb.material("Coche_Cristal", (0.04, 0.05, 0.07), roughness=0.08),
        "negro": bb.material("Coche_NegroMate", (0.03, 0.03, 0.035), roughness=0.6),
        "goma": bb.material("Coche_Goma", (0.025, 0.025, 0.025), roughness=0.8),
        "llanta": bb.material("Coche_Llanta_Metal", (0.62, 0.48, 0.25), metallic=1.0, roughness=0.3),
        "faro": bb.material("Neon_Faros", (1.0, 0.97, 0.88), emission=(1.0, 0.97, 0.88), emission_strength=4.0),
        "piloto": bb.material("Neon_Pilotos", (1.0, 0.1, 0.08), emission=(1.0, 0.1, 0.08), emission_strength=3.0),
        "bajos": bb.material(f"Neon_Bajos_{n}", p["glow"], emission=p["glow"], emission_strength=5.0),
        "dorsal": bb.material("Coche_Dorsal", (0.95, 0.95, 0.93), roughness=0.5),
    }


def ring(sec, L):
    """Puntos (x, y, z) de una sección, empezando abajo a la derecha y en sentido antihorario visto desde delante."""
    f, zb, hwl, zbelt, hwb, zroof, hwr = sec
    y = -L / 2 + f * L
    green = zroof > zbelt + 0.06
    base = hwb - (0.05 if green else 0.02)
    right = [(hwl * 0.92, zb), (hwl, zb + 0.1), (hwb, zbelt), (base, zbelt + 0.03), (hwr, zroof - 0.04), (hwr * 0.55, zroof)]
    pts = right + [(-x, z) for (x, z) in reversed(right)]
    return [(x, y, z) for (x, z) in pts], green


def body(p, M, simple=False):
    L = p["length"]
    rings, greens = zip(*(ring(s, L) for s in p["sections"]))
    bm, vr = bb.loft_rings(list(rings), closed_profile=False)
    # Tapas (morro y trasera)
    bm.faces.new(list(reversed(vr[0])))
    bm.faces.new(vr[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    n = len(rings[0])
    half = n // 2
    for f in bm.faces:
        c = f.calc_center_median()
        nz = f.normal.z
        # Cristal: caras del habitáculo (por encima de la cintura) que no son el techo plano
        zbelt = max(s[3] for s in p["sections"])
        if c.z > zbelt + 0.04 and abs(nz) < 0.86 and abs(f.normal.y) < 0.98:
            f.material_index = 2
        elif nz > 0.6 and abs(c.x) < p["width"] * 0.11:
            f.material_index = 1     # franja de vinilo
        else:
            f.material_index = 0
    return bb.new_object("Carroceria", bb.finish_solid(bm), [M["pintura"], M["vinilo"], M["cristal"]])


def wheel(name, x, y, r, w, M, segs=20):
    """Rueda con el origen en el eje: neumático, llanta y buje."""
    side = 1 if x > 0 else -1
    tire = bb.lathe([(-w / 2, r * 0.72), (-w / 2, r * 0.95), (-w / 2 + 0.02 * w / 0.22, r), (w / 2 - 0.02 * w / 0.22, r),
                     (w / 2, r * 0.95), (w / 2, r * 0.72)], segs, 'X')
    t = bb.new_object(name, tire, [M["goma"]])
    rim = bb.new_object("Llanta", bb.lathe([(side * w / 2 - side * 0.004, r * 0.72), (side * w / 2 - side * 0.03 * w / 0.22, r * 0.2),
                                            (side * w / 2 - side * 0.03 * w / 0.22, 0.0)], segs, 'X'), [M["llanta"]])
    # Radios: 6 barras finas
    spokes = []
    for k in range(6):
        a = 2 * math.pi * k / 6
        b = bb.box((0.012 * w / 0.22, r * 0.62, r * 0.12), (side * (w / 2 - 0.012 * w / 0.22), 0, 0))
        bmesh.ops.translate(b, vec=Vector((0, r * 0.36, 0)), verts=b.verts)
        bmesh.ops.rotate(b, verts=b.verts, matrix=Matrix.Rotation(a, 3, 'X'))
        spokes.append(bb.new_object("Radio", b, [M["llanta"]]))
    ob = bb.join_into(name, [t, rim] + spokes)
    ob.location = (x, y, r)
    return ob


def flare(x_in, x_out, y, r, M, segs=10):
    """Aleta: arco macizo sobre la rueda, del costado de la carrocería hacia fuera."""
    bm = bmesh.new()
    cols = []
    for k in range(segs + 1):
        a = math.pi * k / segs
        cy, cz = math.cos(a), math.sin(a)
        cols.append([bm.verts.new((xx, y + rr * cy, r + rr * cz)) for (xx, rr) in
                     ((x_in, r + 0.04), (x_out, r + 0.04), (x_out, r + 0.11), (x_in, r + 0.11))])
    for k in range(segs):
        a, b = cols[k], cols[k + 1]
        for j in range(4):
            bm.faces.new((a[j], a[(j + 1) % 4], b[(j + 1) % 4], b[j]))
    bm.faces.new(cols[0])
    bm.faces.new(list(reversed(cols[-1])))
    return bb.new_object("Aleta", bb.finish_solid(bm), [M["pintura"]])


def build_car(p, prefix="Coche", simple=False, scale=1.0):
    """Construye el coche (en la escena actual) y devuelve (raíz, [ruedas])."""
    M = mats(p, prefix)
    L, W, wb, r, ww = p["length"], p["width"], p["wheelbase"], p["wheel_r"], p["wheel_w"]
    parts = [body(p, M, simple)]
    hw_body = max(s[2] for s in p["sections"])
    x_wheel = W / 2 - ww / 2 - 0.01
    y_front, y_rear = -wb / 2 - 0.05, wb / 2 - 0.05
    # Aletas (ensanches) sobre las cuatro ruedas
    for y in (y_front, y_rear):
        for sx in (1, -1):
            xa, xb = sorted((sx * (hw_body - 0.06), sx * (W / 2 + 0.005)))
            parts.append(flare(xa, xb, y, r, M))
    # Faros, pilotos, rejilla y difusor: sobre las caras planas del morro y de la trasera
    front_sec, rear_sec = p["sections"][1], p["sections"][-2]
    nose, tail = p["sections"][0], p["sections"][-1]
    zf = nose[3] - 0.13
    for sx in (1, -1):
        parts.append(bb.new_object("Faro", bb.box((0.34, 0.03, 0.075), (sx * (nose[2] * 0.62), -L / 2 - 0.012, zf), bevel=0.008), [M["faro"]]))
    zr = tail[3] - 0.12
    parts.append(bb.new_object("Pilotos", bb.box((tail[2] * 1.5, 0.03, 0.06), (0, L / 2 + 0.012, zr)), [M["piloto"]]))
    parts.append(bb.new_object("Rejilla", bb.box((nose[2] * 0.9, 0.03, 0.13), (0, -L / 2 - 0.01, nose[1] + 0.12)), [M["negro"]]))
    parts.append(bb.new_object("Difusor", bb.box((tail[2] * 1.4, 0.06, 0.08), (0, L / 2 + 0.01, tail[1] + 0.04)), [M["negro"]]))
    # Taloneras negras
    for sx in (1, -1):
        parts.append(bb.new_object("Talonera", bb.box((0.06, wb - 2 * r - 0.1, 0.07), (sx * (hw_body + 0.01), 0, 0.27)), [M["negro"]]))
    # Alerón
    top = max(s[5] for s in p["sections"])
    if p["wing"] == "gt":
        y_w = L / 2 - 0.22
        zt = p["sections"][-2][3]
        for sx in (1, -1):
            parts.append(bb.new_object("SoporteAleron", bb.box((0.04, 0.12, 0.34), (sx * 0.42, y_w, zt + 0.17)), [M["negro"]]))
        parts.append(bb.new_object("Aleron", bb.box((W * 0.95, 0.30, 0.03), (0, y_w + 0.02, zt + 0.35), bevel=0.008), [M["negro"]]))
        for sx in (1, -1):
            parts.append(bb.new_object("Placa", bb.box((0.02, 0.36, 0.14), (sx * W * 0.475, y_w + 0.02, zt + 0.33)), [M["vinilo"]]))
            parts.append(bb.new_object("Canard", bb.box((0.16, 0.12, 0.02), (sx * (front_sec[2] - 0.02), -L / 2 + 0.12, front_sec[1] + 0.28)), [M["negro"]]))
    else:
        parts.append(bb.new_object("SpoilerTecho", bb.box((W * 0.66, 0.24, 0.04), (0, p["sections"][-2][0] * L - L / 2 + 0.05, p["sections"][-2][5])), [M["negro"]]))
    # Tira de luz bajo el chasis
    parts.append(bb.new_object("LucesBajos", bb.box((W * 0.7, L * 0.62, 0.012), (0, 0, 0.14)), [M["bajos"]]))
    # Dorsales en las puertas (disco blanco con número negro)
    if not simple:
        belt = max(s[3] for s in p["sections"])
        for sx in (1, -1):
            disc = bb.new_object("Dorsal", bb.cylinder(0.2, -0.004, 0.004, (0, 0), 24), [M["dorsal"]])
            disc.rotation_euler = (0, math.radians(90), 0)
            disc.location = (sx * (hw_body + 0.0), -0.05, belt - 0.24)
            parts.append(disc)
            num = bb.text_object(p["number"], 0.26, "Numero")
            num.data.materials.append(M["negro"])
            num.rotation_euler = (math.radians(90), 0, math.radians(90 if sx > 0 else -90))
            num.location = (sx * (hw_body + 0.006), -0.05, belt - 0.24)
            parts.append(num)
    carroceria = bb.join_into("Carroceria", parts)
    bb.smooth_by_angle(carroceria, 30.0)

    wheels = []
    for (yy, tag) in ((y_front, "Delantera"), (y_rear, "Trasera")):
        for (sx, lado) in ((1, "Izq"), (-1, "Der")):
            # Blender +X = Unity -X: la rueda en +X de Blender es la izquierda del coche mirando hacia -Y.
            wheels.append(wheel(f"Rueda_{tag}{lado}", sx * x_wheel, yy, r, ww, M, 12 if simple else 20))

    root = bpy.data.objects.new(p["name"], None)
    bpy.context.scene.collection.objects.link(root)
    for o in [carroceria] + wheels:
        o.parent = root
    if scale != 1.0:
        root.scale = (scale, scale, scale)
        bpy.context.view_layer.update()
        for o in [carroceria] + wheels:
            mw = o.matrix_world.copy()
            o.parent = None
            o.matrix_world = mw
            bpy.ops.object.select_all(action='DESELECT')
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        root.scale = (1, 1, 1)
        for o in [carroceria] + wheels:
            mw = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = mw
    return root, wheels


if __name__ == "__main__" and not globals().get("SOLO_CONSTRUIR"):
    for p in (HATCH, ANCHO):
        bb.clear_scene()
        root, wheels = build_car(p)
        tris = sum(sum(len(f.vertices) - 2 for f in o.data.polygons) for o in root.children)
        print(p["name"], "triángulos:", tris)
        print(bb.save_and_export(p["name"], "Props", preview=True, group=os.path.join("Props", "CochesBanda")))
