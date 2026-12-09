using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>Pausa (botón Menú) y pantalla de fin de partida con estrellas.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        // Pausa: 0 Reanudar · 1 Reiniciar · 2 Recolocar triángulo (solo práctica) · 3 Menú principal
        public MenuNavigator pausePanel;
        // Fin: 0 Revancha · 1 Siguiente nivel · 2 Menú principal
        public MenuNavigator gameOverPanel;
        public TMP_Text gameOverTitle;
        public TMP_Text gameOverDetail;
        public TMP_Text gameOverStars;
        public TurnManager turns;
        public float distance = 0.62f;
        /// <summary>Créditos (se ven al ganar la Gran Final).</summary>
        public CreditsRoll credits;

        public bool Paused { get; private set; }
        private Transform head;
        private LevelDefinition nextLevel;
        private bool champion;
        private System.Action nextAction;

        private void Start()
        {
            head = Camera.main != null ? Camera.main.transform : null;
            pausePanel.Bind(0, Resume);
            pausePanel.Bind(1, MatchSetup.Replay);
            pausePanel.Bind(2, () => { Resume(); turns?.ResetRack(); });
            pausePanel.Bind(3, () => SceneLoader.Load(SceneNames.MainMenu));
            gameOverPanel.Bind(0, MatchSetup.Replay);
            gameOverPanel.Bind(1, () =>
            {
                if (champion && credits != null) { gameOverPanel.gameObject.SetActive(false); credits.Show(head, () => gameOverPanel.gameObject.SetActive(true)); }
                else if (nextAction != null) nextAction();
                else if (nextLevel != null) MatchSetup.Play(nextLevel, GameMode.Campaign);
            });
            gameOverPanel.Bind(2, () => SceneLoader.Load(SceneNames.MainMenu));
            pausePanel.gameObject.SetActive(false);
            gameOverPanel.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (gameOverPanel.gameObject.activeSelf || (credits != null && credits.gameObject.activeSelf)) return;
            if (BillarInput.MenuDown)
            {
                if (Paused) Resume(); else Pause();
            }
            else if (Paused && BillarInput.ButtonBDown) Resume();
        }

        public void Pause()
        {
            Paused = true;
            Time.timeScale = 0f;
            bool practice = turns != null && turns.Practice;
            pausePanel.items[2].disabled = !practice;
            pausePanel.SetLabel(1, practice ? "Reiniciar práctica" : "Reiniciar partida");
            PlaceInFront(pausePanel.transform);
            pausePanel.gameObject.SetActive(true);
        }

        public void Resume()
        {
            Paused = false;
            Time.timeScale = 1f;
            pausePanel.gameObject.SetActive(false);
        }

        public static string StarText(int stars) => new string('★', stars) + new string('☆', 3 - stars);

        public void ShowGameOver(GameRules rules, string detail, int stars, bool improved, LevelDefinition next, bool twoPlayers)
        {
            if (Paused) Resume();
            nextLevel = next;
            nextAction = null;
            bool won = rules.Winner == 0;
            if (twoPlayers)
            {
                gameOverTitle.text = "¡GANA " + rules.Names[rules.Winner].ToUpper() + "!";
                gameOverTitle.color = new Color(1f, 0.85f, 0.3f);
                gameOverStars.text = "";
            }
            else
            {
                gameOverTitle.text = won ? "¡GANASTE!" : "PERDISTE";
                gameOverTitle.color = won ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.35f);
                gameOverStars.text = won ? StarText(stars) + (improved ? "   ¡Nueva marca!" : "") : "";
            }
            gameOverDetail.text = detail;
            // Campeón: se ha ganado el último nivel de la campaña.
            champion = won && !twoPlayers && turns != null && turns.mode == GameMode.Campaign && turns.level != null && turns.level.next == null;
            if (champion)
            {
                gameOverTitle.text = "¡CAMPEÓN!";
                gameOverDetail.text = "Has ganado el Torneo Bizarro. ¡La copa de oro es tuya!";
            }
            gameOverPanel.items[1].disabled = next == null && !(champion && credits != null);
            gameOverPanel.SetLabel(1, champion ? "Ver créditos" : next != null ? "Siguiente: " + next.title : "Siguiente nivel");
            gameOverPanel.SetLabel(0, twoPlayers ? "Otra partida" : "Revancha");
            PlaceInFront(gameOverPanel.transform);
            gameOverPanel.gameObject.SetActive(true);
        }

        /// <summary>Fin de un desafío: superado (con estrellas) o fallido, con «Reintentar» y «Siguiente».</summary>
        public void ShowChallengeOver(bool won, string detail, int stars, bool improved, System.Action next, string nextLabel)
        {
            if (Paused) Resume();
            nextLevel = null;
            champion = false;
            nextAction = next;
            gameOverTitle.text = won ? "¡DESAFÍO SUPERADO!" : "DESAFÍO FALLIDO";
            gameOverTitle.color = won ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.35f);
            gameOverStars.text = won ? StarText(stars) + (improved ? "   ¡Nueva marca!" : "") : "";
            gameOverDetail.text = detail;
            gameOverPanel.items[1].disabled = next == null;
            gameOverPanel.SetLabel(1, nextLabel);
            gameOverPanel.SetLabel(0, "Reintentar");
            PlaceInFront(gameOverPanel.transform);
            gameOverPanel.gameObject.SetActive(true);
        }

        private void PlaceInFront(Transform panel)
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            Vector3 fwd = head.forward; fwd.y = 0;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            panel.position = head.position + fwd * distance + Vector3.down * 0.05f;
            panel.rotation = Quaternion.LookRotation(fwd);
        }
    }
}
