# Billar (VR · Meta Quest 3)

Unity 6000.6.5f1 · URP · OpenXR + Meta XR SDK. Plataforma activa: Android (Quest).

## El juego

Billar VR con mecánicas raras, solo en modo sentado. Menú principal en un bar, con la vitrina de trofeos.

| Modo | Qué es |
|---|---|
| Campaña «El Torneo Bizarro» | 7 niveles de bola 8 contra la IA, todos abiertos desde el principio. ★ ganar · ★★ con ≤2 faltas · ★★★ sin faltas. Cada nivel ganado da un trofeo |
| Partida rápida | Eliges escenario, mesa, rareza, rival y dificultad |
| Desafíos | 19 retos con las bolas ya colocadas (tronera marcada, por la banda, combinación, en orden, topes, portales, túnel del molino, chicane y nitro en el circuito...). ★ según los tiros usados |
| Práctica libre | Sin rival ni reglas, en cualquier mesa; Pausa → Recolocar triángulo |

| Nivel | Escenario · mesa | Rareza | Rival |
|---|---|---|---|
| 1 · El Bar | Bar · clásica | Ninguna (con ayuda de controles) | Tex |
| 2 · El Armadillo | Bar · clásica | La blanca es un armadillo que se va a pasear tras cada tiro | Tex |
| 3 · Billar Pinball | Bar de noche · circular | Los topes lanzan las bolas, con luz y sonido | Tex |
| 4 · Paño Helado | Bar ártico · clásica | El paño casi no frena; cada 3 turnos una bola se congela 2 turnos | Don Pingüino |
| 5 · Aurora Mística | Bar ártico (aurora) · estrella | Solo 2 troneras despiertas, que rotan; las dormidas son portales. El oso comenta | Don Pingüino |
| 6 · Hoyo en Uno | Bar · minigolf | Aspas del molino, lago y búnkeres de arena | Tex golfista |
| 7 · La Gran Final | Bar tomado por la banda («Tokyo night») · circuito nocturno | Kanjo entra con su deportivo y su banda aparca dentro (uno de sus coches embiste la mesa a mitad de partida). Caos: una rareza distinta cada turno (dos a la vez en la bola 8), y cada 3 turnos sus coches teledirigidos dan una vuelta a la pista empujando las bolas | Kanjo |

Al ganar la final salen los créditos.

Mesas: clásica, circular (club inglés, con topes), estrella mística, minigolf y **circuito nocturno** (estadio con isla
central, bordillos y pilas de neumáticos que hacen de topes). Rarezas sueltas para la partida rápida: armadillo, pinball,
paño helado, bolas congeladas, troneras lunares, **nitro** (golpe ×1,5 con estela), **derrape** (las bolas tuercen a un
lado), **coches teledirigidos** (solo en el circuito) y caos. Los coches son diseños propios, sin marcas.

Sonido: la música de fondo es «El problema» (aportada por el autor); el ambiente de bar es «Colombian billar pool bar» de usbmed (Freesound #636450, **CC-BY 4.0**); los efectos son grabaciones CC0 de Freesound. Nada se genera por código. Origen, autor, licencia y recortes de cada archivo: `Assets/_Billar/Audio/FUENTES.md`; originales en `Audio_origen/`.

Escenas: `MainMenu`, `Escenario_Bar` y `Escenario_Artico` (`Assets/_Billar/Scenes/`). Cada partida se monta al cargar
la escena según el nivel elegido (`MatchSetup` → `MatchBootstrap`). Niveles, mesas, rivales y desafíos son assets en
`Assets/_Billar/Data/`; el progreso se guarda en `billar_progreso.json` (`Application.persistentDataPath`).

## Probar en el Quest (APK)

1. En Unity: **Billar → Exportar APK (Quest)**. Sube la versión (1.1.N; el código Android sigue subiendo) y deja la APK en `Builds/`:
   - `Builds/Billar_v1.1.N.apk` (una por exportación) y `Builds/Billar_ultima.apk` (la más reciente).
   - `Builds/historial.txt` apunta cada exportación (fecha, versión, tamaño, resultado).
2. Instalar: con el Quest conectado por USB (modo desarrollador + "Permitir depuración USB"),
   **Billar → Instalar última APK en Quest**, o **Billar → Exportar APK e instalar en Quest** para hacer las dos cosas.
   También vale SideQuest o `adb install -r Builds/Billar_ultima.apk`.
3. En el casco: Biblioteca → Orígenes desconocidos → Billar.

Requisito de este PC: **Smart App Control desactivado** (bloquea DLL sin firmar del módulo Android de Unity).

## Modelos 3D

Todos hechos en Blender, con su `.blend` de respaldo en `Modelos3D/<Nombre>/`. Ver `Modelos3D/LEEME.md`.
Regenerarlos: ejecutar `Modelos3D/_scripts/generar_todo.py` en Blender y luego **Billar → Construir escenas** en Unity.

## Escenas

Las escenas y los datos se generan con **Billar → Construir escenas** (`Assets/_Billar/Editor/BillarBuilder*.cs`).
Si cambias algo a mano en una escena, ten en cuenta que reconstruir la sobrescribe.

## Controles (modo sentado)

| Acción | Control |
|---|---|
| Apuntar | Joystick derecho (con grip derecho: ajuste fino) |
| Efecto | Joystick izquierdo |
| Potencia / golpear | Mantener gatillo derecho / soltar |
| Vista libre | A |
| Cancelar carga / volver | B |
| Pausa | Menú (mando izquierdo) |
| Bola en mano | Joystick para mover la blanca, gatillo para colocarla |

En el editor sin casco: flechas, WASD, Espacio, Tab, B, Esc.

## Tests

EditMode (`Assets/_Billar/Tests/EditMode/`): reglas de bola 8, desafíos, práctica, geometría de las 5 mesas (y la pista del circuito), obstáculos, nombres de las rarezas, troneras lunares, banco de sonidos y guardado.
