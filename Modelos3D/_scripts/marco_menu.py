"""
Marco Art Deco del menú principal (nogal y latón), 0.90 x 0.82 m.
Se toma del .blend original del proyecto anterior (JUEGO_BILLAR/Art/Menu/ArtDecoMenuBacking.blend),
se guarda aquí como respaldo propio y se reexporta con las convenciones de este proyecto.
"""
import importlib, sys, os, shutil
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy

SRC = r"C:\Users\alex\integrador-billar\JUEGO_BILLAR\Art\Menu\ArtDecoMenuBacking.blend"
TEX = r"C:\Users\alex\integrador-billar\JUEGO_BILLAR\Assets\Textures\UI\MenuWalnutBaseColor.png"

bb.clear_scene()
with bpy.data.libraries.load(SRC, link=False) as (data_from, data_to):
    data_to.objects = ["ArtDecoMenuBacking"]
for ob in data_to.objects:
    bpy.context.scene.collection.objects.link(ob)
    ob.name = "MarcoMenu"
    ob.data.name = "MarcoMenu"

# Textura de nogal junto al respaldo, y empaquetada en el .blend para que no dependa de rutas externas.
folder = os.path.join(bb.ROOT, "MarcoMenu")
os.makedirs(folder, exist_ok=True)
tex_copy = os.path.join(folder, "MenuWalnutBaseColor.png")
if os.path.exists(TEX):
    shutil.copy2(TEX, tex_copy)
for img in bpy.data.images:
    if img.name.startswith("MenuWalnut"):
        img.filepath = tex_copy
        img.reload()
        img.pack()

ob = bpy.data.objects["MarcoMenu"]
print("Marco:", len(ob.data.vertices), "vértices, dims", tuple(round(d, 3) for d in ob.dimensions),
      "mats", [m.name for m in ob.data.materials])
print(bb.save_and_export("MarcoMenu", "UI"))
