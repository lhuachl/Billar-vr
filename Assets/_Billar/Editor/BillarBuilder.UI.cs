using TMPro;
using UnityEditor;
using UnityEngine;

namespace Billar.EditorTools
{
    /// <summary>
    /// La interfaz no se genera por código: son prefabs hechos a mano en Assets/_Billar/Prefabs/UI
    /// (lenguaje visual «cartas de lotería», ver DESIGN.md). Aquí solo se colocan en las escenas.
    /// </summary>
    public static partial class BillarBuilder
    {
        private const string UiPrefabDir = Root + "/Prefabs/UI";

        /// <summary>Instancia un prefab de UI (enlazado al prefab) y devuelve su componente <typeparamref name="T"/>.</summary>
        private static T UiPrefab<T>(string name, Transform parent = null) where T : Component
        {
            string path = $"{UiPrefabDir}/{name}.prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) throw new System.IO.FileNotFoundException("[Billar] Falta el prefab de UI " + path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            var c = go.GetComponentInChildren<T>(true);
            if (c == null) throw new System.Exception($"[Billar] {path} no tiene {typeof(T).Name}");
            return c;
        }

        private static AimHud BuildAimHud() => UiPrefab<AimHud>("UI_HudApuntado");
        private static Toast BuildToast() => UiPrefab<Toast>("UI_Mensaje");
        private static PauseMenu BuildPauseMenu() => UiPrefab<PauseMenu>("UI_Pausa");

        /// <summary>Pizarra de Blender colgada en la pared (frente hacia +Z del modelo) con el marcador escrito encima.</summary>
        private static Scoreboard BuildScoreboard(Vector3 wallPos, Quaternion facing)
        {
            var board = Model(BoardFbx, "Pizarra");
            board.transform.SetPositionAndRotation(wallPos, facing);
            foreach (var t in board.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            // El canvas UGUI se ve desde su -Z: va girado 180 grados y pegado a la superficie (a 2 cm de la pared).
            var sb = UiPrefab<Scoreboard>("UI_Marcador", board.transform);
            sb.transform.localPosition = new Vector3(0, 0, 0.022f);
            sb.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return sb;
        }

        private static SpeechBubble BuildSpeechBubble(Transform parent, float height, float pitch, float rate)
        {
            var sb = UiPrefab<SpeechBubble>("UI_Bocadillo", parent);
            sb.transform.localPosition = new Vector3(0, height, 0);
            sb.voicePitch = pitch;
            sb.syllablesPerSecond = rate;
            return sb;
        }

        private static TMP_Text BuildTrophyLabel(Transform vitrina)
        {
            var label = UiPrefab<TMP_Text>("UI_RotuloVitrina", vitrina);
            var root = label.canvas.transform;
            root.localPosition = new Vector3(0, 2.18f, 0.25f);
            root.localRotation = Quaternion.Euler(0, 180, 0);
            return label;
        }
    }
}
