"""
Oso comentarista: cabeza de oso polar disecada en la pared del bar ártico, que mueve la boca y comenta los tiros.
Sustituye a la cabeza de cajas del bar ártico (Art_Oso_Craneo/Hocico/Nariz/Ojos/Oreja*), conservando su placa.

Dos objetos (la cabeza mira hacia -Y, el origen está en el centro de la cara delantera de la placa):
  OsoComentarista_Cabeza   cráneo, hocico, nariz, ojos, orejas y cuello.
  OsoComentarista_Mandibula  mandíbula con lengua y dientes; su origen es la bisagra: Unity la gira sobre X.
Se guarda en Modelos3D/Personajes/OsoComentarista/ y se exporta a Assets/_Billar/Art/Personajes/.
"""
import importlib, sys, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy, bmesh
from mathutils import Vector

bb.clear_scene()
pelo = bb.material("Oso_Pelo", (0.93, 0.91, 0.84), roughness=0.85)
pelo_osc = bb.material("Oso_Pelo_Sombra", (0.78, 0.76, 0.7), roughness=0.9)
negro = bb.material("Oso_Nariz", (0.05, 0.05, 0.06), roughness=0.3)
boca = bb.material("Oso_Boca", (0.35, 0.06, 0.08), roughness=0.6)
lengua = bb.material("Oso_Lengua", (0.85, 0.42, 0.48), roughness=0.5)
diente = bb.material("Oso_Diente", (0.96, 0.95, 0.88), roughness=0.3)
brillo = bb.material("Oso_Ojo_Brillo", (1, 1, 1), emission=(1, 1, 1), emission_strength=1.5)


def elipsoide(nombre, centro, radios, mat, u=24, v=14):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1.0)
    for vert in bm.verts:
        vert.co = Vector((vert.co.x * radios[0], vert.co.y * radios[1], vert.co.z * radios[2])) + Vector(centro)
    return bb.new_object(nombre, bm, [mat], smooth=True)


# ---- Cabeza (la placa está detrás, en y = 0; el oso sale hacia -Y)
cab = [
    bb.new_object("cuello", bb.lathe([(0.0, 0.17), (-0.06, 0.16), (-0.1, 0.14)], 24, 'Y'), [pelo_osc], smooth=True),
    elipsoide("craneo", (0, -0.13, 0.03), (0.17, 0.14, 0.15), pelo),
    elipsoide("frente", (0, -0.2, 0.07), (0.12, 0.08, 0.08), pelo),
    elipsoide("hocico", (0, -0.29, 0.0), (0.085, 0.1, 0.055), pelo),
    elipsoide("nariz", (0, -0.385, 0.025), (0.035, 0.022, 0.024), negro, 16, 10),
]
for sx in (-1, 1):
    cab.append(elipsoide("oreja", (sx * 0.12, -0.1, 0.16), (0.05, 0.025, 0.045), pelo))
    cab.append(elipsoide("oreja_int", (sx * 0.12, -0.122, 0.16), (0.03, 0.01, 0.028), pelo_osc, 12, 8))
    cab.append(elipsoide("ojo", (sx * 0.07, -0.262, 0.085), (0.021, 0.014, 0.021), negro, 14, 10))
    cab.append(elipsoide("brillo", (sx * 0.064, -0.275, 0.092), (0.006, 0.004, 0.006), brillo, 8, 6))
cabeza = bb.join_into("OsoComentarista_Cabeza", cab)
# Hueco de la boca: una franja oscura bajo el hocico (se ve al abrir la mandíbula).
cabeza.data.materials.append(boca)
bm = bmesh.new()
bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=8, radius=1.0)
for vert in bm.verts:
    vert.co = Vector((vert.co.x * 0.07, vert.co.y * 0.08, vert.co.z * 0.025)) + Vector((0, -0.27, -0.04))
hueco = bb.new_object("hueco", bm, [boca], smooth=True)
cabeza = bb.join_into("OsoComentarista_Cabeza", [cabeza, hueco])

# ---- Mandíbula (bisagra en (0, -0.17, -0.035))
BISAGRA = Vector((0, -0.17, -0.035))
man = [
    elipsoide("mandibula", (0, -0.28, -0.06), (0.075, 0.095, 0.03), pelo),
    elipsoide("lengua", (0, -0.29, -0.042), (0.045, 0.06, 0.012), lengua, 14, 8),
]
for sx in (-1, 1):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=0.008, radius2=0.0, depth=0.022)
    bmesh.ops.translate(bm, vec=Vector((sx * 0.045, -0.335, -0.03)), verts=bm.verts)
    man.append(bb.new_object("colmillo", bm, [diente]))
mandibula = bb.join_into("OsoComentarista_Mandibula", man)
mandibula.data.transform(__import__("mathutils").Matrix.Translation(-BISAGRA))
mandibula.location = BISAGRA

print("vértices:", len(cabeza.data.vertices), len(mandibula.data.vertices))
print(bb.save_and_export("OsoComentarista", "Personajes", preview=True, group="Personajes"))
