using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>Copia el contenido de un marcador a otros (uno en cada pared del bar).</summary>
    public sealed class ScoreboardMirror : MonoBehaviour
    {
        public Scoreboard source;
        public Scoreboard[] copies;

        private void LateUpdate()
        {
            if (source == null) return;
            foreach (var c in copies)
            {
                if (c == null) continue;
                Copy(source.titleLine, c.titleLine);
                Copy(source.playerLine, c.playerLine);
                Copy(source.rivalLine, c.rivalLine);
                Copy(source.turnLine, c.turnLine);
                Copy(source.messageLine, c.messageLine);
                Copy(source.difficultyLine, c.difficultyLine);
            }
        }

        private static void Copy(TMP_Text from, TMP_Text to)
        {
            if (from == null || to == null) return;
            if (to.text != from.text) to.text = from.text;
            if (to.color != from.color) to.color = from.color;
        }
    }
}
