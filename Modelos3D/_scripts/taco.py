"""
Taco de billar (1.47 m). Pivote en la punta; el cuerpo se extiende hacia +Y de Blender
(= -Z en Unity), como espera CueVisual (+Z de la culata hacia la punta).
"""
import importlib, sys
sys.path.insert(0, r"C:\Users\alex\billar\Modelos3D\_scripts")
import billar_blender as bb
importlib.reload(bb)

bb.clear_scene()
M = [
    bb.material("Taco_Suela", (0.13, 0.28, 0.72), roughness=0.9),        # 0 punta (tiza azul)
    bb.material("Taco_Virola", (0.93, 0.92, 0.86), roughness=0.35),      # 1 virola
    bb.material("Taco_Arce", (0.86, 0.66, 0.42), roughness=0.4),         # 2 caña de arce
    bb.material("Taco_Laton", (0.86, 0.66, 0.30), metallic=1.0, roughness=0.3),  # 3 latón
    bb.material("Taco_Ebano", (0.10, 0.05, 0.03), roughness=0.3),        # 4 ébano
    bb.material("Taco_Nacar", (0.88, 0.86, 0.80), roughness=0.25),       # 5 incrustación
    bb.material("Taco_Puno", (0.07, 0.07, 0.08), roughness=0.85),        # 6 puño de lino
    bb.material("Taco_Goma", (0.03, 0.03, 0.03), roughness=0.9),         # 7 tope de goma
]
# (posición desde la punta, radio) y material de cada tramo.
perfil = [
    (0.000, 0.0042), (0.002, 0.0060), (0.012, 0.0062),     # suela
    (0.037, 0.0064),                                        # virola
    (0.300, 0.0072), (0.600, 0.0090), (0.735, 0.0098),      # caña
    (0.738, 0.0106), (0.762, 0.0106),                       # unión de latón
    (0.765, 0.0105), (0.880, 0.0110),                       # antebrazo
    (0.886, 0.0111), (0.892, 0.0111),                       # anillo nácar
    (1.020, 0.0118),                                        # antebrazo
    (1.024, 0.0120), (1.300, 0.0128),                       # puño
    (1.304, 0.0129), (1.312, 0.0129),                       # anillo latón
    (1.455, 0.0142),                                        # manga
    (1.470, 0.0120),                                        # tope
]
mats = [0, 0,  1,  2, 2, 2,  3, 3,  4, 4,  5, 5,  4,  6, 6,  3, 3,  4,  7]
assert len(mats) == len(perfil) - 1
bm = bb.lathe(perfil, segments=16, axis='Y', mat_index_per_ring=mats)
taco = bb.new_object("Taco", bm, M, smooth=True)
print("Taco:", len(taco.data.vertices), "vértices; largo", perfil[-1][0], "m")
print(bb.save_and_export("Taco", "Cue"))
