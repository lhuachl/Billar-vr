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

            // Menú: prefab hecho a mano (tablero de lotería con las 7 cartas y las opciones), delante del jugador.
            var ui = UiPrefab<MainMenuUI>("UI_MenuPrincipal");
            ui.transform.SetPositionAndRotation(rig.transform.position + rig.transform.forward * 1.3f + Vector3.up * 1.45f, rig.transform.rotation);
            ui.assets = assets;

            BuildTrophyCase(assets, TablePos + new Vector3(-2.2f, 0, -1.3f), rig.transform.position);   // a la izquierda del jugador, lejos de las mesitas

            SetupAudio(new GameObject("[Audio]").AddComponent<BillarAudio>(), 0.22f);

            BakeReflections(SceneNames.MainMenu);
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{SceneNames.MainMenu}.unity");
        }
    }
}
