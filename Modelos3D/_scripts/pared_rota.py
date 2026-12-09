"""
Pared del bar reventada por el deportivo de Kanjo («La Gran Final»).
Sustituye a una de las paredes cortas del bar (Bar_Pared_E/O: zócalo verde de 1.14 m + parte gris hasta 3.18 m,
8.6 m de largo y 12 cm de grosor) con los mismos materiales del bar (se traen de Modelos3D/Bar/Bar.blend).

Contenido (la pared mira hacia -Y = interior del bar):
  ParedRota       pared con un boquete irregular de ~2.7 x 1.7 m y ladrillo a la vista en los bordes del corte.
  Cascote_XX      14 trozos de ladrillo y yeso tirados por el suelo del bar, delante del boquete.
  Calle           fondo exterior detrás del boquete: asfalto, muro de enfrente y una farola encendida.
Origen en el suelo, en el centro de la pared. Se guarda en Modelos3D/Props/ParedRota/.
"""
import importlib, sys, math, random
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy, bmesh
from mathutils import Vector

random.seed(7)
LARGO, GROSOR, ZOCALO, ALTO = 8.6, 0.12, 1.14, 3.18
HUECO_ANCHO, HUECO_ALTO = 2.7, 1.7
# El boquete no va centrado: en Unity la pared queda en x = -6.1 mirando a +X y el hueco cae en z = -2.8,
# entre el reservado B y la esquina (Blender +X = Unity +Z con ese giro, así que x = -2.8).
HUECO_X = -2.8

bb.clear_scene()
with bpy.data.libraries.load(r"C:\Users\alex\billar\Modelos3D\Bar\Bar.blend", link=False) as (df, dt):
    dt.materials = ["Pared_Verde_Sucio", "Pared_Gris"]
verde, gris = dt.materials
ladrillo = bb.material("Ladrillo_Roto", (0.55, 0.27, 0.18), roughness=0.95)
yeso = bb.material("Yeso_Roto", (0.78, 0.76, 0.70), roughness=0.95)
asfalto = bb.material("Calle_Asfalto", (0.09, 0.09, 0.10), roughness=0.9)
muro = bb.material("Calle_Muro", (0.16, 0.15, 0.18), roughness=0.9)
farola = bb.material("Calle_Farola_Metal", (0.2, 0.2, 0.22), metallic=1.0, roughness=0.4)
luz = bb.material("Calle_Farola_Luz", (1.0, 0.8, 0.45), emission=(1.0, 0.75, 0.4), emission_strength=6.0)


def caja_uv(ob, escala=1.0):
    """UV por proyección cúbica en coordenadas de mundo (la textura del bar se repite por metro)."""
    me = ob.data
    uv = me.uv_layers.new(name="UVMap") if not me.uv_layers else me.uv_layers[0]
    for poly in me.polygons:
        n = poly.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            co = ob.matrix_world @ me.vertices[me.loops[li].vertex_index].co
            if ax == 0:
                uv.data[li].uv = (co.y * escala, co.z * escala)
            elif ax == 1:
                uv.data[li].uv = (co.x * escala, co.z * escala)
            else:
                uv.data[li].uv = (co.x * escala, co.y * escala)


def bloque(nombre, z0, z1, mat):
    bm = bb.box((LARGO, GROSOR, z1 - z0), center=(0, 0, (z0 + z1) / 2))
    ob = bb.new_object(nombre, bm, [mat])
    caja_uv(ob)
    return ob


def contorno_hueco():
    """Polígono irregular del boquete (en el plano XZ), más ancho abajo, con picos de ladrillo."""
    pts = []
    n = 26
    for k in range(n + 1):
        t = k / n
        a = math.pi * t                                     # de derecha a izquierda por arriba
        rx = HUECO_ANCHO / 2 * (1.0 + 0.08 * math.sin(3 * a))
        rz = HUECO_ALTO * (0.92 + 0.08 * math.cos(2 * a))
        j = random.uniform(-0.12, 0.12) if 0 < k < n else 0
        pts.append((HUECO_X + math.cos(a) * rx + j, max(0.0, math.sin(a) * rz + random.uniform(-0.1, 0.1))))
    pts += [(HUECO_X - HUECO_ANCHO / 2 - 0.15, -0.05), (HUECO_X + HUECO_ANCHO / 2 + 0.15, -0.05)]
    return pts


def cortador(pts, y0, y1, nombre):
    bm = bmesh.new()
    a = [bm.verts.new((x, y0, z)) for x, z in pts]
    b = [bm.verts.new((x, y1, z)) for x, z in pts]
    bm.faces.new(a)
    bm.faces.new(list(reversed(b)))
    for i in range(len(pts)):
        j = (i + 1) % len(pts)
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bb.finish_solid(bm)
    return bb.new_object(nombre, bm, [ladrillo])


pts = contorno_hueco()
baja = bloque("ParedRota_Baja", 0.0, ZOCALO, verde)
alta = bloque("ParedRota_Alta", ZOCALO, ALTO, gris)
for ob in (baja, alta):
    bb.boolean_cut(ob, [cortador(pts, -0.5, 0.5, "_corte")], interior_material=ladrillo)
# Desconchones alrededor del boquete: muestran el ladrillo bajo la pintura (por delante y por detrás).
for ob in (baja, alta):
    for cara in (-1, 1):
        mayor = [(HUECO_X + (x - HUECO_X) * 1.12, z * 1.1) for x, z in pts]   # sin ruido: un contorno que se corta a sí mismo vacía la malla
        y = cara * GROSOR / 2
        bb.boolean_cut(ob, [cortador(mayor, y - 0.012 * cara, y + 0.2 * cara, "_desconchon")], interior_material=ladrillo)
for ob in (baja, alta):
    assert len(ob.data.vertices) > 8, ob.name + ": la booleana ha vaciado la malla"
pared = bb.join_into("ParedRota", [baja, alta])

# Cascotes por el suelo del bar (interior = -Y), desperdigados delante del boquete.
cascotes = []
for i in range(14):
    w, d, h = random.uniform(0.08, 0.24), random.uniform(0.06, 0.16), random.uniform(0.05, 0.11)
    bm = bb.box((w, d, h))
    for v in bm.verts:
        v.co += Vector((random.uniform(-0.015, 0.015), random.uniform(-0.015, 0.015), random.uniform(-0.012, 0.012)))
    ob = bb.new_object(f"Cascote_{i + 1:02d}", bm, [ladrillo if i % 3 else yeso])
    ob.location = (HUECO_X + random.uniform(-1.9, 1.9), -random.uniform(0.25, 2.2), h / 2)
    ob.rotation_euler = (random.uniform(-0.3, 0.3), random.uniform(-0.3, 0.3), random.uniform(0, math.pi))
    cascotes.append(ob)

# Calle detrás del boquete (+Y): asfalto, muro de enfrente y una farola.
calle = []
bm = bb.box((7.0, 6.0, 0.05), center=(HUECO_X, 3.06, -0.025))
calle.append(bb.new_object("Calle_Suelo", bm, [asfalto]))
bm = bb.box((7.0, 0.3, 4.0), center=(HUECO_X, 6.0, 2.0))
calle.append(bb.new_object("Calle_MuroEnfrente", bm, [muro]))
bm = bb.cylinder(0.05, 0.0, 3.4, center=(HUECO_X + 1.6, 4.2), segments=12)
calle.append(bb.new_object("Calle_FarolaPoste", bm, [farola]))
bm = bb.box((0.5, 0.25, 0.12), center=(HUECO_X + 1.4, 4.2, 3.45))
calle.append(bb.new_object("Calle_FarolaCabeza", bm, [farola]))
bm = bb.box((0.4, 0.18, 0.03), center=(HUECO_X + 1.4, 4.2, 3.38))
calle.append(bb.new_object("Calle_FarolaLuz", bm, [luz]))
calle_ob = bb.join_into("Calle", calle)
for o in [pared, calle_ob] + cascotes:
    bb.smooth_by_angle(o, 30)

print("tris pared:", sum(len(p.vertices) - 2 for p in pared.data.polygons))
print(bb.save_and_export("ParedRota", "Props", preview=True, group="Props"))
