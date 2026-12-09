"""
Coche teledirigido (Gran Final) y el mando con el que lo maneja Kanjo.

  - CocheRC: el cupé ensanchado de la banda (coches_banda.ANCHO) en miniatura, unos 14 cm de largo, con menos
    detalle (ruedas de 12 lados y sin dorsales). La pintura se llama «RC_Pintura»: Unity la tiñe de un color
    distinto en cada uno de los tres coches. Ruedas «Rueda_…» con el origen en el eje.
  - MandoRC: emisora de dos palancas con antena (unos 8 cm).

Se guardan en Modelos3D/Props/CocheRC/ y Modelos3D/Props/MandoRC/.
"""
import importlib, sys, math, os
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
import coches_banda as cb
importlib.reload(bb)
importlib.reload(cb)
import bpy
import bmesh

LARGO = 0.14
RC = dict(cb.ANCHO, name="CocheRC", paint=(0.95, 0.95, 0.95), stripe=(0.06, 0.06, 0.07), glow=(1.0, 1.0, 1.0))


def build_rc():
    bb.clear_scene()
    root, wheels = cb.build_car(RC, prefix="RC", simple=True, scale=LARGO / RC["length"])
    return root, wheels


def build_remote():
    bb.clear_scene()
    negro = bb.material("Mando_Negro", (0.04, 0.04, 0.045), roughness=0.5)
    metal = bb.material("Mando_Metal", (0.75, 0.75, 0.78), metallic=1.0, roughness=0.25)
    rojo = bb.material("Mando_Rojo", (0.85, 0.12, 0.1), roughness=0.4)
    luz = bb.material("Neon_MandoLed", (0.2, 1.0, 0.4), emission=(0.2, 1.0, 0.4), emission_strength=4.0)
    parts = [bb.new_object("Cuerpo", bb.box((0.085, 0.045, 0.024), (0, 0, 0), bevel=0.006), [negro])]
    for sx in (1, -1):
        parts.append(bb.new_object("Palanca", bb.cylinder(0.003, 0.012, 0.03, (sx * 0.022, 0.004), 12), [metal]))
        parts.append(bb.new_object("Pomo", bb.cylinder(0.006, 0.03, 0.036, (sx * 0.022, 0.004), 12), [rojo]))
    parts.append(bb.new_object("Antena", bb.cylinder(0.0022, 0.0, 0.12, (0.033, 0.016), 8), [metal]))
    parts.append(bb.new_object("Led", bb.box((0.008, 0.004, 0.004), (0, -0.0205, 0.006)), [luz]))
    ob = bb.join_into("MandoRC", parts)
    bb.smooth_by_angle(ob, 35.0)
    return ob


if __name__ == "__main__" and not globals().get("SOLO_CONSTRUIR"):
    root, wheels = build_rc()
    print("CocheRC triángulos:", sum(sum(len(f.vertices) - 2 for f in o.data.polygons) for o in root.children),
          "medidas:", [round(v, 3) for v in root.children[0].dimensions], "radio rueda:", round(wheels[0].dimensions.z / 2, 4))
    print(bb.save_and_export("CocheRC", "Props", preview=True, group="Props"))
    build_remote()
    print(bb.save_and_export("MandoRC", "Props", preview=True, group="Props"))
