using UnityEngine;

namespace Billar
{
    /// <summary>La partida que se va a jugar: la elige el menú y la lee el MatchBootstrap del escenario.</summary>
    public static class MatchSetup
    {
        public static LevelDefinition Level;
        public static GameMode Mode = GameMode.Campaign;
        /// <summary>Índice del desafío (modo Desafíos) dentro de <see cref="Challenges"/>.</summary>
        public static int Challenge = -1;
        public static ChallengeDefinition[] Challenges;

        public static ChallengeDefinition CurrentChallenge =>
            Mode == GameMode.Challenge && Challenges != null && Challenge >= 0 && Challenge < Challenges.Length ? Challenges[Challenge] : null;

        public static void Play(LevelDefinition level, GameMode mode, int challenge = -1)
        {
            Level = level;
            Mode = mode;
            Challenge = challenge;
            SceneLoader.Load(LevelDefinition.SceneFor(level.venue));
        }

        /// <summary>Monta un nivel al vuelo con la mesa, el escenario y las rarezas del desafío.</summary>
        public static void PlayChallenge(ChallengeDefinition[] list, int index)
        {
            Challenges = list;
            var c = list[index];
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.id = "desafio_" + c.id;
            lv.title = c.title;
            lv.boardTitle = "DESAFÍO " + (index + 1);
            lv.venue = c.venue;
            lv.table = c.table;
            lv.modifiers = c.modifiers;
            lv.welcome = "<color=#FFD27A>" + c.title + "</color>\n" + c.description +
                         "\n<size=80%>" + UiGlyphs.Stars(3) + " en " + (c.par == 1 ? "1 tiro" : c.par + " tiros") + " · máximo " + c.MaxShots + "</size>";
            Play(lv, GameMode.Challenge, index);
        }

        public static void Replay()
        {
            if (Level != null) SceneLoader.Load(LevelDefinition.SceneFor(Level.venue));
            else SceneLoader.Reload();
        }
    }
}
