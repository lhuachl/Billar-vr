using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billar.EditorTools
{
    public static partial class BillarBuilder
    {
        private static void BuildMainMenu(GameAssets assets)
        {
            var scene = NewSceneFromTemplate(SceneNames.MainMenu);
            var rig = Object.FindAnyObjectByType<OVRCameraRig>();
            BuildVenueModel(false);
            var lighting = BuildVenueLights(false);
            lighting.Apply(Venue.BarNoche);   // el menú, en penumbra de noche
            foreach (var pr in lighting.presets) pr.lights.SetActive(pr.venue == Venue.BarNoche);

            var anchor = new GameObject("AnclaMesa").transform;
            anchor.position = TablePos;
            BuildPoolLamp(anchor);
            var table = (GameObject)PrefabUtility.InstantiatePrefab(assets.tables[0].prefab);
            table.transform.position = TablePos;
            BuildBalls(false, table.GetComponent<TableGeometry>());

            // Tex mirando la mesa, esperando rival.
            if (assets.rivals.Length > 0 && assets.rivals[0].prefab != null)
            {
                var tex = (GameObject)PrefabUtility.InstantiatePrefab(assets.rivals[0].prefab);
                tex.transform.position = TablePos + new Vector3(-1.75f, 0, 0.9f);
                tex.transform.rotation = Quaternion.LookRotation(TablePos - tex.transform.position);
            }

            BuildComfort(rig.centerEyeAnchor);

            // El jugador empieza en un lado de la mesa mirando hacia ella; el menú aparece delante.
            rig.transform.position = TablePos + new Vector3(-0.3f, 0, -2.4f);
            rig.transform.rotation = Quaternion.LookRotation(Vector3.forward);

            var menuRoot = new GameObject("[Menú]");
            var placer = menuRoot.AddComponent<FaceHeadOnStart>();
            placer.distance = 1.3f;
            placer.heightOffset = -0.15f;
            menuRoot.transform.position = rig.transform.position + rig.transform.forward * 1.3f + Vector3.up * 1.45f;
            menuRoot.transform.rotation = rig.transform.rotation;

            var backing = Model(BackingFbx, "MarcoArtDeco", menuRoot.transform);
            backing.transform.localPosition = new Vector3(0, 0, 0.012f);
            backing.transform.localScale = new Vector3(1.0f, 1.12f, 1f);

            var titleCanvas = Canvas("Titulo", menuRoot.transform, new Vector2(800, 160), 0.8f);
            titleCanvas.transform.localPosition = new Vector3(0, 0.38f, -0.005f);
            Text(titleCanvas.transform, "BILLAR", 92, Gold, new Vector2(0, 18), new Vector2(800, 110), FontStyles.Bold);
            var subtitle = Text(titleCanvas.transform, "Billar VR con mecánicas raras", 34, new Color(0.9f, 0.85f, 0.75f), new Vector2(0, -50), new Vector2(800, 50), FontStyles.Italic);

            var main = MenuPanel("Principal", menuRoot.transform, new[] { "Campaña", "Partida rápida", "Desafíos", "Práctica libre", "2 jugadores", "Opciones", "Salir" });
            var campaignLabels = new string[assets.campaign.Length + 1];
            for (int i = 0; i < assets.campaign.Length; i++) campaignLabels[i] = assets.campaign[i].title;
            campaignLabels[assets.campaign.Length] = "Volver";
            var campaign = MenuPanel("Campaña", menuRoot.transform, campaignLabels);
            var quick = MenuPanel("PartidaRapida", menuRoot.transform, new[] { "Escenario", "Mesa", "Rareza", "Rival", "Dificultad", "¡Jugar!", "Volver" });
            var tableLabels = new string[assets.tables.Length + 1];
            for (int i = 0; i < assets.tables.Length; i++) tableLabels[i] = assets.tables[i].displayName;
            tableLabels[assets.tables.Length] = "Volver";
            var tables = MenuPanel("Mesas", menuRoot.transform, tableLabels);
            var challenges = MenuPanel("Desafios", menuRoot.transform, new[] { "", "", "", "", "", "", "", "‹ Página ›", "Volver" });
            var options = MenuPanel("Opciones", menuRoot.transform, new[] { "Dificultad", "Línea guía", "Viñeta", "Volumen", "Volver" });

            var hints = Canvas("Ayuda", menuRoot.transform, new Vector2(800, 60), 0.8f);
            hints.transform.localPosition = new Vector3(0, -0.47f, -0.005f);
            Text(hints.transform, "Joystick: elegir/cambiar · Gatillo: aceptar · B: volver · Clic joystick izq.: recolocar menú", 21, new Color(0.85f, 0.8f, 0.7f), Vector2.zero, new Vector2(800, 60));

            var menuLight = Light("LuzMenu", menuRoot.transform, LightType.Point, Vector3.zero, new Color(1f, 0.85f, 0.65f), 1.2f, 2.2f, LightShadows.None);
            menuLight.transform.localPosition = new Vector3(0, 0.25f, -0.7f);
            var ui = menuRoot.AddComponent<MainMenuUI>();
            ui.assets = assets;
            ui.mainPanel = main; ui.campaignPanel = campaign; ui.quickPanel = quick; ui.tablePanel = tables;
            ui.challengesPanel = challenges; ui.optionsPanel = options; ui.subtitle = subtitle;
            foreach (var p in new[] { campaign, quick, tables, challenges, options }) p.gameObject.SetActive(false);

            BuildTrophyCase(assets, TablePos + new Vector3(-2.2f, 0, -1.3f), rig.transform.position);   // a la izquierda del jugador, lejos de las mesitas

            SetupAudio(new GameObject("[Audio]").AddComponent<BillarAudio>(), 0.22f);

            BakeReflections(SceneNames.MainMenu);
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{SceneNames.MainMenu}.unity");
        }
    }
}
