using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Billar
{
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string VenueBar = "Escenario_Bar";
        public const string VenueArctic = "Escenario_Artico";
    }

    /// <summary>Cambia de escena con fundido a negro (OVRScreenFade si existe en la cámara).</summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        private static SceneLoader runner;
        private static bool loading;

        public static void Load(string sceneName)
        {
            if (loading) return;
            if (runner == null)
            {
                var go = new GameObject("[SceneLoader]");
                DontDestroyOnLoad(go);
                runner = go.AddComponent<SceneLoader>();
            }
            runner.StartCoroutine(runner.LoadRoutine(sceneName));
        }

        public static void Reload() => Load(SceneManager.GetActiveScene().name);

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            loading = true;
            Time.timeScale = 1f;
            var fade = OVRScreenFade.instance;
            if (fade != null)
            {
                fade.FadeOut();
                yield return new WaitForSecondsRealtime(fade.fadeTime);
            }
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            loading = false;
        }
    }
}
