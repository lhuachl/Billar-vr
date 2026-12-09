"""
Trofeos de la campaña (uno por nivel + la tiza de oro de los desafíos) y la vitrina del bar del menú.

  Trofeos  (Modelos3D/Props/Trofeos/)  8 objetos «Trofeo_<id>», cada uno con el origen en el centro de su base:
    Trofeo_ElBar            dos tacos cruzados            Trofeo_ElArmadillo      armadillo enrollado dorado
    Trofeo_BillarPinball    bola cromada sobre un muelle   Trofeo_PanoHelado       pingüino de hielo
    Trofeo_AuroraMistica    estrella de amatista           Trofeo_HoyoEnUno        bandera de golf y pelota
    Trofeo_LaGranFinal      copa de oro con asas           Trofeo_Desafios         tiza de oro gigante
  El armadillo y el pingüino reutilizan las mallas de ArmadilloBola.blend y Pinguino.blend.

  Vitrina  (Modelos3D/Props/Vitrina/)  armario de nogal de 1.7 x 2.0 x 0.45 m con 2 baldas (4 trofeos por balda)
    y frente de cristal («Vitrina_Cristal», transparente en Unity). Mira hacia -Y.
    Empties «Hueco_1..8»: dónde va cada trofeo (en el orden de la campaña).
"""
import importlib, sys, math
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)
import bpy, bmesh
from mathutils import Vector, Matrix

ROOT = bb.ROOT


def mats():
    return {
        "oro": bb.material("Trofeo_Oro_Laton", (0.95, 0.72, 0.25), metallic=1.0, roughness=0.25),
        "plata": bb.material("Trofeo_Plata_Metal", (0.86, 0.87, 0.9), metallic=1.0, roughness=0.15),
        "peana": bb.material("Trofeo_Peana", (0.06, 0.05, 0.05), roughness=0.35),
        "placa": bb.material("Trofeo_Placa_Laton", (0.85, 0.65, 0.3), metallic=1.0, roughness=0.35),
        "madera": bb.material("Trofeo_Arce", (0.82, 0.6, 0.36), roughness=0.45),
        "ebano": bb.material("Trofeo_Ebano", (0.1, 0.05, 0.03), roughness=0.3),
        "hielo": bb.material("Trofeo_Hielo", (0.72, 0.88, 1.0), roughness=0.1),
        "amatista": bb.material("Trofeo_Amatista", (0.62, 0.3, 0.9), roughness=0.1, emission=(0.45, 0.15, 0.8), emission_strength=0.6),
        "blanco": bb.material("Trofeo_Blanco", (0.95, 0.95, 0.92), roughness=0.4),
        "rojo": bb.material("Trofeo_Rojo", (0.85, 0.12, 0.1), roughness=0.5),
        "verde": bb.material("Trofeo_Cesped", (0.25, 0.6, 0.2), roughness=0.8),
    }


def peana(m, h=0.05, w=0.11):
    """Peana negra con placa dorada al frente (-Y). Devuelve (objetos, altura)."""
    a = bb.new_object("p", bb.box((w, w, h), center=(0, 0, h / 2), bevel=0.004), [m["peana"]])
    b = bb.new_object("p", bb.box((w * 0.7, 0.003, h * 0.45), center=(0, -w / 2 - 0.001, h / 2)), [m["placa"]])
    return [a, b], h


def unir(nombre, objs, x):
    ob = bb.join_into(nombre, objs)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.location = (x, 0, 0)
    return ob


def malla_de(blend, nombre_obj, altura, mat):
    """Copia estática de la malla de otro .blend, escalada a 'altura' y apoyada en z=0."""
    with bpy.data.libraries.load(blend, link=False) as (df, dt):
        dt.objects = [nombre_obj]
    o = dt.objects[0]
    bpy.context.scene.collection.objects.link(o)
    o.parent = None
    o.modifiers.clear()
    o.vertex_groups.clear()
    o.data = o.data.copy()
    o.matrix_world = Matrix.Identity(4)
    me = o.data
    zs = [v.co.z for v in me.vertices]
    s = altura / (max(zs) - min(zs))
    cx = sum(v.co.x for v in me.vertices) / len(me.vertices)
    cy = sum(v.co.y for v in me.vertices) / len(me.vertices)
    me.transform(Matrix.Scale(s, 4) @ Matrix.Translation((-cx, -cy, -min(zs))))
    me.materials.clear()
    me.materials.append(mat)
    for p in me.polygons:
        p.material_index = 0
    if len(me.vertices) > 1500:
        mod = o.modifiers.new("Diezmar", "DECIMATE")
        mod.ratio = 1500 / len(me.vertices)
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return o


def trofeos():
    bb.clear_scene()
    m = mats()
    out = []
    x = 0.0

    # 1. Dos tacos cruzados.
    objs, h = peana(m)
    for ang in (-28, 28):
        t = bb.new_object("t", bb.lathe([(0, 0.006), (0.16, 0.009), (0.22, 0.011), (0.23, 0.007)], 12, 'Z',
                                        [1, 0, 0, 0]), [m["madera"], m["ebano"]])
        t.rotation_euler = (0, math.radians(ang), 0)
        t.location = (0, 0, h)
        objs.append(t)
    out.append(unir("Trofeo_ElBar", objs, x)); x += 0.3

    # 2. Armadillo dorado.
    objs, h = peana(m)
    a = malla_de(f"{ROOT}\\ArmadilloBola\\ArmadilloBola.blend", "ArmadilloBola", 0.12, m["oro"])
    a.location = (0, 0, h)
    objs.append(a)
    out.append(unir("Trofeo_ElArmadillo", objs, x)); x += 0.3

    # 3. Bola de pinball sobre un muelle.
    objs, h = peana(m)
    bm = bmesh.new()
    n, vueltas, r = 120, 5, 0.022
    prev = None
    for i in range(n + 1):
        t = i / n
        a_ = t * vueltas * 2 * math.pi
        c = Vector((math.cos(a_) * r, math.sin(a_) * r, h + t * 0.09))
        ring = []
        for k in range(6):
            b_ = k / 6 * 2 * math.pi
            tang = Vector((-math.sin(a_), math.cos(a_), 0.02)).normalized()
            nrm = Vector((math.cos(a_), math.sin(a_), 0))
            bin_ = tang.cross(nrm)
            ring.append(bm.verts.new(c + (nrm * math.cos(b_) + bin_ * math.sin(b_)) * 0.004))
        if prev:
            for k in range(6):
                bm.faces.new((prev[k], prev[(k + 1) % 6], ring[(k + 1) % 6], ring[k]))
        prev = ring
    objs.append(bb.new_object("m", bm, [m["plata"]], smooth=True))
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=0.035)
    bmesh.ops.translate(bm, vec=Vector((0, 0, h + 0.09 + 0.033)), verts=bm.verts)
    objs.append(bb.new_object("b", bm, [m["plata"]], smooth=True))
    out.append(unir("Trofeo_BillarPinball", objs, x)); x += 0.3

    # 4. Pingüino de hielo.
    objs, h = peana(m)
    p = malla_de(f"{ROOT}\\Personajes\\Pinguino\\Pinguino.blend", "Pinguino", 0.17, m["hielo"])
    p.location = (0, 0, h)
    objs.append(p)
    out.append(unir("Trofeo_PanoHelado", objs, x)); x += 0.3

    # 5. Estrella de amatista (de pie, mirando al frente).
    objs, h = peana(m)
    bm = bmesh.new()
    front, back = [], []
    for k in range(10):
        a_ = math.pi / 2 + k * math.pi / 5
        rr = 0.075 if k % 2 == 0 else 0.032
        px, pz = math.cos(a_) * rr, math.sin(a_) * rr + h + 0.08
        front.append(bm.verts.new((px, -0.012, pz)))
        back.append(bm.verts.new((px, 0.012, pz)))
    cf = bm.verts.new((0, -0.026, h + 0.08))
    cb = bm.verts.new((0, 0.026, h + 0.08))
    for k in range(10):
        j = (k + 1) % 10
        bm.faces.new((front[k], front[j], cf))
        bm.faces.new((back[j], back[k], cb))
        bm.faces.new((front[j], front[k], back[k], back[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    objs.append(bb.new_object("e", bm, [m["amatista"]]))
    objs.append(bb.new_object("s", bb.cylinder(0.006, h, h + 0.012, segments=10), [m["plata"]]))
    out.append(unir("Trofeo_AuroraMistica", objs, x)); x += 0.3

    # 6. Bandera de golf con pelota sobre césped.
    objs, h = peana(m)
    objs.append(bb.new_object("c", bb.box((0.1, 0.1, 0.008), center=(0, 0, h + 0.004)), [m["verde"]]))
    objs.append(bb.new_object("m", bb.cylinder(0.003, h, h + 0.19, center=(0.02, 0.0), segments=8), [m["plata"]]))
    bm = bmesh.new()
    v = [bm.verts.new(c) for c in ((0.02, 0, h + 0.19), (0.02, 0, h + 0.14), (0.09, 0, h + 0.165))]
    bm.faces.new(v)
    bm.faces.new(list(reversed([bm.verts.new(q.co + Vector((0, 0.002, 0))) for q in v])))
    objs.append(bb.new_object("f", bm, [m["rojo"]]))
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=0.016)
    bmesh.ops.translate(bm, vec=Vector((-0.025, -0.01, h + 0.024)), verts=bm.verts)
    objs.append(bb.new_object("g", bm, [m["blanco"]], smooth=True))
    out.append(unir("Trofeo_HoyoEnUno", objs, x)); x += 0.3

    # 7. Copa de oro con asas.
    objs, h = peana(m, h=0.06, w=0.13)
    prof = [(0, 0.045), (0.012, 0.045), (0.02, 0.016), (0.07, 0.01), (0.085, 0.03), (0.12, 0.05), (0.17, 0.06), (0.175, 0.056), (0.13, 0.04)]
    cup = bb.new_object("copa", bb.lathe([(z + h, r) for z, r in prof], 28, 'Z'), [m["oro"]], smooth=True)
    objs.append(cup)
    for sx in (-1, 1):
        # Asa: toro parcial hecho con un anillo de tubos.
        bm = bmesh.new()
        rings = []
        for i in range(13):
            a_ = -math.pi / 2 + i / 12 * math.pi
            c = Vector((sx * (0.05 + math.cos(a_) * 0.03), 0, h + 0.13 + math.sin(a_) * 0.035))
            ring = [bm.verts.new(c + Vector((math.cos(b) * 0.005 * math.cos(a_) * sx, math.sin(b) * 0.005, math.cos(b) * 0.005 * math.sin(a_))))
                    for b in [k / 8 * 2 * math.pi for k in range(8)]]
            rings.append(ring)
        for i in range(12):
            for k in range(8):
                bm.faces.new((rings[i][k], rings[i][(k + 1) % 8], rings[i + 1][(k + 1) % 8], rings[i + 1][k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        objs.append(bb.new_object("asa", bm, [m["oro"]], smooth=True))
    out.append(unir("Trofeo_LaGranFinal", objs, x)); x += 0.3

    # 8. Tiza de oro gigante (desafíos).
    objs, h = peana(m)
    tiza = bb.box((0.07, 0.07, 0.07), center=(0, 0, h + 0.035), bevel=0.006)
    objs.append(bb.new_object("tiza", tiza, [m["oro"]]))
    hueco = bb.new_object("hueco", bb.cylinder(0.022, h + 0.065, h + 0.0705, segments=20), [m["ebano"]])
    objs.append(hueco)
    out.append(unir("Trofeo_Desafios", objs, x)); x += 0.3

    for o in out:
        bb.smooth_by_angle(o, 35)
    print("trofeos:", [(o.name, len(o.data.vertices)) for o in out])
    return bb.save_and_export("Trofeos", "Props", preview=True, group="Props")


def vitrina():
    bb.clear_scene()
    nogal = bb.material("Vitrina_Nogal", (0.32, 0.18, 0.1), roughness=0.4)
    fondo = bb.material("Vitrina_Fondo_Terciopelo", (0.35, 0.05, 0.08), roughness=0.9)
    cristal = bb.material("Vitrina_Cristal", (0.85, 0.92, 0.95), roughness=0.05, alpha=0.2)
    laton = bb.material("Vitrina_Laton", (0.85, 0.65, 0.3), metallic=1.0, roughness=0.3)
    luz = bb.material("Vitrina_Luz", (1.0, 0.92, 0.75), emission=(1.0, 0.9, 0.7), emission_strength=4.0)
    W, H, D, t = 1.7, 2.0, 0.45, 0.04
    piezas = [
        bb.new_object("v", bb.box((W, D, 0.12), center=(0, 0, 0.06)), [nogal]),                     # zócalo
        bb.new_object("v", bb.box((W + 0.06, D + 0.04, 0.06), center=(0, 0, H + 0.03)), [nogal]),     # cornisa
        bb.new_object("v", bb.box((t, D, H), center=(-W / 2 + t / 2, 0, H / 2)), [nogal]),            # laterales
        bb.new_object("v", bb.box((t, D, H), center=(W / 2 - t / 2, 0, H / 2)), [nogal]),
        bb.new_object("v", bb.box((W - 2 * t, 0.02, H - 0.12), center=(0, D / 2 - 0.01, 0.12 + (H - 0.12) / 2)), [fondo]),
        bb.new_object("v", bb.box((t * 0.6, 0.03, H - 0.12), center=(0, -D / 2 + 0.015, 0.12 + (H - 0.12) / 2)), [nogal]),  # parteluz
        bb.new_object("v", bb.box((0.5, 0.02, 0.06), center=(0, -D / 2 - 0.01, H - 0.06)), [laton]),  # placa
    ]
    baldas = [0.75, 1.38]
    for z in [0.12] + baldas:
        piezas.append(bb.new_object("v", bb.box((W - 2 * t, D - 0.06, 0.025), center=(0, 0.01, z + 0.0125)), [nogal]))
        piezas.append(bb.new_object("v", bb.box((W - 2 * t - 0.1, 0.03, 0.01), center=(0, -D / 2 + 0.06, z + 0.06 + 0.55)), [luz]))
    for sx in (-1, 1):
        piezas.append(bb.new_object("v", bb.box((0.015, 0.04, 0.12), center=(sx * 0.06, -D / 2 - 0.03, 1.05)), [laton]))  # tiradores
    mueble = bb.join_into("Vitrina", piezas)
    vidrio = bb.new_object("Vitrina_Cristal", bb.box((W - 2 * t, 0.006, H - 0.14), center=(0, -D / 2 + 0.02, 0.13 + (H - 0.14) / 2)), [cristal])
    # Huecos: 4 trofeos en la balda alta, 4 en la de en medio (orden de campaña), centrados en profundidad.
    zs = [baldas[1] + 0.025, baldas[0] + 0.025]
    k = 0
    for z in zs:
        for i in range(4):
            e = bpy.data.objects.new(f"Hueco_{k + 1}", None)
            e.empty_display_size = 0.05
            e.location = (-0.6 + i * 0.4, 0.0, z)
            bpy.context.scene.collection.objects.link(e)
            k += 1
    bb.smooth_by_angle(mueble, 30)
    return bb.save_and_export("Vitrina", "Props", preview=True, group="Props")


print(trofeos())
print(vitrina())
