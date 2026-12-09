"""
Decorado «Tokyo night» de la Gran Final: el bar tomado por la banda de Kanjo.
Un solo FBX (TokyoNoche) con piezas sueltas que el builder de Unity coloca por nombre:

  Rotulo_Garaje / Rotulo_Taller / Rotulo_Karaoke
      Rótulos verticales de neón (en español) para las paredes del bar: caja oscura con marco de neón y
      letras apiladas. Origen detrás, abajo y en el centro; miran a -Y.
  Farolillo
      Farolillo rojo de papel con remates negros y cordón (origen arriba, en el punto de cuelgue).
  Charco_1..3
      Charcos de agua (la lluvia entra por el boquete): discos irregulares casi a ras de suelo.
  CalleTokyo
      Fachada de la calle que se ve por el boquete: tres locales con escaparates encendidos, rótulos (RAMEN,
      KARAOKE, 24 H, HOTEL), ventanas iluminadas, máquina expendedora, farolillos y un poste con cables.
      Origen en el suelo, en el centro de la fachada; mira a -Y.

Los materiales «Neon_…» brillan en Unity (BlenderMaterialImport). Se guarda en Modelos3D/Escenarios/TokyoNoche/.
"""
import importlib, sys, math, os, random
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
import bmesh
from mathutils import Vector, Matrix

random.seed(21)
bb.clear_scene()

MAG, CIAN, AMBAR, ROJO = (1.0, 0.18, 0.53), (0.18, 0.9, 1.0), (1.0, 0.72, 0.22), (1.0, 0.22, 0.12)
M = {
    "caja": bb.material("Rotulo_Caja", (0.05, 0.05, 0.07), roughness=0.5),
    "neon_mag": bb.material("Neon_Magenta", MAG, emission=MAG, emission_strength=5.0),
    "neon_cian": bb.material("Neon_Cian", CIAN, emission=CIAN, emission_strength=5.0),
    "neon_ambar": bb.material("Neon_Ambar", AMBAR, emission=AMBAR, emission_strength=5.0),
    "neon_blanco": bb.material("Neon_Blanco", (0.95, 0.97, 1.0), emission=(0.95, 0.97, 1.0), emission_strength=3.0),
    "farolillo": bb.material("Neon_Farolillo", ROJO, emission=ROJO, emission_strength=2.5),
    "negro": bb.material("Tokyo_Negro", (0.03, 0.03, 0.035), roughness=0.6),
    "cordon": bb.material("Tokyo_Cordon", (0.08, 0.06, 0.05), roughness=0.8),
    "charco": bb.material("Charco_Agua", (0.02, 0.022, 0.03), roughness=0.03),
    "fachada": bb.material("Calle_Fachada", (0.13, 0.12, 0.15), roughness=0.9),
    "fachada2": bb.material("Calle_Fachada_Clara", (0.22, 0.2, 0.23), roughness=0.9),
    "cristal": bb.material("Calle_Cristal", (0.03, 0.04, 0.06), roughness=0.1),
    "escaparate": bb.material("Neon_Escaparate", (1.0, 0.85, 0.6), emission=(1.0, 0.85, 0.6), emission_strength=1.6),
    "ventana": bb.material("Neon_Ventana", (1.0, 0.78, 0.45), emission=(1.0, 0.78, 0.45), emission_strength=1.2),
    "ventana_fria": bb.material("Neon_VentanaFria", (0.55, 0.75, 1.0), emission=(0.55, 0.75, 1.0), emission_strength=1.0),
    "toldo_r": bb.material("Calle_Toldo_Rojo", (0.62, 0.1, 0.1), roughness=0.7),
    "toldo_a": bb.material("Calle_Toldo_Azul", (0.12, 0.2, 0.45), roughness=0.7),
    "persiana": bb.material("Calle_Persiana_Metal", (0.35, 0.36, 0.38), metallic=1.0, roughness=0.5),
    "maquina": bb.material("Calle_Maquina", (0.85, 0.87, 0.9), roughness=0.4),
    "maquina_luz": bb.material("Neon_Maquina", (0.85, 0.93, 1.0), emission=(0.85, 0.93, 1.0), emission_strength=2.5),
    "poste": bb.material("Calle_Poste", (0.4, 0.4, 0.38), roughness=0.8),
}
LATAS = [bb.material(f"Neon_Lata_{i}", c, emission=c, emission_strength=1.5) for i, c in
         enumerate([(1.0, 0.3, 0.3), (0.3, 0.8, 1.0), (1.0, 0.85, 0.3), (0.4, 1.0, 0.5), (1.0, 0.5, 0.9)])]


def letters_vertical(text, size, x, y, z_top, mat, step=None):
    """Letras apiladas de arriba abajo (rótulo vertical), en el plano XZ mirando a -Y."""
    step = step or size * 1.15
    objs = []
    for i, ch in enumerate(text):
        if ch == " ":
            continue
        t = bb.text_object(ch, size, "Letra")
        t.data.materials.append(mat)
        t.rotation_euler = (math.radians(90), 0, 0)
        t.location = (x, y, z_top - i * step)
        objs.append(t)
    return objs


def letters_row(text, size, x, y, z, mat):
    t = bb.text_object(text, size, "Letras")
    t.data.materials.append(mat)
    t.rotation_euler = (math.radians(90), 0, 0)
    t.location = (x, y, z)
    return t


def frame(w, h, x, y, z0, mat, t=0.025):
    """Marco de neón (cuatro tubos) en el plano XZ."""
    return [bb.new_object("Marco", bb.box((w, t, t), (x, y, z0 + h)), [mat]),
            bb.new_object("Marco", bb.box((w, t, t), (x, y, z0)), [mat]),
            bb.new_object("Marco", bb.box((t, t, h), (x - w / 2, y, z0 + h / 2)), [mat]),
            bb.new_object("Marco", bb.box((t, t, h), (x + w / 2, y, z0 + h / 2)), [mat])]


def rotulo(name, text, mat, frame_mat, letter=0.2):
    n = len(text)
    h = n * letter * 1.15 + 0.2
    w = letter * 1.6
    parts = [bb.new_object("Caja", bb.box((w, 0.08, h), (0, 0.04, h / 2), bevel=0.01), [M["caja"]])]
    parts += frame(w - 0.03, h - 0.03, 0, -0.012, 0.015, frame_mat)
    parts += letters_vertical(text, letter, 0, -0.008, h - 0.1 - letter * 0.5, mat)
    ob = bb.join_into(name, parts)
    bb.smooth_by_angle(ob, 30)
    return ob


# --- Rótulos del bar -----------------------------------------------------------------------------
rotulo("Rotulo_Garaje", "GARAJE", M["neon_mag"], M["neon_cian"])
rotulo("Rotulo_Taller", "TALLER 24H", M["neon_cian"], M["neon_mag"], letter=0.16)
rotulo("Rotulo_Karaoke", "KARAOKE", M["neon_ambar"], M["neon_mag"], letter=0.18)


# --- Farolillo -----------------------------------------------------------------------------------
def farolillo(name="Farolillo", r=0.15, h=0.36):
    prof = [(-h, r * 0.45), (-h * 0.92, r * 0.8), (-h * 0.75, r * 0.98), (-h * 0.5, r), (-h * 0.25, r * 0.98),
            (-h * 0.08, r * 0.8), (0.0, r * 0.45)]
    body = bb.new_object("Papel", bb.lathe([(z - 0.03, rr) for (z, rr) in prof], 16, 'Z'), [M["farolillo"]])
    caps = [bb.new_object("Remate", bb.cylinder(r * 0.5, -0.045, -0.02, (0, 0), 16), [M["negro"]]),
            bb.new_object("Remate", bb.cylinder(r * 0.5, -h - 0.04, -h - 0.015, (0, 0), 16), [M["negro"]]),
            bb.new_object("Cordon", bb.cylinder(0.005, -0.02, 0.0, (0, 0), 6), [M["cordon"]])]
    # Costillas oscuras (tiras verticales)
    for k in range(4):
        a = math.pi * k / 4
        rib = bb.lathe([(z - 0.03, rr + 0.002) for (z, rr) in prof], 16, 'Z')
        bmesh.ops.scale(rib, vec=Vector((1.0, 0.04, 1.0)), verts=rib.verts)
        bmesh.ops.rotate(rib, verts=rib.verts, matrix=Matrix.Rotation(a, 3, 'Z'))
        caps.append(bb.new_object("Costilla", rib, [M["negro"]]))
    ob = bb.join_into(name, [body] + caps)
    bb.smooth_by_angle(ob, 50)
    return ob


farolillo()


# --- Charcos -------------------------------------------------------------------------------------
def charco(name, rx, ry, seed):
    rnd = random.Random(seed)
    bm = bmesh.new()
    n = 28
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n
        k = 1 + 0.18 * math.sin(3 * a + seed) + 0.1 * rnd.uniform(-1, 1)
        ring.append(bm.verts.new((rx * k * math.cos(a), ry * k * math.sin(a), 0.003)))
    c = bm.verts.new((0, 0, 0.003))
    for i in range(n):
        bm.faces.new((ring[i], ring[(i + 1) % n], c))
    return bb.new_object(name, bb.finish_solid(bm), [M["charco"]])


charco("Charco_1", 0.9, 0.5, 1)
charco("Charco_2", 0.55, 0.35, 2)
charco("Charco_3", 0.4, 0.6, 3)


# --- Fachada de la calle ---------------------------------------------------------------------------
calle = []
BAY = 2.4
for b in range(3):
    x0 = (b - 1) * BAY
    clara = b == 1
    calle.append(bb.new_object("Fachada", bb.box((BAY - 0.04, 0.3, 6.0), (x0, 0.15, 3.0)), [M["fachada2" if clara else "fachada"]]))
    # Escaparate o persiana en la planta baja
    if b == 2:
        calle.append(bb.new_object("Persiana", bb.box((BAY - 0.5, 0.04, 2.1), (x0, -0.02, 1.15)), [M["persiana"]]))
        calle.append(bb.new_object("Luz24H", bb.box((0.5, 0.04, 0.9), (x0 + BAY / 2 - 0.15, -0.03, 1.3)), [M["escaparate"]]))
    else:
        calle.append(bb.new_object("Escaparate", bb.box((BAY - 0.5, 0.04, 2.0), (x0, -0.02, 1.1)), [M["escaparate"]]))
        for k in range(3):
            calle.append(bb.new_object("Montante", bb.box((0.05, 0.06, 2.0), (x0 - (BAY - 0.5) / 2 + (BAY - 0.5) * (k + 0.5) / 3, -0.04, 1.1)), [M["negro"]]))
    # Toldo
    toldo = bb.box((BAY - 0.2, 0.7, 0.05), (x0, -0.38, 2.45))
    bmesh.ops.rotate(toldo, verts=toldo.verts, cent=Vector((x0, -0.03, 2.45)), matrix=Matrix.Rotation(math.radians(-14), 3, 'X'))
    calle.append(bb.new_object("Toldo", toldo, [M["toldo_r" if b == 0 else "toldo_a"]]))
    # Ventanas de los pisos (unas encendidas, otras no)
    for fila in range(4):
        for col in range(3):
            x = x0 - 0.7 + col * 0.7
            z = 3.1 + fila * 0.75
            r = random.random()
            mat = M["ventana"] if r < 0.45 else (M["ventana_fria"] if r < 0.6 else M["cristal"])
            calle.append(bb.new_object("Ventana", bb.box((0.45, 0.04, 0.5), (x, -0.02, z)), [mat]))

# Rótulos de la calle (planos, de cara al bar)
calle.append(bb.new_object("CajaRamen", bb.box((1.5, 0.08, 0.42), (-BAY, -0.06, 2.85)), [M["caja"]]))
calle += frame(1.47, 0.39, -BAY, -0.105, 2.655, M["neon_mag"], 0.02)
calle.append(letters_row("RAMEN", 0.3, -BAY, -0.11, 2.85, M["neon_ambar"]))
calle.append(bb.new_object("CajaKaraoke", bb.box((1.7, 0.08, 0.42), (0, -0.06, 2.85)), [M["caja"]]))
calle += frame(1.67, 0.39, 0, -0.105, 2.655, M["neon_cian"], 0.02)
calle.append(letters_row("KARAOKE", 0.28, 0, -0.11, 2.85, M["neon_mag"]))
calle.append(letters_row("24 H", 0.32, BAY, -0.06, 2.85, M["neon_cian"]))
calle.append(bb.new_object("CajaHotel", bb.box((0.42, 0.08, 1.75), (BAY * 0.5, -0.06, 4.3)), [M["caja"]]))
calle += letters_vertical("HOTEL", 0.26, BAY * 0.5, -0.105, 4.95, M["neon_mag"], step=0.32)

# Máquina expendedora delante del local del centro
mx, my = 0.85, -0.55
calle.append(bb.new_object("Maquina", bb.box((0.8, 0.7, 1.8), (mx, my, 0.9), bevel=0.02), [M["maquina"]]))
calle.append(bb.new_object("MaquinaFrente", bb.box((0.66, 0.02, 1.0), (mx, my - 0.355, 1.2)), [M["maquina_luz"]]))
for fila in range(3):
    for col in range(5):
        calle.append(bb.new_object("Lata", bb.box((0.08, 0.02, 0.14), (mx - 0.24 + col * 0.12, my - 0.37, 0.88 + fila * 0.3)), [LATAS[(fila + col) % 5]]))

# Farolillos colgando del toldo del ramen
for dx in (-0.7, 0.7):
    f = farolillo("FarolilloCalle")
    f.location = (-BAY + dx, -0.75, 2.3)
    calle.append(f)

# Poste con cables
calle.append(bb.new_object("Poste", bb.cylinder(0.12, 0.0, 7.5, (3.4, -1.1), 10), [M["poste"]]))
calle.append(bb.new_object("Cruceta", bb.box((1.2, 0.1, 0.1), (3.4, -1.1, 7.0)), [M["poste"]]))
for k, z in enumerate((6.95, 6.6)):
    cable = bb.box((9.0, 0.02, 0.02), (-1.1, -1.1, z - 0.25))
    calle.append(bb.new_object("Cable", cable, [M["negro"]]))

calle_ob = bb.join_into("CalleTokyo", calle)
bb.smooth_by_angle(calle_ob, 30)

for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        print(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), "tris", tuple(round(v, 2) for v in o.dimensions))

if __name__ == "__main__" and not globals().get("SOLO_CONSTRUIR"):
    # Separar las piezas para la vista previa (en Unity el builder las coloca por nombre)
    print(bb.save_and_export("TokyoNoche", "Props", preview=False, group="Escenarios"))
