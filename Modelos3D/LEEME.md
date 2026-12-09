# Modelos 3D de Billar

Todos los modelos del juego están hechos en **Blender** (5.2). Cada uno tiene su carpeta con (las mesas, cada una en la suya, dentro de `Mesas/`):

| Archivo | Para qué |
|---|---|
| `<Nombre>.blend` | **Respaldo editable** (la fuente). Es lo que hay que abrir para modificar el modelo. |
| `<Nombre>.fbx` | Exportado para Unity (copiado también a `Assets/_Billar/Art/...`). |
| `<Nombre>_preview.png` | Vista previa rápida. |

Esta carpeta está **fuera de `Assets`** a propósito: Unity no importa los `.blend` y así no hace falta Blender para abrir el proyecto.

## Modelos

| Modelo | Carpeta | En Unity | Origen |
|---|---|---|---|
| Bar (sala completa) | `Bar/` | `Art/Bar/bar.fbx` | `C:\Users\alex\modelos-3d\bar.blend` (copiado aquí con sus texturas) |
| Mesa de billar | `Mesas/MesaBillar/` | `Art/PoolTable/MesaBillar.fbx` | Importada del `mesa_billar_fixed.fbx` del proyecto anterior (que no tenía `.blend`), con sus texturas enlazadas. Geometría idéntica a la que mide la física. |
| Bola | `Bola/` | `Art/Balls/Bola.fbx` | `_scripts/bola.py`. Esfera UV de radio 0.028575 m; las 16 bolas y las bolas fantasma usan esta malla con distinto material. |
| Taco | `Taco/` | `Art/Cue/Taco.fbx` | `_scripts/taco.py`. 1.47 m, pivote en la punta. |
| Rival (vaquero) | `Rival/` | `Art/Rival/Rival.fbx` | `_scripts/rival.py`. ~1.89 m con sombrero, origen en el suelo. |
| Lámpara de la mesa | `LamparaMesa/` | `Art/Lamp/LamparaMesa.fbx` | `_scripts/lampara_mesa.py`. Origen en el difusor; cadenas hasta el techo (3.25 m). |
| Pizarra del marcador | `Pizarra/` | `Art/Scoreboard/Pizarra.fbx` | `_scripts/pizarra.py`. Origen en el plano de la pared. |
| Marco Art Deco del menú | `MarcoMenu/` | `Art/UI/MarcoMenu.fbx` | `_scripts/marco_menu.py`, a partir del `.blend` original del proyecto anterior. |
| Plano de confort | `PlanoOverlay/` | `Art/Overlay/PlanoOverlay.fbx` | `_scripts/plano_overlay.py`. Plano 1x1 para el parpadeo y la viñeta pegados a la cámara. |
| Armadillo (original) | `Armadillo/` | — | `Armadillo.blend`: modelo y animaciones originales (77/87 piezas sueltas). Se conservan también los FBX originales. |
| Armadillo bola (Nivel 2) | `ArmadilloBola/` | `Art/Armadillo/ArmadilloBola.fbx` | `_scripts/armadillo.py`. Forma enrollada horneada en una malla estática de 5.715 cm: es la blanca del Nivel 2. |
| Armadillo andando (Nivel 2) | `ArmadilloAndando/` | `Art/Armadillo/ArmadilloAndando.fbx` | `_scripts/armadillo.py`. Una sola malla con skinning, rig de 19 huesos y clips RollOut, Walk_Loop y RollIntoBall (30 fps), a escala real (~15 cm). |
| Mesa circular "Club inglés"  | `Mesas/MesaCircular/` | `Art/MesasAlternativas/MesaCircular.fbx` (+ `Textures/`) | `_scripts/mesa_circular.py`. Zona de juego circular de 2.14 m, paño a 0.785 m, 6 troneras y 7 topes de goma (obstáculos). Paño burdeos, nogal, latón. Medidas para la física en `MesaCircular_geometria.json`. |
| Mesa en estrella "Mística" | `Mesas/MesaEstrella/` | `Art/MesasAlternativas/MesaEstrella.fbx` (+ `Textures/`) | `_scripts/mesa_estrella.py`. Estrella de 5 puntas (puntas a 1.40 m, interior a 0.66 m, ~2.7 m² de juego) con una tronera en cada punta (boca de 12.5 cm). Paño índigo con sol, lunas y estrellas plateadas, wengué, plata, terciopelo violeta, cristales de amatista y patas sobre bolas de cristal. Medidas y contorno para la física en `MesaEstrella_geometria.json`. |
| Mesa minigolf | `Mesas/MesaMinigolf/` | `Art/MesasAlternativas/MesaMinigolf.fbx` (+ `Textures/`) | `_scripts/mesa_minigolf.py`. Rectangular de 2.80 x 1.40 m con 6 hoyos-tronera y obstáculos en el paño: molino con túnel (aspas aparte, `Molino_Aspas`, para animarlas), faro en un lago, dos troncos en embudo y rocas. Césped, caoba, verde inglés, latón y marfil; patas de pelota de golf sobre tee. Medidas y obstáculos en `MesaMinigolf_geometria.json`. |
| Bar ártico | `Escenarios/BarArtico/` | `Art/BarArtico/BarArtico.fbx` | `C:Usersalexmodelos-3dar_artico.blend` copiado con sus texturas (carámbanos, aurora, pingüinos, cabeza de oso). Niveles 4 y 5. |
| Tex (vaquero con rig) | `Personajes/Tex/` | `Art/Personajes/Tex.fbx` | `_scripts/rival.py` + `rig_util.py`. Una malla con skinning y clips Idle, Aim, Celebrate y Angry. |
| Tex golfista | `Personajes/TexGolfista/` | `Art/Personajes/TexGolfista.fbx` | `_scripts/rival.py` (variante con gorra plana y chaleco de rombos). Nivel 6. |
| Pingüino rival | `Personajes/Pinguino/` | `Art/Personajes/Pinguino.fbx` | `_scripts/pinguino.py`. Sacado del bar ártico, escalado a ~1.3 m, rig con anadeo y aletas. Niveles 4 y 5. |
| Kanjo (jefe final) | `Personajes/Kanjo/` | `Art/Personajes/Kanjo.fbx` | `_scripts/kanjo.py`, a partir de `C:UsersalexStreet_Racer_Character.blend`: 1.82 m, clips Idle (original), Walk, Aim, Celebrate y Angry. |
| Oso comentarista | `Personajes/OsoComentarista/` | `Art/Personajes/OsoComentarista.fbx` | `_scripts/oso_comentarista.py`. Cabeza de oso de trofeo con la mandíbula aparte (`OsoComentarista_Mandibula`, pivote en la bisagra; girar en +X la abre). |
| Bloque de hielo | `Props/BloqueHielo/` | `Art/Props/BloqueHielo.fbx` | `_scripts/bloque_hielo.py`. Cubo de 7.4 cm que envuelve una bola congelada (nivel 4). |
| Deportivo de Kanjo | `Props/DeportivoKanjo/` | `Art/Props/DeportivoKanjo.fbx` | `_scripts/deportivo_kanjo.py`, a partir de `Toyota_Supra_MK4_Game.blend` (LOD0) **sin emblema ni rótulos de marca** (se borran en el script). Carrocería + 4 ruedas con el origen centrado. 2.3 × 4.72 × 1.28 m. |
| Rifle-taco | `Props/RifleTaco/` | `Art/Props/RifleTaco.fbx` | `_scripts/rifle_taco.py`, a partir de `weapon_scifi.blend`. Punta del cañón en el origen y cuerpo hacia +Y, como el taco. 1.145 m. |
| Pared rota | `Props/ParedRota/` | `Art/Props/ParedRota.fbx` | `_scripts/pared_rota.py`. Pared del bar (8.6 × 3.18 m, materiales del `Bar.blend`) con el boquete del coche, 14 `Cascote_XX` sueltos y la calle con farola detrás. Nivel 7. |
| Trofeos y vitrina | `Props/Trofeos/`, `Props/Vitrina/` | `Art/Props/Trofeos.fbx`, `Art/Props/Vitrina.fbx` | `_scripts/trofeos.py`. Un trofeo por nivel (`Trofeo_ElBar` ... `Trofeo_LaGranFinal`) más `Trofeo_Desafios`; vitrina de 1.7 × 2.0 m con huecos `Hueco_1..8`. Menú principal. |

## Regenerar

Los modelos hechos por código se pueden regenerar desde Blender (pestaña *Scripting*):

```python
exec(open(r"C:\Users\alex\billar\Modelos3D\_scripts\generar_todo.py", encoding="utf-8").read())
```

Eso vuelve a guardar cada `.blend`, exporta los FBX y los copia a Unity. Después, en Unity: **Billar → Construir escenas**.

Si editas un `.blend` a mano, exporta el FBX con los mismos ajustes que `billar_blender.save_and_export`
(o ejecuta su script) y vuelve a construir las escenas.

## Convenciones (comprobadas exportando a Unity)

- Blender **+Z** = Unity **+Y** (arriba). Blender **−Y** = Unity **+Z** (frente): los modelos miran hacia −Y en Blender.
- Metros, escala 1. El FBX llega sin rotación ni escala en la raíz.
- Colores de los scripts en sRGB (se pasan a lineal al crear el material).
- Para que un material sea metálico en Unity, su nombre debe contener `Laton`, `Metal`, `Cadena`, `Clavo` o `Hebilla`
  (el FBX de Blender no transmite el valor Metallic; lo aplica `Assets/_Billar/Editor/BlenderMaterialImport.cs`).

## Modelos descartados

- Las unidades de StarCraft que hay en el equipo **no se usan**: son personajes de Blizzard.
