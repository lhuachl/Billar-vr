using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>Marcador del bar: grupo y bolas de cada jugador, turno y último mensaje.</summary>
    public sealed class Scoreboard : MonoBehaviour
    {
        public TMP_Text titleLine;
        public TMP_Text playerLine;
        public TMP_Text rivalLine;
        public TMP_Text turnLine;
        public TMP_Text messageLine;
        public TMP_Text difficultyLine;

        private static readonly Color Active = new Color32(0xE8, 0xB9, 0x2F, 255);
        private static readonly Color Idle = new Color(0.86f, 0.85f, 0.81f);

        /// <summary>Texto de la última línea (rival y dificultad, o el modo de juego).</summary>
        public string footer;

        /// <summary>Estado de la rareza activa (troneras despiertas, caos...), detrás del pie.</summary>
        private string status;

        public void SetFooterMessage(string text)
        {
            status = text;
            if (difficultyLine != null) difficultyLine.text = FooterText();
        }

        private string FooterText() => string.IsNullOrEmpty(status) ? (footer ?? "") : (string.IsNullOrEmpty(footer) ? status : footer + "  ·  " + status);

        public void SetTitle(string title)
        {
            if (titleLine != null && !string.IsNullOrEmpty(title)) titleLine.text = title;
        }

        public void Refresh(GameRules rules, string message = null)
        {
            if (rules == null) return;
            var n = rules.Names;
            bool solo = rules is FreePlayRules;
            playerLine.text = n[0].ToUpper() + " — " + rules.Describe(0);
            rivalLine.text = solo ? "" : n[1].ToUpper() + " — " + rules.Describe(1);
            playerLine.color = rules.CurrentPlayer == 0 && !rules.GameOver ? Active : Idle;
            rivalLine.color = rules.CurrentPlayer == 1 && !rules.GameOver ? Active : Idle;
            if (rules.GameOver)
                turnLine.text = rules.VersusAI ? (rules.Winner == 0 ? "¡GANASTE!" : "PERDISTE") : "¡GANA " + n[rules.Winner].ToUpper() + "!";
            else if (solo) turnLine.text = "Práctica libre";
            else turnLine.text = (rules.IsBreak ? "Saque · " : "") + rules.TurnOf(rules.CurrentPlayer);
            if (message != null) messageLine.text = message;
            if (difficultyLine != null) difficultyLine.text = FooterText();
        }
    }
}
