using UnityEngine;

namespace Billar
{
    public enum Difficulty { Facil = 0, Normal = 1, Dificil = 2 }

    /// <summary>Opciones del jugador guardadas en PlayerPrefs.</summary>
    public static class GameSettings
    {
        private const string KDifficulty = "billar.difficulty";
        private const string KGuide = "billar.guide";
        private const string KVignette = "billar.vignette";
        private const string KVolume = "billar.volume";

        public static Difficulty Difficulty
        {
            get => (Difficulty)PlayerPrefs.GetInt(KDifficulty, (int)Difficulty.Normal);
            set { PlayerPrefs.SetInt(KDifficulty, (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>Línea guía de apuntado. Por defecto activada.</summary>
        public static bool ShowGuide
        {
            get => PlayerPrefs.GetInt(KGuide, 1) == 1;
            set { PlayerPrefs.SetInt(KGuide, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool ComfortVignette
        {
            get => PlayerPrefs.GetInt(KVignette, 1) == 1;
            set { PlayerPrefs.SetInt(KVignette, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Volumen general 0..1.</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat(KVolume, 0.8f);
            set { PlayerPrefs.SetFloat(KVolume, Mathf.Clamp01(value)); PlayerPrefs.Save(); AudioListener.volume = Mathf.Clamp01(value); }
        }

        public static string DifficultyName(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Facil: return "Fácil";
                case Difficulty.Dificil: return "Difícil";
                default: return "Normal";
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnBoot() { AudioListener.volume = Volume; }
    }
}
