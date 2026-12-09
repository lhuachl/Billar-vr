"""
Utilidades comunes para generar los modelos de Billar Raro en Blender.

Convenciones (comprobadas con una exportación de prueba a Unity):
  - Blender +Z  -> Unity +Y (arriba)
  - Blender -Y  -> Unity +Z (frente). Los modelos "miran" hacia -Y en Blender.
  - Blender +X  -> Unity -X
  - Unidades: metros, escala 1. El FBX llega a Unity sin rotación ni escala en la raíz.

Cada modelo se guarda en su propia carpeta de Modelos3D:
  <Nombre>/<Nombre>.blend   (respaldo editable)
  <Nombre>/<Nombre>.fbx     (exportado; se copia también a Assets/_Billar/Art/...)
  <Nombre>/<Nombre>_preview.png
"""
import os
import shutil
import bpy
import bmesh
from mathutils import Vector

ROOT = r"C:\Users\alex\billar\Modelos3D"
UNITY_ART = r"C:\Users\alex\billar\Assets\_Billar\Art"
# Con la variable de entorno BILLAR_NO_UNITY=1 los modelos se generan sin tocar el proyecto de Unity
# (p. ej. mientras compila una APK); los FBX quedan apuntados en _pendientes_unity.txt y se copian con copiar_a_unity().
PENDIENTES_TXT = os.path.join(ROOT, "_pendientes_unity.txt")


def copiar_activo():
    return os.environ.get("BILLAR_NO_UNITY") != "1"


def clear_scene():
    """Vacía la escena actual sin recargar el fichero."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights,
                 bpy.data.curves, bpy.data.images, bpy.data.node_groups, bpy.data.armatures):
        for d in list(coll):
            if d.users == 0:
                coll.remove(d)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0


def srgb_to_linear(c):
    """Blender guarda el color base en espacio lineal; aquí los colores se escriben en sRGB (como un selector de color)."""
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def material(name, color, metallic=0.0, roughness=0.5, emission=None, emission_strength=1.0, alpha=1.0):
    """
    Material Principled sencillo (Unity lo importa como URP Lit con este color).
    color y emission se dan en sRGB. Para que Unity lo trate como metal, el nombre debe contener
    'Laton', 'Metal', 'Cadena', 'Clavo' o 'Hebilla' (ver Assets/_Billar/Editor/BlenderMaterialImport.cs).
    """
    color = srgb_to_linear(color)
    if emission is not None:
        emission = srgb_to_linear(emission)
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if alpha < 1.0:
        bsdf.inputs["Alpha"].default_value = alpha
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    m.diffuse_color = (*color, alpha)
    return m


def new_object(name, bm, mats=None, smooth=False, parent=None):
    """Crea un objeto de malla a partir de un bmesh."""
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for m in mats or []:
        me.materials.append(m)
    if parent is not None:
        ob.parent = parent
    return ob


def lathe(profile, segments=24, axis='Y', mat_index_per_ring=None):
    """
    Sólido de revolución. profile = [(pos_eje, radio), ...] de un extremo al otro.
    axis: eje de revolución. mat_index_per_ring: índice de material para la banda entre el anillo i e i+1.
    Devuelve un bmesh cerrado (con tapas).
    """
    import math
    bm = bmesh.new()
    rings = []
    for (t, r) in profile:
        ring = []
        for s in range(segments):
            a = 2 * math.pi * s / segments
            c, d = math.cos(a) * r, math.sin(a) * r
            if axis == 'Y':
                co = (c, t, d)
            elif axis == 'Z':
                co = (c, d, t)
            else:
                co = (t, c, d)
            ring.append(bm.verts.new(co))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for s in range(segments):
            a, b = rings[i][s], rings[i][(s + 1) % segments]
            c, d = rings[i + 1][(s + 1) % segments], rings[i + 1][s]
            f = bm.faces.new((a, b, c, d))
            if mat_index_per_ring:
                f.material_index = mat_index_per_ring[i]
    # tapas
    f0 = bm.faces.new(list(reversed(rings[0])))
    f1 = bm.faces.new(rings[-1])
    if mat_index_per_ring:
        f0.material_index = mat_index_per_ring[0]
        f1.material_index = mat_index_per_ring[-1]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def box(size, center=(0, 0, 0), bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(center), verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, affect='EDGES')
    return bm


def join_into(name, objects):
    """Une varios objetos en uno (conservando materiales)."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    return ob


def apply_all_transforms(ob):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


def save_and_export(name, unity_subdir, preview=True, group=""):
    """
    Guarda <ROOT>/[<group>/]<name>/<name>.blend (respaldo), exporta el FBX a esa carpeta y lo copia a Unity.
    group agrupa modelos de la misma familia (p. ej. "Mesas"). Devuelve la ruta del FBX dentro de Unity.
    """
    folder = os.path.join(ROOT, group, name)
    os.makedirs(folder, exist_ok=True)
    blend = os.path.join(folder, name + ".blend")
    fbx = os.path.join(folder, name + ".fbx")

    # Copia del .blend: no cambia el fichero abierto en la sesión.
    bpy.ops.wm.save_as_mainfile(filepath=blend, copy=True, compress=True)

    bpy.ops.export_scene.fbx(
        filepath=fbx, use_selection=False, object_types={'MESH', 'EMPTY'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False,
        path_mode='COPY', embed_textures=False)

    dest_dir = os.path.join(UNITY_ART, unity_subdir)
    dest = os.path.join(dest_dir, name + ".fbx")
    if copiar_activo():
        os.makedirs(dest_dir, exist_ok=True)
        shutil.copy2(fbx, dest)
    else:
        with open(PENDIENTES_TXT, "a", encoding="utf-8") as fh:
            fh.write(fbx + "|" + dest + "\n")

    if preview:
        render_preview(os.path.join(folder, name + "_preview.png"))
    return dest


def render_preview(path, size=640):
    """Render rápido con Eevee desde una vista de 3/4 (no se queda en el .blend guardado)."""
    sc = bpy.context.scene
    objs = [o for o in sc.objects if o.type == 'MESH']
    if not objs:
        return
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector(map(min, mn, w))
            mx = Vector(map(max, mx, w))
    center = (mn + mx) / 2
    radius = max((mx - mn).length / 2, 0.05)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    sc.collection.objects.link(cam)
    direction = Vector((0.9, -1.2, 0.7)).normalized()
    cam.location = center + direction * radius * 3.2
    cam.rotation_euler = (center - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam_data.lens = 50
    cam_data.clip_end = 1000

    sun_data = bpy.data.lights.new("PreviewSun", 'SUN')
    sun_data.energy = 3.5
    sun = bpy.data.objects.new("PreviewSun", sun_data)
    sc.collection.objects.link(sun)
    sun.rotation_euler = (0.8, 0.2, 0.6)

    prev_cam = sc.camera
    sc.camera = cam
    r = sc.render
    old = (r.resolution_x, r.resolution_y, r.filepath, r.engine, r.film_transparent)
    try:
        r.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else r.engine
    except TypeError:
        pass
    r.resolution_x = r.resolution_y = size
    r.film_transparent = False
    r.filepath = path
    world = sc.world or bpy.data.worlds.new("World")
    sc.world = world
    world.color = (0.18, 0.16, 0.14)
    bpy.ops.render.render(write_still=True)
    r.resolution_x, r.resolution_y, r.filepath, r.engine, r.film_transparent = old
    sc.camera = prev_cam
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.objects.remove(sun, do_unlink=True)
    bpy.data.cameras.remove(cam_data)
    bpy.data.lights.remove(sun_data)


# ---------------------------------------------------------------------------
# Utilidades para las mesas alternativas (circular, estrella...)
# ---------------------------------------------------------------------------

def loft_rings(rings, closed_profile=True, mat_indices=None):
    """
    Une anillos cerrados (listas de puntos 3D con el mismo número de vértices) en una superficie.
    Con closed_profile=True el último anillo se une con el primero: sale un sólido tipo "toro"
    (sirve para barridos de un perfil cerrado a lo largo de un contorno).
    mat_indices[i] = material de la banda entre el anillo i y el i+1.
    Devuelve (bmesh, anillos_de_vértices).
    """
    bm = bmesh.new()
    vrings = [[bm.verts.new(p) for p in ring] for ring in rings]
    n = len(rings[0])
    bands = len(vrings) if closed_profile else len(vrings) - 1
    for i in range(bands):
        a, b = vrings[i], vrings[(i + 1) % len(vrings)]
        for s in range(n):
            f = bm.faces.new((a[s], a[(s + 1) % n], b[(s + 1) % n], b[s]))
            if mat_indices:
                f.material_index = mat_indices[i]
    return bm, vrings


def fan_cap(bm, ring_verts, center, mat_index=0):
    """Tapa un anillo con un abanico desde un vértice central (vale para contornos estrellados respecto al centro)."""
    c = bm.verts.new(center)
    n = len(ring_verts)
    for s in range(n):
        f = bm.faces.new((ring_verts[s], ring_verts[(s + 1) % n], c))
        f.material_index = mat_index
    return c


def finish_solid(bm):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def cylinder(radius, z0, z1, center=(0, 0), segments=48):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segments,
                          radius1=radius, radius2=radius, depth=z1 - z0)
    bmesh.ops.translate(bm, vec=Vector((center[0], center[1], (z0 + z1) / 2)), verts=bm.verts)
    return bm


def _enum_ids(rna_struct, prop):
    return [i.identifier for i in rna_struct.bl_rna.properties[prop].enum_items]


def boolean_cut(ob, cutters, interior_material=None):
    """
    Resta los objetos 'cutters' de 'ob' (solver exacto) y aplica el resultado a su malla.
    Las caras del corte toman el material de cada cortador (material_mode TRANSFER).
    Los cortadores se borran después.
    """
    if interior_material is not None:
        for c in cutters:
            c.data.materials.clear()
            c.data.materials.append(interior_material)
    coll = bpy.data.collections.new("_cortadores")
    bpy.context.scene.collection.children.link(coll)
    for c in cutters:
        for uc in list(c.users_collection):
            uc.objects.unlink(c)
        coll.objects.link(c)
    mod = ob.modifiers.new("corte", 'BOOLEAN')
    mod.operation = 'DIFFERENCE'
    mod.operand_type = 'COLLECTION'
    mod.collection = coll
    if 'EXACT' in _enum_ids(bpy.types.BooleanModifier, 'solver'):
        mod.solver = 'EXACT'
    if 'TRANSFER' in _enum_ids(bpy.types.BooleanModifier, 'material_mode'):
        mod.material_mode = 'TRANSFER'
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    ob.modifiers.remove(mod)
    old = ob.data
    ob.data = me
    me.name = ob.name
    bpy.data.meshes.remove(old)
    for c in list(coll.objects):
        data = c.data
        bpy.data.objects.remove(c, do_unlink=True)
        if data.users == 0:
            bpy.data.meshes.remove(data)
    bpy.data.collections.remove(coll)
    return ob


def smooth_by_angle(ob, degrees=35.0):
    """Sombreado suave con aristas marcadas como 'sharp' por encima del ángulo (lo respeta el FBX)."""
    import math
    lim = math.radians(degrees)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) != 2 or e.calc_face_angle(0.0) > lim:
            e.smooth = False
    bm.to_mesh(ob.data)
    bm.free()


def planar_uv(ob, half_size, center=(0.0, 0.0), half_y=None):
    """UV proyectada desde arriba: el rectángulo [center ± (half_size, half_y)] ocupa toda la textura."""
    half_y = half_y or half_size
    me = ob.data
    uv = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    for loop in me.loops:
        co = me.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = ((co.x - center[0]) / (2 * half_size) + 0.5,
                                  (co.y - center[1]) / (2 * half_y) + 0.5)


def save_png(path, rgb):
    """Guarda un array numpy (alto, ancho, 3) con colores sRGB 0..1 (fila 0 = abajo) como PNG y lo carga."""
    import numpy as np
    h, w, _ = rgb.shape
    img = bpy.data.images.new("_tmp_png", w, h, alpha=False)
    px = np.ones((h, w, 4), dtype=np.float32)
    px[..., :3] = np.clip(rgb, 0.0, 1.0)
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    return bpy.data.images.load(path, check_existing=False)


def textured_material(name, image, roughness=0.8, metallic=0.0):
    """Material Principled con una textura de color (UVMap)."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = image
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return m


def text_object(body, size, name="Texto"):
    """Texto plano (malla) centrado en el origen, en el plano XY."""
    cu = bpy.data.curves.new(name, 'FONT')
    cu.body = body
    cu.size = size
    try:
        cu.align_x = 'CENTER'
        cu.align_y = 'CENTER'
    except TypeError:
        pass
    tmp = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(tmp)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg))
    bpy.data.objects.remove(tmp, do_unlink=True)
    bpy.data.curves.remove(cu)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def value_noise(n, cells, rng):
    """Ruido de valor suave (n x n) con 'cells' celdas; para texturas procedurales con numpy."""
    import numpy as np
    g = rng.random((cells + 1, cells + 1))
    x = np.linspace(0, cells, n, endpoint=False)
    i = x.astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    fx, fy = f[None, :], f[:, None]
    a, b = g[i][:, i], g[i][:, i + 1]
    c, d = g[i + 1][:, i], g[i + 1][:, i + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(n, rng, base_cells=4, octaves=5):
    import numpy as np
    out = np.zeros((n, n))
    amp, tot, cells = 1.0, 0.0, base_cells
    for _ in range(octaves):
        out += amp * value_noise(n, cells, rng)
        tot += amp
        amp *= 0.5
        cells *= 2
    return out / tot


def loft_uv(bm, vrings, closed_profile=True, scale=0.5):
    """
    UV para una superficie hecha con loft_rings: U a lo largo del contorno (la veta de la madera sigue la baranda),
    V a lo largo del perfil. 'scale' = metros por repetición de la textura.
    """
    n = len(vrings[0])
    uv = bm.loops.layers.uv.verify()

    def cum(points):
        out = [0.0]
        for i in range(1, len(points)):
            out.append(out[-1] + (points[i] - points[i - 1]).length)
        return out

    us = []
    for ring in vrings:
        pts = [v.co for v in ring] + [ring[0].co]
        us.append(cum(pts))                      # n+1 valores: el último cierra el anillo
    prof = [vr[0].co for vr in vrings] + ([vrings[0][0].co] if closed_profile else [])
    vs = cum(prof)
    bands = len(vrings) if closed_profile else len(vrings) - 1
    lookup = {}
    for i in range(bands):
        j = (i + 1) % len(vrings)
        for s in range(n):
            lookup[(vrings[i][s], vrings[i][(s + 1) % n], vrings[j][(s + 1) % n], vrings[j][s])] = (i, s)
    for f in bm.faces:
        key = tuple(l.vert for l in f.loops)
        hit = None
        for rot in range(4):
            k = key[rot:] + key[:rot]
            if k in lookup:
                hit = lookup[k], rot
                break
        if hit is None:
            continue
        (i, s), rot = hit
        i1 = i + 1                                # índice de V del anillo siguiente (sin envolver)
        corners = [(us[i][s], vs[i]), (us[i][s + 1], vs[i]),
                   (us[(i + 1) % len(vrings)][s + 1], vs[i1]), (us[(i + 1) % len(vrings)][s], vs[i1])]
        corners = corners[rot:] + corners[:rot]
        for l, (u, v) in zip(f.loops, corners):
            l[uv].uv = (u / scale, v / scale)


def cylindrical_uv(ob, scale=0.5, center=(0.0, 0.0)):
    """UV cilíndrica (eje Z): U = altura (la veta va vertical), V = vuelta alrededor del eje."""
    import math
    me = ob.data
    uvl = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        angs = []
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            angs.append(math.atan2(co.y - center[1], co.x - center[0]) / (2 * math.pi))
        if max(angs) - min(angs) > 0.5:
            angs = [a + 1.0 if a < 0 else a for a in angs]
        for li, a in zip(p.loop_indices, angs):
            co = me.vertices[me.loops[li].vertex_index].co
            uvl.data[li].uv = (co.z / scale, a * 0.6 / scale)


def periodic_noise(n, cells_x, cells_y, rng):
    """Ruido de valor que se repite sin costuras (para texturas en mosaico)."""
    import numpy as np
    g = rng.random((cells_y, cells_x))

    def axis(cells):
        t = np.arange(n) * cells / n
        i = t.astype(int)
        f = t - i
        return i, (i + 1) % cells, f * f * (3 - 2 * f)

    ix, ix1, fx = axis(cells_x)
    iy, iy1, fy = axis(cells_y)
    fx, fy = fx[None, :], fy[:, None]
    a, b = g[iy][:, ix], g[iy][:, ix1]
    c, d = g[iy1][:, ix], g[iy1][:, ix1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def wood_texture(n, dark, light, seed=1, rings=14):
    """Madera en mosaico con la veta a lo largo de U (horizontal). Colores sRGB."""
    import numpy as np
    rng = np.random.default_rng(seed)
    v = (np.arange(n) / n)[:, None] * np.ones((1, n))
    g = v * rings + 0.9 * periodic_noise(n, 3, 5, rng) + 0.25 * periodic_noise(n, 9, 20, rng)
    stripe = (0.5 + 0.5 * np.cos(2 * np.pi * g)) ** 3
    blotch = periodic_noise(n, 4, 10, rng)
    pores = periodic_noise(n, 24, 360, rng)
    t = np.clip(0.30 + 0.45 * stripe + 0.35 * (blotch - 0.5) - 0.18 * (pores - 0.5), 0, 1)
    dark, light = np.array(dark), np.array(light)
    return dark[None, None, :] + (light - dark)[None, None, :] * t[..., None]


def copiar_a_unity():
    """Copia a Unity los FBX que quedaron pendientes con COPIAR_A_UNITY = False."""
    hechos = []
    if not os.path.exists(PENDIENTES_TXT):
        return hechos
    with open(PENDIENTES_TXT, encoding="utf-8") as fh:
        lineas = [l.strip() for l in fh if "|" in l]
    for linea in lineas:
        fbx, dest = linea.split("|", 1)
        os.makedirs(os.path.dirname(dest), exist_ok=True)
        shutil.copy2(fbx, dest)
        hechos.append(dest)
    os.remove(PENDIENTES_TXT)
    return hechos
