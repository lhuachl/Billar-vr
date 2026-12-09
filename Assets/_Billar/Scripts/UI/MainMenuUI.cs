using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Menú principal: Campaña, Partida rápida, Desafíos, Práctica, 2 jugadores, Opciones y Salir.
    /// Los paneles los crea el builder; aquí se rellenan los textos (estrellas, candados...) y las acciones.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        public GameAssets assets;
        public MenuNavigator mainPanel;      // Campaña · Partida rápida · Desafíos · Práctica · 2 jugadores · Opciones · Salir
        public MenuNavigator campaignPanel;  // 7 niveles + Volver
        public MenuNavigator quickPanel;     // Escenario · Mesa · Rareza · Rival · Dificultad · ¡Jugar! · Volver
        public MenuNavigator tablePanel;     // 4 mesas + Volver (práctica y 2 jugadores)
        public MenuNavigator challengesPanel;// desafíos + Volver
        public MenuNavigator optionsPanel;   // Dificultad · Línea guía · Viñeta · Volumen · Volver
        public TMPro.TMP_Text subtitle;

        private MenuNavigator[] all;
        private GameMode tableMode;

        // Partida rápida
        private static readonly Venue[] QuickVenues = { Venue.Bar, Venue.BarNoche, Venue.BarArtico, Venue.BarAurora };
        private int qVenue, qTable, qModifier, qRival;

        private readonly List<ModifierKind?> quickMods = new List<ModifierKind?>
        {
            null, ModifierKind.Armadillo, ModifierKind.Pinball, ModifierKind.IcyFelt, ModifierKind.FrozenBalls, ModifierKind.MoonPockets, ModifierKind.Chaos,
        };

        private void Start()
        {
            all = new[] { mainPanel, campaignPanel, quickPanel, tablePanel, challengesPanel, optionsPanel };

            mainPanel.Bind(0, () => { RefreshCampaign(); Open(campaignPanel); });
            mainPanel.Bind(1, () => { RefreshQuick(); Open(quickPanel); });
            mainPanel.Bind(2, () => { RefreshChallenges(); Open(challengesPanel); });
            mainPanel.Bind(3, () => OpenTables(GameMode.Practice));
            mainPanel.Bind(4, () => OpenTables(GameMode.TwoPlayers));
            mainPanel.Bind(5, () => Open(optionsPanel));
            mainPanel.Bind(6, SceneLoader.Quit);

            for (int i = 0; i < campaignPanel.items.Count - 1; i++)
            {
                int idx = i;
                campaignPanel.Bind(i, () => { if (idx < assets.campaign.Length) MatchSetup.Play(assets.campaign[idx], GameMode.Campaign); });
            }
            campaignPanel.Bind(campaignPanel.items.Count - 1, () => Open(mainPanel));

            for (int i = 0; i < tablePanel.items.Count - 1; i++)
            {
                int idx = i;
                tablePanel.Bind(i, () => PlayTable(idx));
            }
            tablePanel.Bind(tablePanel.items.Count - 1, () => Open(mainPanel));

            quickPanel.Bind(0, null, d => { qVenue = Wrap(qVenue + d, QuickVenues.Length); RefreshQuick(); });
            quickPanel.Bind(1, null, d => { qTable = Wrap(qTable + d, assets.tables.Length); FixModifier(1); RefreshQuick(); });
            quickPanel.Bind(2, null, d => { qModifier = Wrap(qModifier + d, quickMods.Count); FixModifier(d >= 0 ? 1 : -1); RefreshQuick(); });
            quickPanel.Bind(3, null, d => { qRival = Wrap(qRival + d, Mathf.Max(1, assets.rivals.Length)); RefreshQuick(); });
            quickPanel.Bind(4, null, d => { GameSettings.Difficulty = (Difficulty)Wrap((int)GameSettings.Difficulty + d, 3); RefreshQuick(); RefreshOptions(); });
            quickPanel.Bind(5, PlayQuick);
            quickPanel.Bind(6, () => Open(mainPanel));

            // Desafíos: 7 por página · fila de página (‹ ›) · Volver.
            for (int i = 0; i < ChallengeRows; i++)
            {
                int row = i;
                challengesPanel.Bind(i, () => { int idx = cPage * ChallengeRows + row; if (idx < assets.challenges.Length) MatchSetup.PlayChallenge(assets.challenges, idx); });
            }
            challengesPanel.Bind(ChallengeRows, () => ChangePage(1), ChangePage);
            challengesPanel.Bind(challengesPanel.items.Count - 1, () => Open(mainPanel));

            optionsPanel.Bind(0, null, d => { GameSettings.Difficulty = (Difficulty)Wrap((int)GameSettings.Difficulty + d, 3); RefreshOptions(); });
            optionsPanel.Bind(1, null, d => { GameSettings.ShowGuide = !GameSettings.ShowGuide; RefreshOptions(); });
            optionsPanel.Bind(2, null, d => { GameSettings.ComfortVignette = !GameSettings.ComfortVignette; RefreshOptions(); });
            optionsPanel.Bind(3, null, d => { GameSettings.Volume = Mathf.Round((GameSettings.Volume + d * 0.1f) * 10f) / 10f; RefreshOptions(); });
            optionsPanel.Bind(4, () => Open(mainPanel));

            JukeboxMusic.Request(JukeboxMusic.Style.Lounge);
            RefreshOptions();
            RefreshSubtitle();
            Open(mainPanel);
        }

        private void Update()
        {
            if (BillarInput.ButtonBDown && !mainPanel.gameObject.activeSelf) Open(mainPanel);
        }

        private static int Wrap(int v, int n) => n <= 0 ? 0 : ((v % n) + n) % n;

        private void Open(MenuNavigator panel)
        {
            foreach (var p in all) if (p != null) p.gameObject.SetActive(p == panel);
        }

        private void RefreshSubtitle()
        {
            if (subtitle == null) return;
            var d = SaveSystem.Data;
            subtitle.text = d.campaignCompleted ? "¡Campeón del Torneo Bizarro! · " + d.TotalStars() + " ★"
                : d.TotalStars() > 0 ? "El Torneo Bizarro · " + d.TotalStars() + " ★" : "Billar VR con mecánicas raras";
        }

        // ------------------------------------------------------------------ Campaña

        private void RefreshCampaign()
        {
            var save = SaveSystem.Data;
            for (int i = 0; i < campaignPanel.items.Count - 1; i++)
            {
                if (i >= assets.campaign.Length) { campaignPanel.items[i].disabled = true; campaignPanel.SetLabel(i, "—"); continue; }
                var lv = assets.campaign[i];
                bool unlocked = lv.number <= save.unlockedLevel;
                int stars = save.StarsOf(save.levels, lv.id);
                campaignPanel.items[i].disabled = !unlocked;
                campaignPanel.SetLabel(i, unlocked ? $"{lv.number} · {lv.title}   {PauseMenu.StarText(stars)}" : $"{lv.number} · ??? (gana el anterior)");
            }
            campaignPanel.Paint();
        }

        // ------------------------------------------------------------------ Práctica y 2 jugadores

        private void OpenTables(GameMode mode)
        {
            tableMode = mode;
            for (int i = 0; i < tablePanel.items.Count - 1; i++)
                tablePanel.SetLabel(i, i < assets.tables.Length ? (mode == GameMode.Practice ? "Practicar: " : "2 jugadores: ") + assets.tables[i].displayName : "—");
            Open(tablePanel);
        }

        private void PlayTable(int idx)
        {
            if (idx >= assets.tables.Length) return;
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.id = tableMode == GameMode.Practice ? "practica" : "dosjugadores";
            lv.title = tableMode == GameMode.Practice ? "Práctica libre" : "2 jugadores";
            lv.table = assets.tables[idx];
            lv.venue = Venue.Bar;
            MatchSetup.Play(lv, tableMode);
        }

        // ------------------------------------------------------------------ Partida rápida

        private void FixModifier(int dir)
        {
            // Saltar rarezas que no encajan con la mesa elegida (p. ej. Pinball sin topes).
            for (int i = 0; i < quickMods.Count; i++)
            {
                var m = quickMods[qModifier];
                if (m == null || ModifierInfo.CompatibleWith(m.Value, assets.tables[qTable])) return;
                qModifier = Wrap(qModifier + (dir == 0 ? 1 : dir), quickMods.Count);
            }
        }

        private void RefreshQuick()
        {
            var m = quickMods[qModifier];
            quickPanel.SetLabel(0, "Escenario:  ‹ " + ModifierInfo.VenueName(QuickVenues[qVenue]) + " ›");
            quickPanel.SetLabel(1, "Mesa:  ‹ " + (assets.tables.Length > 0 ? assets.tables[qTable].displayName : "—") + " ›");
            quickPanel.SetLabel(2, "Rareza:  ‹ " + (m == null ? "Ninguna" : ModifierInfo.Name(m.Value)) + " ›");
            quickPanel.SetLabel(3, "Rival:  ‹ " + (assets.rivals.Length > 0 ? assets.rivals[qRival].displayName : "—") + " ›");
            quickPanel.SetLabel(4, "Dificultad:  ‹ " + GameSettings.DifficultyName(GameSettings.Difficulty) + " ›");
        }

        private void PlayQuick()
        {
            var m = quickMods[qModifier];
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.id = "rapida";
            lv.title = "Partida rápida";
            lv.boardTitle = "PARTIDA RÁPIDA";
            lv.venue = QuickVenues[qVenue];
            lv.table = assets.tables[qTable];
            lv.modifiers = m == null ? new ModifierKind[0] : new[] { m.Value };
            lv.rival = assets.rivals.Length > 0 ? assets.rivals[qRival] : null;
            lv.difficulty = GameSettings.Difficulty;
            lv.welcome = "Partida rápida" + (m == null ? "" : " con " + ModifierInfo.Name(m.Value).ToLower()) + ". Te toca sacar.";
            MatchSetup.Play(lv, GameMode.Quick);
        }

        // ------------------------------------------------------------------ Desafíos

        private const int ChallengeRows = 7;
        private int cPage;
        private int Pages => Mathf.Max(1, (assets.challenges.Length + ChallengeRows - 1) / ChallengeRows);

        private void ChangePage(int d)
        {
            cPage = Wrap(cPage + d, Pages);
            RefreshChallenges();
        }

        private void RefreshChallenges()
        {
            var save = SaveSystem.Data;
            int total = 0;
            foreach (var c in assets.challenges) total += save.StarsOf(save.challenges, c.id);
            for (int i = 0; i < ChallengeRows; i++)
            {
                int idx = cPage * ChallengeRows + i;
                bool has = idx < assets.challenges.Length;
                challengesPanel.items[i].disabled = !has;
                if (!has) { challengesPanel.SetLabel(i, ""); continue; }
                var c = assets.challenges[idx];
                challengesPanel.SetLabel(i, $"{idx + 1} · {c.title}   {PauseMenu.StarText(save.StarsOf(save.challenges, c.id))}");
            }
            challengesPanel.SetLabel(ChallengeRows, $"‹ Página {cPage + 1}/{Pages} ›   {total}/{assets.challenges.Length * 3} ★");
            challengesPanel.Paint();
        }

        // ------------------------------------------------------------------ Opciones

        private void RefreshOptions()
        {
            optionsPanel.SetLabel(0, "Dificultad (partida rápida):  ‹ " + GameSettings.DifficultyName(GameSettings.Difficulty) + " ›");
            optionsPanel.SetLabel(1, "Línea guía:  " + (GameSettings.ShowGuide ? "Sí" : "No"));
            optionsPanel.SetLabel(2, "Viñeta de confort:  " + (GameSettings.ComfortVignette ? "Sí" : "No"));
            optionsPanel.SetLabel(3, "Volumen:  ‹ " + Mathf.RoundToInt(GameSettings.Volume * 100) + "% ›");
        }
    }
}
