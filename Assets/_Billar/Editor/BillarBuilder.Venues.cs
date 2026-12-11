using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billar.EditorTools
{
    public static partial class BillarBuilder
    {
        private static readonly Color Warm = new Color(1f, 0.82f, 0.6f);

        /// <summary>Escena de partida en un bar. La mesa, el rival y las rarezas los pone MatchBootstrap al jugar.</summary>
        private static void BuildVenue(string sceneName, bool arctic, GameAssets assets)
        {
            var scene = NewSceneFromTemplate(sceneName);
            var rig = Object.FindAnyObjectByType<OVRCameraRig>();

            var bar = BuildVenueModel(arctic);
            var lighting = BuildVenueLights(arctic);
            if (arctic) BuildBear(bar);
            else
            {
                var final = BuildGranFinal(bar, out var hide);
                for (int i = 0; i < lighting.presets.Length; i++)
                    if (lighting.presets[i].venue == Venue.BarFinal) { lighting.presets[i].show = new[] { final }; lighting.presets[i].hide = hide; }
            }
            var anchor = new GameObject("AnclaMesa").transform;
            anchor.position = TablePos;
            BuildPoolLamp(anchor);

            var ballSet = BuildBalls(true, null);
            var cue = BuildCue("Taco");
            var comfort = BuildComfort(rig.centerEyeAnchor);

            // --- Lógica de juego ---
            var game = new GameObject("[Juego]");
            var tracker = game.AddComponent<ShotTracker>();
            var strike = game.AddComponent<CueStrike>();
            SetupAudio(game.AddComponent<BillarAudio>(), 0.3f);
            var view = game.AddComponent<TableViewRig>();
            view.rigRoot = rig.transform;
            view.head = rig.centerEyeAnchor;
            view.comfort = comfort;

            var guide = BuildGuide(game.transform);
            var hud = BuildAimHud();

            var player = game.AddComponent<SeatedCueController>();
            player.balls = ballSet; player.strike = strike; player.cue = cue; player.guide = guide; player.view = view; player.hud = hud;

            var placer = game.AddComponent<CueBallPlacer>();
            placer.balls = ballSet; placer.view = view;
            placer.ghost = BuildGhostBall("BlancaFantasma").GetComponent<Renderer>();

            var ai = game.AddComponent<AIOpponent>();
            ai.balls = ballSet; ai.strike = strike; ai.cue = cue;

            var boards = new[]
            {
                BuildScoreboard(new Vector3(0.9f, 1.75f, -3.995f), Quaternion.identity),   // cara interior de la pared norte: z = -4.0
                BuildScoreboard(new Vector3(2.6f, 1.75f, 3.995f), Quaternion.Euler(0, 180, 0)),  // pared sur: z = +4.0
            };
            var toast = BuildToast();
            var pause = BuildPauseMenu();

            var tm = game.AddComponent<TurnManager>();
            tm.balls = ballSet; tm.tracker = tracker; tm.strike = strike; tm.player = player; tm.placer = placer;
            tm.ai = ai; tm.view = view; tm.scoreboard = boards[0]; tm.toast = toast; tm.pause = pause;
            pause.turns = tm;
            var mirror = game.AddComponent<ScoreboardMirror>();
            mirror.source = boards[0];
            mirror.copies = new[] { boards[1] };

            var rivalAnchor = new GameObject("AnclaRival").transform;
            rivalAnchor.position = TablePos + new Vector3(0.4f, 0, 1.6f);
            rivalAnchor.rotation = Quaternion.LookRotation(Vector3.back);

            var modsRoot = new GameObject("[Rarezas]").transform;
            var boot = game.AddComponent<MatchBootstrap>();
            boot.assets = assets;
            boot.defaultLevel = assets.campaign[arctic ? 3 : 0];
            boot.tableAnchor = anchor;
            boot.rivalAnchor = rivalAnchor;
            boot.modifiersRoot = modsRoot;
            boot.balls = ballSet; boot.view = view; boot.ai = ai; boot.turns = tm;
            boot.boards = boards; boot.pause = pause; boot.lighting = lighting;

            // El rig empieza mirando la mesa desde un lateral.
            rig.transform.position = TablePos + new Vector3(0, 0, -2.2f);
            rig.transform.rotation = Quaternion.LookRotation(Vector3.forward);

            // Mesa de muestra solo para hornear los reflejos (se quita después).
            var sample = (GameObject)PrefabUtility.InstantiatePrefab(assets.tables[0].prefab);
            sample.transform.position = TablePos;
            BakeReflections(sceneName);
            Object.DestroyImmediate(sample);
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{sceneName}.unity");
        }

        private static UnityEngine.SceneManagement.Scene NewSceneFromTemplate(string name)
        {
            string path = $"{SceneDir}/{name}.unity";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CopyAsset(TemplateScene, path);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
            {
                // Cámara suelta de la plantilla (sobra: la cámara es la del rig), sol y post-proceso (caro en Quest).
                if (go.name == "Main Camera" || go.name == "Directional Light" || go.name == "Global Volume") Object.DestroyImmediate(go);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.27f, 0.2f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.18f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.08f, 0.06f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            return scene;
        }

        private static GameObject BuildVenueModel(bool arctic)
        {
            var bar = Model(arctic ? BarArticoFbx : BarFbx, arctic ? "BarArtico" : "Bar");
            foreach (Transform t in bar.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;

            // Hacer sitio a la mesa de billar: mover dos mesitas con sus taburetes (los dos bares comparten distribución).
            string p = arctic ? "Art_" : "Bar_";
            Vector3 moveB = new Vector3(-2.6f, 0, -2.2f) - new Vector3(-0.8f, 0, 1.6f);
            MoveGroup(bar.transform, p + "MesaB", moveB);
            MoveGroup(bar.transform, p + "MesaC", new Vector3(3.3f, 0, -2.6f) - new Vector3(0.8f, 0, -2.0f));
            MoveGroup(bar.transform, p + "LampMB", moveB);
            MoveGroup(bar.transform, p + "Alfombra_B", moveB);

            var floor = new GameObject("SueloColision");
            floor.transform.SetParent(bar.transform, false);
            var bc = floor.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, -0.05f, 0);
            bc.size = new Vector3(13f, 0.1f, 8.6f);
            return bar;
        }

        private static void MoveGroup(Transform root, string prefix, Vector3 delta)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(prefix)) t.position += delta;
        }

        /// <summary>Luz de la mesa (común, la única con sombras) y un grupo de luces por ajuste de escenario.</summary>
        private static VenueLighting BuildVenueLights(bool arctic)
        {
            var root = new GameObject("[Luces]").transform;
            var lighting = root.gameObject.AddComponent<VenueLighting>();
            var spot = Light("LuzMesa", root, LightType.Spot, TablePos + Vector3.up * 1.86f, Warm, 7f, 4f, LightShadows.Soft);
            spot.transform.rotation = Quaternion.LookRotation(Vector3.down);
            spot.spotAngle = 120f;
            spot.innerSpotAngle = 70f;
            lighting.tableLight = spot;

            if (!arctic)
            {
                var dia = Group(root, "Luces_Bar");
                Light("LuzBarra1", dia, LightType.Point, new Vector3(4.9f, 1.75f, 1.8f), Warm, 1.6f, 3.2f, LightShadows.None);
                Light("LuzBarra2", dia, LightType.Point, new Vector3(4.9f, 1.75f, -1.8f), Warm, 1.6f, 3.2f, LightShadows.None);
                Light("LuzReservados", dia, LightType.Point, new Vector3(-5.0f, 2.0f, 0.7f), Warm, 1.4f, 3.5f, LightShadows.None);
                Light("NeonBar", dia, LightType.Point, new Vector3(5.6f, 2.9f, 0f), new Color(1f, 0.4f, 0.35f), 1.2f, 3f, LightShadows.None);
                Light("NeonCerveza", dia, LightType.Point, new Vector3(3.3f, 2.1f, -3.6f), new Color(0.4f, 0.95f, 1f), 1.0f, 2.8f, LightShadows.None);
                Light("LuzMesita", dia, LightType.Point, new Vector3(2.7f, 2.0f, 2.4f), Warm, 0.9f, 2.5f, LightShadows.None);

                var noche = Group(root, "Luces_Noche");
                Light("LuzBarra", noche, LightType.Point, new Vector3(4.9f, 1.75f, 0f), Warm, 0.9f, 3.2f, LightShadows.None);
                Light("NeonBar", noche, LightType.Point, new Vector3(5.6f, 2.9f, 0f), new Color(1f, 0.35f, 0.5f), 2.2f, 4f, LightShadows.None);
                Light("NeonCerveza", noche, LightType.Point, new Vector3(3.3f, 2.1f, -3.6f), new Color(0.35f, 0.9f, 1f), 1.8f, 3.5f, LightShadows.None);
                Light("AcentoMorado", noche, LightType.Point, TablePos + new Vector3(-1.8f, 2.4f, 1.2f), new Color(0.65f, 0.3f, 1f), 1.4f, 4.5f, LightShadows.None);
                Light("AcentoAzul", noche, LightType.Point, new Vector3(-4.5f, 2.2f, -1.5f), new Color(0.25f, 0.4f, 1f), 1.0f, 4f, LightShadows.None);

                // Gran Final «Tokyo night»: neones magenta, cian y violeta; la barra queda en penumbra cálida.
                // Los intermitentes ámbar y las luces de bajos van en los propios coches ([GranFinal]).
                var fin = Group(root, "Luces_Final");
                Light("LuzBarra", fin, LightType.Point, new Vector3(4.9f, 1.75f, 0f), Warm, 0.7f, 3.2f, LightShadows.None);
                Light("NeonMagenta", fin, LightType.Point, new Vector3(-3.6f, 2.7f, 2.4f), new Color(1f, 0.18f, 0.53f), 1.8f, 5.5f, LightShadows.None);
                Light("NeonCian", fin, LightType.Point, new Vector3(-2.2f, 2.7f, -3.2f), new Color(0.18f, 0.9f, 1f), 1.5f, 5f, LightShadows.None);
                Light("AcentoVioleta", fin, LightType.Point, TablePos + new Vector3(0f, 2.5f, 1.8f), new Color(0.55f, 0.3f, 1f), 1.2f, 4.5f, LightShadows.None);
                Light("NeonBar", fin, LightType.Point, new Vector3(5.6f, 2.9f, 0f), new Color(1f, 0.25f, 0.55f), 1.6f, 4f, LightShadows.None);
                Light("NeonCerveza", fin, LightType.Point, new Vector3(3.3f, 2.1f, -3.6f), new Color(0.35f, 0.9f, 1f), 1.4f, 3.2f, LightShadows.None);

                lighting.presets = new[]
                {
                    Preset(Venue.Bar, dia, new Color(0.34f, 0.27f, 0.2f), new Color(0.24f, 0.18f, 0.14f), new Color(0.11f, 0.08f, 0.06f), 1f),
                    Preset(Venue.BarNoche, noche, new Color(0.16f, 0.12f, 0.22f), new Color(0.12f, 0.09f, 0.15f), new Color(0.05f, 0.04f, 0.06f), 1.1f),
                    Preset(Venue.BarFinal, fin, new Color(0.13f, 0.09f, 0.22f), new Color(0.11f, 0.07f, 0.16f), new Color(0.04f, 0.03f, 0.07f), 1.1f),
                };
            }
            else
            {
                Color cold = new Color(0.8f, 0.92f, 1f);
                var artico = Group(root, "Luces_Artico");
                Light("LuzBarra1", artico, LightType.Point, new Vector3(4.9f, 1.75f, 1.8f), cold, 1.5f, 3.2f, LightShadows.None);
                Light("LuzBarra2", artico, LightType.Point, new Vector3(4.9f, 1.75f, -1.8f), cold, 1.5f, 3.2f, LightShadows.None);
                Light("LuzReservados", artico, LightType.Point, new Vector3(-5.0f, 2.0f, 0.7f), cold, 1.2f, 3.5f, LightShadows.None);
                Light("NeonBar", artico, LightType.Point, new Vector3(5.6f, 2.9f, 0f), new Color(1f, 0.5f, 0.7f), 1.1f, 3f, LightShadows.None);
                Light("NeonCerveza", artico, LightType.Point, new Vector3(3.3f, 2.1f, -3.6f), new Color(0.45f, 1f, 1f), 1.2f, 3f, LightShadows.None);
                Light("Aurora", artico, LightType.Point, new Vector3(0f, 2.8f, -1.6f), new Color(0.3f, 1f, 0.6f), 0.8f, 5f, LightShadows.None);

                var aurora = Group(root, "Luces_Aurora");
                Light("Aurora1", aurora, LightType.Point, new Vector3(-2.5f, 2.8f, -1.6f), new Color(0.25f, 1f, 0.55f), 1.8f, 5.5f, LightShadows.None);
                Light("Aurora2", aurora, LightType.Point, new Vector3(2.5f, 2.8f, -1.6f), new Color(0.3f, 0.9f, 0.8f), 1.6f, 5.5f, LightShadows.None);
                Light("Mistica", aurora, LightType.Point, TablePos + new Vector3(0f, 2.3f, 1.6f), new Color(0.65f, 0.35f, 1f), 1.4f, 4.5f, LightShadows.None);
                Light("LuzBarra", aurora, LightType.Point, new Vector3(4.9f, 1.75f, 0f), cold, 0.8f, 3.2f, LightShadows.None);

                lighting.presets = new[]
                {
                    Preset(Venue.BarArtico, artico, new Color(0.22f, 0.3f, 0.38f), new Color(0.16f, 0.22f, 0.28f), new Color(0.08f, 0.1f, 0.13f), 1f),
                    Preset(Venue.BarAurora, aurora, new Color(0.12f, 0.28f, 0.22f), new Color(0.14f, 0.12f, 0.24f), new Color(0.05f, 0.08f, 0.08f), 0.85f),
                };
            }
            // Para hornear reflejos y ver la escena en el editor: el primer ajuste encendido.
            foreach (var pr in lighting.presets) pr.lights.SetActive(pr.lights == lighting.presets[0].lights);
            return lighting;
        }

        private static Transform Group(Transform parent, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            return g;
        }

        private static VenueLighting.Preset Preset(Venue v, Transform group, Color sky, Color eq, Color ground, float table)
            => new VenueLighting.Preset { venue = v, lights = group.gameObject, sky = sky, equator = eq, ground = ground, tableLight = table };

        /// <summary>Sonda de reflejos horneada: sin ella las bolas brillantes reflejan negro.</summary>
        private static void BakeReflections(string sceneName)
        {
            var go = new GameObject("Reflejos");
            go.transform.position = TablePos + Vector3.up * 1.2f;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = new Vector3(13f, 3.4f, 8.6f);
            probe.center = new Vector3(-TablePos.x, 0.5f, 0);
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.intensity = 1f;
            Lightmapping.BakeReflectionProbe(probe, $"{SceneDir}/{sceneName}_Reflejos.exr");
        }

        private static void BuildPoolLamp(Transform tableAnchor)
        {
            // Origen del modelo en el difusor; sus cadenas llegan justo al techo (3.25 m) desde 1.88 m.
            var lamp = Model(LampFbx, "LamparaMesa");
            lamp.transform.position = tableAnchor.position + Vector3.up * 1.88f;
            foreach (var t in lamp.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            // La luz principal está justo debajo: la lámpara no debe tapar su propia luz.
            foreach (var r in lamp.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Las 16 bolas. Con física, la mesa la asigna MatchBootstrap; sin física (menú) se colocan en triángulo sobre 'table'.</summary>
        private static BallSet BuildBalls(bool physics, TableGeometry table)
        {
            var root = new GameObject("Bolas");
            var set = physics ? root.AddComponent<BallSet>() : null;
            var ballMat = Phys("Ball");
            var layout = table != null ? BallSet.RackLayout(table.definition) : null;
            for (int n = 0; n <= 15; n++)
            {
                // Malla de Blender (Bola.fbx) ya a tamaño real: radio 0.028575 m, escala 1.
                var go = MeshObject(n == 0 ? "Blanca" : "Bola_" + n, BallFbx, Mat($"Ball_{n:00}"), root.transform);
                go.transform.position = layout != null ? table.LocalToBallWorld(layout[n]) : TablePos + new Vector3(n * 0.07f - 0.5f, 0.85f, -0.6f);
                go.transform.rotation = Quaternion.Euler(Random.Range(0, 360f), Random.Range(0, 360f), Random.Range(0, 360f));
                if (!physics) continue;
                var col = go.AddComponent<SphereCollider>();
                col.radius = TableGeometry.BallRadius;
                col.sharedMaterial = ballMat;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = Ball.Mass;
                var ball = go.AddComponent<Ball>();
                ball.number = n;
                set.balls[n] = ball;
            }
            return set;
        }

        private static CueVisual BuildCue(string name)
        {
            var root = new GameObject(name);
            var cue = root.AddComponent<CueVisual>();
            // Taco.fbx ya tiene el pivote en la punta y el cuerpo hacia -Z.
            var model = Model(CueFbx, "Modelo", root.transform);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            cue.normalModel = model;
            root.SetActive(false);
            return cue;
        }

        private static ComfortOverlay BuildComfort(Transform head)
        {
            var root = new GameObject("Confort");
            root.transform.SetParent(head, false);
            var comfort = root.AddComponent<ComfortOverlay>();
            var blink = MeshObject("Parpadeo", OverlayFbx, Mat("Overlay_Black"), root.transform);
            blink.transform.localPosition = new Vector3(0, 0, 0.15f);
            var vig = MeshObject("Vineta", OverlayFbx, Mat("Overlay_Vignette"), root.transform);
            vig.transform.localPosition = new Vector3(0, 0, 0.16f);
            vig.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false; }
            comfort.blinkQuad = blink.GetComponent<Renderer>();
            comfort.vignetteQuad = vig.GetComponent<Renderer>();
            return comfort;
        }

        private static GuideLine BuildGuide(Transform parent)
        {
            var root = new GameObject("LineaGuia");
            root.transform.SetParent(parent, false);
            var g = root.AddComponent<GuideLine>();
            g.cuePath = Line(root.transform, "Recorrido", "Guide_Line", 0.004f);
            g.objectPath = Line(root.transform, "Objetivo", "Guide_Object", 0.004f);
            g.deflectPath = Line(root.transform, "Desvio", "Guide_Line", 0.0025f);
            g.ghostBall = BuildGhostBall("Fantasma").transform;
            g.ghostBall.SetParent(root.transform, true);
            g.ghostBall.gameObject.SetActive(false);
            return g;
        }

        private static LineRenderer Line(Transform parent, string name, string mat, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Mat(mat);
            lr.widthMultiplier = width;
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            lr.enabled = false;
            return lr;
        }

        private static GameObject BuildGhostBall(string name)
        {
            var go = MeshObject(name, BallFbx, Mat("Ghost_Ball"));
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return go;
        }
    }
}
