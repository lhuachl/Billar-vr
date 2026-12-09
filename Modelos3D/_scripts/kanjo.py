"""
Kanjo, el Street Racer: jefe final (Nivel 7, «La Gran Final").
Origen: C:\\Users\\alex\\Street_Racer_Character.blend (una malla con skinning,
rig humanoide de 22 huesos y un clip de reposo de 121 fotogramas).

Aquí se trae la malla y el rig, se escala a 1.82 m y se añaden los clips que usa el RivalController:
  Idle (el original), Walk, Aim, Celebrate, Angry.
Mira hacia -Y (convención del proyecto). Nota: en este rig los huesos «.L» están en -X.
Se guarda en Modelos3D/Personajes/Kanjo/ y se exporta a Assets/_Billar/Art/Personajes/Kanjo.fbx.
"""
import importlib, sys
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
import rig_util as ru
importlib.reload(bb)
importlib.reload(ru)
import bpy

SRC = r"C:\Users\alex\Street_Racer_Character.blend"
ALTURA = 1.82

bb.clear_scene()
ru.clear_actions()
with bpy.data.libraries.load(SRC, link=False) as (df, dt):
    dt.objects = ["StreetRacer_SkinnedMesh", "StreetRacer_Rig"]
    dt.actions = ["StreetRacer_RigAction"]
for o in dt.objects:
    bpy.context.scene.collection.objects.link(o)
mesh = bpy.data.objects["StreetRacer_SkinnedMesh"]
arm = bpy.data.objects["StreetRacer_Rig"]
mesh.name = mesh.data.name = "Kanjo"
arm.name = "Kanjo_Rig"
s = ALTURA / mesh.dimensions.z
arm.scale = (s, s, s)

idle = bpy.data.actions["StreetRacer_RigAction"]
idle.name = "Idle"
idle.use_fake_user = True

X = (1, 0, 0)       # eje lateral: ángulo negativo = hacia delante (-Y)
Z = (0, 0, 1)
R = ru.rot_eje
D, I = "L", "R"     # D = brazo/pierna en -X (derecha del personaje), I = en +X


def pierna(lado, ang, rodilla):
    return {f"thigh.{lado}": ru.rot_eje(arm, f"thigh.{lado}", X, -ang),
            f"shin.{lado}": ru.rot_eje(arm, f"shin.{lado}", X, -ang + rodilla)}


# ---------------------------------------------------------------- Walk (30 f, bucle)
walk = {}
for f, a, kd, ki in [(0, 22, 5, 25), (8, 0, 30, 5), (15, -22, 25, 5), (23, 0, 5, 30)]:
    for lado, ang, rod in ((D, a, kd), (I, -a, ki)):
        for b, rot in pierna(lado, ang, rod).items():
            walk.setdefault(b, []).append((f, rot))
for f, a in [(0, -16), (15, 16)]:
    walk.setdefault(f"upper_arm.{D}", []).append((f, R(arm, f"upper_arm.{D}", X, a)))
    walk.setdefault(f"upper_arm.{I}", []).append((f, R(arm, f"upper_arm.{I}", X, -a)))
walk["pelvis"] = [(0, (0, 0, 0), (0, 0, 0)), (8, (0, 0, 0), ru.loc_local(arm, "pelvis", (0, 0, 0.025))),
                  (15, (0, 0, 0), (0, 0, 0)), (23, (0, 0, 0), ru.loc_local(arm, "pelvis", (0, 0, 0.025)))]
walk["spine"] = [(0, R(arm, "spine", Z, 4)), (15, R(arm, "spine", Z, -4))]
ru.add_action(arm, "Walk", 30, walk)

# ---------------------------------------------------------------- Aim (30 f, bucle): inclinado sobre la mesa
aim = {
    "spine": [(0, R(arm, "spine", X, 22)), (15, R(arm, "spine", X, 24))],
    "chest": [(0, R(arm, "chest", X, 12))],
    "neck": [(0, R(arm, "neck", X, -18))],
    "head": [(0, R(arm, "head", X, -12))],
    f"upper_arm.{D}": [(0, ru.rot_hacia(arm, f"upper_arm.{D}", (-0.25, -0.75, -0.6)))],
    f"forearm.{D}": [(0, ru.rot_hacia(arm, f"forearm.{D}", (0.1, -0.95, 0.2)))],
    f"upper_arm.{I}": [(0, ru.rot_hacia(arm, f"upper_arm.{I}", (0.35, 0.2, -0.9))), (15, ru.rot_hacia(arm, f"upper_arm.{I}", (0.35, 0.28, -0.88)))],
    f"forearm.{I}": [(0, ru.rot_hacia(arm, f"forearm.{I}", (-0.2, -0.85, -0.45)))],
    f"thigh.{D}": [(0, R(arm, f"thigh.{D}", X, -12))],
    f"thigh.{I}": [(0, R(arm, f"thigh.{I}", X, 8))],
}
ru.add_action(arm, "Aim", 30, aim)

# ---------------------------------------------------------------- Celebrate (30 f, bucle): brazos arriba y saltitos
cel = {
    f"upper_arm.{D}": [(0, ru.rot_hacia(arm, f"upper_arm.{D}", (-0.4, -0.1, 0.91))), (15, ru.rot_hacia(arm, f"upper_arm.{D}", (-0.55, -0.05, 0.83)))],
    f"upper_arm.{I}": [(0, ru.rot_hacia(arm, f"upper_arm.{I}", (0.4, -0.1, 0.91))), (15, ru.rot_hacia(arm, f"upper_arm.{I}", (0.55, -0.05, 0.83)))],
    f"forearm.{D}": [(0, ru.rot_hacia(arm, f"forearm.{D}", ru.rest_dir(arm, f"upper_arm.{D}")))],
    f"forearm.{I}": [(0, ru.rot_hacia(arm, f"forearm.{I}", ru.rest_dir(arm, f"upper_arm.{I}")))],
    "root": [(0, (0, 0, 0), (0, 0, 0)), (7, (0, 0, 0), ru.loc_local(arm, "root", (0, 0, 0.09))), (15, (0, 0, 0), (0, 0, 0)),
             (22, (0, 0, 0), ru.loc_local(arm, "root", (0, 0, 0.09)))],
    "head": [(0, R(arm, "head", X, -14)), (15, R(arm, "head", X, -8))],
}
ru.add_action(arm, "Celebrate", 30, cel)

# ---------------------------------------------------------------- Angry (36 f, bucle): niega con la cabeza y pisa fuerte
ang = {
    "neck": [(0, R(arm, "neck", Z, 0)), (6, R(arm, "neck", Z, 18)), (12, R(arm, "neck", Z, -18)), (18, R(arm, "neck", Z, 18)), (24, R(arm, "neck", Z, -18)), (30, R(arm, "neck", Z, 0))],
    "spine": [(0, R(arm, "spine", X, 8))],
    f"upper_arm.{D}": [(0, ru.rot_hacia(arm, f"upper_arm.{D}", (-0.5, -0.25, -0.83)))],
    f"upper_arm.{I}": [(0, ru.rot_hacia(arm, f"upper_arm.{I}", (0.5, -0.25, -0.83)))],
    f"forearm.{D}": [(0, ru.rot_hacia(arm, f"forearm.{D}", (0.3, -0.9, 0.3)))],
    f"forearm.{I}": [(0, ru.rot_hacia(arm, f"forearm.{I}", (-0.3, -0.9, 0.3)))],
    f"thigh.{D}": [(0, (0, 0, 0)), (9, R(arm, f"thigh.{D}", X, -25)), (14, (0, 0, 0))],
    f"shin.{D}": [(0, (0, 0, 0)), (9, R(arm, f"shin.{D}", X, 20)), (14, (0, 0, 0))],
}
ru.add_action(arm, "Angry", 36, ang)

arm.animation_data.action = idle
bpy.context.scene.frame_set(1)
print(ru.export_rigged("Kanjo", "Personajes", "Personajes"))
