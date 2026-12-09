"""
Utilidades de rigging para los personajes de Billar Raro (rig rígido por piezas + animaciones por claves).

Pensado para modelos low-poly hechos de piezas: cada pieza va entera a un hueso (peso 1), así el rig es
estable y barato en Quest (una sola malla con skinning). Las animaciones se escriben con claves de
rotación/posición por hueso y se exportan todas como clips (Idle, Walk, Aim, Celebrate, Angry...).
"""
import os
import shutil
import math
import bpy
from mathutils import Vector, Euler

import billar_blender as bb


def make_armature(name, bones):
    """
    bones = [(nombre, cabeza(x,y,z), cola(x,y,z), padre_o_None), ...] en coordenadas de mundo (Blender).
    Devuelve el objeto armature en modo objeto.
    """
    arm_data = bpy.data.armatures.new(name + "_Esqueleto")
    arm = bpy.data.objects.new(name + "_Rig", arm_data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones
    for (bname, head, tail, parent) in bones:
        b = eb.new(bname)
        b.head = Vector(head)
        b.tail = Vector(tail)
        if parent:
            b.parent = eb[parent]
            b.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    return arm


def assign_part(obj, bone):
    """Toda la pieza al hueso 'bone' (peso 1)."""
    vg = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
    vg.add(list(range(len(obj.data.vertices))), 1.0, 'REPLACE')


def bind(mesh_obj, arm):
    """Añade el modificador Armature y emparenta la malla al rig."""
    mod = mesh_obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    mesh_obj.parent = arm


def add_action(arm, name, length, keys, loop=True):
    """
    keys = {hueso: [(frame, (rx, ry, rz) grados, (lx, ly, lz) o None), ...]}
    Rotaciones en el espacio local del hueso (XYZ euler). Con loop=True se repite el primer fotograma al final.
    """
    if arm.animation_data is None:
        arm.animation_data_create()
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    for pb in arm.pose.bones:
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (0, 0, 0)
        pb.location = (0, 0, 0)
    for bname, frames in keys.items():
        pb = arm.pose.bones[bname]
        seq = list(frames)
        if loop and seq and seq[-1][0] != length:
            seq.append((length,) + tuple(seq[0][1:]))
        for item in seq:
            f, rot = item[0], item[1]
            loc = item[2] if len(item) > 2 else None
            pb.rotation_euler = Euler(tuple(math.radians(a) for a in rot), 'XYZ')
            pb.keyframe_insert("rotation_euler", frame=f)
            if loc is not None:
                pb.location = loc
                pb.keyframe_insert("location", frame=f)
    return act


def export_rigged(name, unity_subdir, group, preview=True):
    """Guarda <ROOT>/<group>/<name>/<name>.blend y exporta FBX con rig y todas las acciones (30 fps)."""
    sc = bpy.context.scene
    sc.render.fps = 30
    sc.render.fps_base = 1.0
    folder = os.path.join(bb.ROOT, group, name)
    os.makedirs(folder, exist_ok=True)
    blend = os.path.join(folder, name + ".blend")
    fbx = os.path.join(folder, name + ".fbx")
    bpy.ops.wm.save_as_mainfile(filepath=blend, copy=True, compress=True)
    bpy.ops.export_scene.fbx(
        filepath=fbx, use_selection=False, object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False,
        use_armature_deform_only=True, armature_nodetype='NULL',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        path_mode='COPY', embed_textures=False)
    dest = os.path.join(bb.UNITY_ART, unity_subdir, name + ".fbx")
    if bb.copiar_activo():
        os.makedirs(os.path.dirname(dest), exist_ok=True)
        shutil.copy2(fbx, dest)
    else:
        with open(bb.PENDIENTES_TXT, "a", encoding="utf-8") as fh:
            fh.write(fbx + "|" + dest + "\n")
    if preview:
        bb.render_preview(os.path.join(folder, name + "_preview.png"))
    return dest


def clear_actions():
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)


def rot_hacia(arm, bone, direction):
    """
    Rotación euler (grados, espacio local del hueso) que lleva el hueso desde su dirección de reposo hasta
    'direction' (espacio del armature), suponiendo que el padre está en reposo. Para dejar recto un hueso
    hijo respecto a su padre, pasar como dirección la de reposo del padre (rest_dir).
    """
    b = arm.data.bones[bone]
    rest = (b.tail_local - b.head_local).normalized()
    q_arm = rest.rotation_difference(Vector(direction).normalized())
    m = b.matrix_local.to_quaternion()
    e = (m.inverted() @ q_arm @ m).to_euler('XYZ')
    return tuple(math.degrees(a) for a in e)


def rest_dir(arm, bone):
    b = arm.data.bones[bone]
    return tuple((b.tail_local - b.head_local).normalized())


def rot_eje(arm, bone, axis, degrees):
    """
    Euler (grados, espacio local del hueso) equivalente a girar el hueso 'degrees' sobre un eje del armature.
    Si padre e hijo giran sobre el mismo eje, los giros se suman bien (piernas al andar, inclinar la espalda).
    """
    from mathutils import Quaternion
    b = arm.data.bones[bone]
    q = Quaternion(Vector(axis).normalized(), math.radians(degrees))
    m = b.matrix_local.to_quaternion()
    e = (m.inverted() @ q @ m).to_euler('XYZ')
    return tuple(math.degrees(a) for a in e)


def loc_local(arm, bone, vec):
    """Desplazamiento 'vec' (espacio del armature) expresado en el espacio local del hueso."""
    b = arm.data.bones[bone]
    return tuple(b.matrix_local.to_quaternion().inverted() @ Vector(vec))
