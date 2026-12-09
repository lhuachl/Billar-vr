"""
Armadillo del Nivel 2, optimizado para Quest a partir de Modelos3D/Armadillo/Armadillo.blend
(modelo original: 77/87 piezas sueltas, cada una con su propio skinning).

Genera dos modelos, cada uno con su .blend de respaldo:
  ArmadilloAndando : una sola malla con skinning + rig de 19 huesos + clips Walk_Loop, RollOut, RollIntoBall.
  ArmadilloBola    : la forma enrollada horneada en una malla estática, del tamaño de una bola de billar.
Ambos a escala real: la bola mide 2 1/4" (0.05715 m) y el armadillo andando, unos 15 cm.
"""
import importlib, sys, os, shutil
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy
from mathutils import Vector, Matrix

SRC = os.path.join(bb.ROOT, "Armadillo", "Armadillo.blend")
DIAMETRO_BOLA = 0.05715
CLIPS = ["Walk_Loop", "RollOut", "RollIntoBall"]


def cargar_escena(nombre):
    """Trae los objetos de una escena del .blend original a la escena actual."""
    with bpy.data.libraries.load(SRC, link=False) as (df, dt):
        dt.scenes = [nombre]
    sc = dt.scenes[0]
    objs = list(sc.objects)
    for o in objs:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        bpy.context.scene.collection.objects.link(o)
    bpy.data.scenes.remove(sc)
    return objs


def aplicar_modificadores(mallas, incluir_armature):
    for o in mallas:
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            if m.type == 'ARMATURE' and not incluir_armature:
                continue
            try:
                bpy.ops.object.modifier_apply(modifier=m.name)
            except RuntimeError as e:
                print("  no se pudo aplicar", m.name, "en", o.name, e)


def bounds(objs):
    mn = Vector((1e9,) * 3); mx = Vector((-1e9,) * 3)
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    return mn, mx


def limpiar_acciones(conservar):
    for a in list(bpy.data.actions):
        if a.name not in conservar:
            bpy.data.actions.remove(a)


# ======================================================================= Bola (estática)
bb.clear_scene()
objs = cargar_escena("Armadillo_Ball_Rolling_Unity")
rig = next(o for o in objs if o.type == 'ARMATURE')
mallas = [o for o in objs if o.type == 'MESH']
# La forma enrollada es la POSE (la pose de reposo es el animal estirado): primer fotograma de Roll_Loop.
rig.data.pose_position = 'POSE'
if rig.animation_data is None:
    rig.animation_data_create()
rig.animation_data.action = bpy.data.actions.get("Roll_Loop")
bpy.context.scene.frame_set(1)
bpy.context.view_layer.update()
aplicar_modificadores(mallas, incluir_armature=True)
for o in mallas:
    o.parent = None
    o.matrix_world = o.matrix_world.copy()
bola = bb.join_into("ArmadilloBola", mallas)
bpy.data.objects.remove(rig, do_unlink=True)
mn, mx = bounds([bola])
diametro_modelo = max(mx - mn)
escala = DIAMETRO_BOLA / diametro_modelo
centro = (mn + mx) / 2
# Centrar en el origen y escalar a tamaño de bola.
bola.data.transform(Matrix.Translation(-centro))
bola.matrix_world = Matrix()
bola.data.transform(Matrix.Scale(escala, 4))
for p in bola.data.polygons:
    p.use_smooth = True
limpiar_acciones([])
print(f"ArmadilloBola: {len(bola.data.vertices)} vértices, diámetro original {diametro_modelo:.3f} -> escala {escala:.5f}")
print(bb.save_and_export("ArmadilloBola", "Armadillo"))

# ======================================================================= Andando (con skinning)
bb.clear_scene()
objs = cargar_escena("Armadillo_Quadruped_Unity")
rig = next(o for o in objs if o.type == 'ARMATURE')
mallas = [o for o in objs if o.type == 'MESH']
rig.data.pose_position = 'REST'
bpy.context.view_layer.update()
aplicar_modificadores(mallas, incluir_armature=False)   # solidify/bevel; el Armature se queda
cuerpo = bb.join_into("ArmadilloAndando", mallas)
rig.data.pose_position = 'POSE'
limpiar_acciones(CLIPS)
if rig.animation_data is None:
    rig.animation_data_create()
rig.animation_data.action = bpy.data.actions.get("Walk_Loop")
for a in bpy.data.actions:
    a.use_fake_user = True
mn, mx = bounds([cuerpo])
print(f"ArmadilloAndando: {len(cuerpo.data.vertices)} vértices, {len(cuerpo.data.materials)} materiales, "
      f"modificadores {[m.type for m in cuerpo.modifiers]}, tamaño {tuple(round(v, 3) for v in (mx - mn))}, acciones {[a.name for a in bpy.data.actions]}")

# Las animaciones originales están hechas a 30 fps.
bpy.context.scene.render.fps = 30
bpy.context.scene.render.fps_base = 1.0
bpy.context.scene.frame_start, bpy.context.scene.frame_end = 1, 60
# Respaldo y exportación con animaciones (escala global para que llegue a tamaño real).
carpeta = os.path.join(bb.ROOT, "ArmadilloAndando")
os.makedirs(carpeta, exist_ok=True)
blend = os.path.join(carpeta, "ArmadilloAndando.blend")
fbx = os.path.join(carpeta, "ArmadilloAndando.fbx")
bpy.ops.wm.save_as_mainfile(filepath=blend, copy=True, compress=True)
bpy.ops.export_scene.fbx(
    filepath=fbx, use_selection=False, object_types={'ARMATURE', 'MESH'},
    global_scale=escala, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z', axis_up='Y', bake_space_transform=False,
    mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False,
    use_armature_deform_only=True, armature_nodetype='NULL',
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
    path_mode='COPY', embed_textures=False)
destino = os.path.join(bb.UNITY_ART, "Armadillo", "ArmadilloAndando.fbx")
shutil.copy2(fbx, destino)
bb.render_preview(os.path.join(carpeta, "ArmadilloAndando_preview.png"))
print(destino)
