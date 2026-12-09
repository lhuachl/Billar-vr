"""
Mesa de billar (versión con troneras alineadas, la que usa el juego).
Fuente original: integrador-billar/JUEGO_BILLAR/Assets/Models/Imported/PoolTable/mesa_billar_fixed.fbx
(no tenía .blend). Se importa, se le enlazan sus texturas y se guarda como respaldo editable.
Medidas que usa la física (TableGeometry): paño a 0.785 m, zona de juego 2.235 x 1.1176 m.
"""
import importlib, sys, os, shutil
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy

SRC = r"C:\Users\alex\integrador-billar\JUEGO_BILLAR\Assets\Models\Imported\PoolTable\mesa_billar_fixed.fbx"
TEXDIR = r"C:\Users\alex\integrador-billar\JUEGO_BILLAR\Assets\Models\Imported\PoolTable\Textures"

bb.clear_scene()
bpy.ops.import_scene.fbx(filepath=SRC, axis_forward='-Z', axis_up='Y', use_custom_normals=True)
for o in bpy.context.scene.objects:
    if o.type == 'EMPTY' and not o.children:
        bpy.data.objects.remove(o, do_unlink=True)

folder = os.path.join(bb.ROOT, "Mesas", "MesaBillar")
texout = os.path.join(folder, "texturas")
os.makedirs(texout, exist_ok=True)
for f in os.listdir(TEXDIR):
    if f.lower().endswith(".png"):
        shutil.copy2(os.path.join(TEXDIR, f), os.path.join(texout, f))


def enlazar(mat_name, base, normal):
    m = bpy.data.materials.get(mat_name)
    if m is None:
        print("sin material", mat_name)
        return
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tb = nt.nodes.new("ShaderNodeTexImage")
    tb.image = bpy.data.images.load(os.path.join(texout, base), check_existing=True)
    nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage")
    tn.image = bpy.data.images.load(os.path.join(texout, normal), check_existing=True)
    tn.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])


enlazar("02_Tapete_carbon", "tapete_carbon_basecolor.png", "tapete_carbon_normal.png")
enlazar("01_Plata_suave", "roble_plateado_basecolor.png", "roble_plateado_normal.png")

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in meshes:
    print(o.name, tuple(round(d, 3) for d in o.dimensions), "parent:", o.parent.name if o.parent else None)
print(bb.save_and_export("MesaBillar", "PoolTable", group="Mesas"))
