using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Menú principal (prefab UI_MenuPrincipal): las 7 cartas de lotería de la campaña (todas abiertas) y debajo
    /// Partida rápida, Desafíos, Práctica libre, Opciones y Salir. Aquí solo se rellenan los textos y las acciones.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        public GameAssets assets;
        public MenuNavigator mainPanel;      // 7 cartas · Partida rápida · Desafíos · Práctica · Opciones · Salir
        public LoteriaCard[] cards;          // las cartas de la campaña (elementos 0..6 de mainPanel)
        public MenuNavigator quickPanel;     // Escenario · Mesa · Rareza · Rival · Dificultad · ¡Jugar! · Volver
        public MenuNavigator tablePanel;     // 5 mesas + Volver (práctica)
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
            null, ModifierKind.Armadillo, ModifierKind.Pinball, ModifierKind.IcyFelt, ModifierKind.FrozenBalls, ModifierKind.MoonPockets,
            ModifierKind.Nitro, ModifierKind.Drift, ModifierKind.RcCars, ModifierKind.Chaos,
        };

        private void Start()
        {
            all = new[] { mainPanel, quickPanel, tablePanel, challengesPanel, optionsPanel };

            int n = cards.Length;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                mainPanel.Bind(i, () => PlayLevel(idx));
            }
            mainPanel.Bind(n, () => { RefreshQuick(); Open(quickPanel); });
            mainPanel.Bind(n + 1, () => { RefreshChallenges(); Open(challengesPanel); });
            mainPanel.Bind(n + 2, () => OpenTables(GameMode.Practice));
            mainPanel.Bind(n + 3, () => Open(optionsPanel));
            mainPanel.Bind(n + 4, SceneLoader.Quit);
            RefreshCampaign();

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

            // Desafíos: 5 por página · fila de página (izquierda/derecha) · Volver.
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
            subtitle.text = d.campaignCompleted ? "¡Campeón del Torneo Bizarro! · " + d.TotalStars() + " " + UiGlyphs.Star
                : d.TotalStars() > 0 ? "El Torneo Bizarro · " + d.TotalStars() + " " + UiGlyphs.Star : "Siete cartas, siete mesas raras. Elige una.";
        }

        // ------------------------------------------------------------------ Campaña

        /// <summary>Todos los niveles están abiertos desde el principio; el progreso solo guarda las estrellas.</summary>
        private void RefreshCampaign()
        {
            var save = SaveSystem.Data;
            for (int i = 0; i < cards.Length; i++)
            {
                bool has = i < assets.campaign.Length;
                mainPanel.items[i].disabled = !has;
                if (!has) continue;
                var lv = assets.campaign[i];
                cards[i].Set(lv.number, lv.title, save.StarsOf(save.levels, lv.id));
            }
            mainPanel.Paint();
        }

        /// <summary>La carta se da la vuelta y luego se carga el nivel.</summary>
        private void PlayLevel(int idx)
        {
            if (idx >= assets.campaign.Length) return;
            mainPanel.Commit();
            cards[idx].FlipThen(() => MatchSetup.Play(assets.campaign[idx], GameMode.Campaign));
        }

        // ------------------------------------------------------------------ Práctica

        private void OpenTables(GameMode mode)
        {
            tableMode = mode;
            for (int i = 0; i < tablePanel.items.Count - 1; i++)
                tablePanel.SetLabel(i, i < assets.tables.Length ? assets.tables[i].displayName : "");
            Open(tablePanel);
        }

        private void PlayTable(int idx)
        {
            if (idx >= assets.tables.Length) return;
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.id = "practica";
            lv.title = "Práctica libre";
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
            quickPanel.SetLabel(0, UiGlyphs.Choice("Escenario:", ModifierInfo.VenueName(QuickVenues[qVenue])));
            quickPanel.SetLabel(1, UiGlyphs.Choice("Mesa:", assets.tables.Length > 0 ? assets.tables[qTable].displayName : "—"));
            quickPanel.SetLabel(2, UiGlyphs.Choice("Rareza:", m == null ? "Ninguna" : ModifierInfo.Name(m.Value)));
            quickPanel.SetLabel(3, UiGlyphs.Choice("Rival:", assets.rivals.Length > 0 ? assets.rivals[qRival].displayName : "—"));
            quickPanel.SetLabel(4, UiGlyphs.Choice("Dificultad:", GameSettings.DifficultyName(GameSettings.Difficulty)));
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

        private const int ChallengeRows = 5;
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
                // En la última página sobran filas: se ocultan en vez de dejar una fila en blanco con la placa vacía.
                var lift = challengesPanel.items[i].lift;
                if (lift != null && lift.parent != null) lift.parent.gameObject.SetActive(has);
                challengesPanel.SetNumber(i, has ? (idx + 1).ToString() : "");
                if (!has) { challengesPanel.SetLabel(i, ""); continue; }
                var c = assets.challenges[idx];
                challengesPanel.SetLabel(i, $"{c.title}   {UiGlyphs.Stars(save.StarsOf(save.challenges, c.id))}");
            }
            challengesPanel.SetLabel(ChallengeRows, UiGlyphs.Choice("Página", $"{cPage + 1}/{Pages}") + $"   {total}/{assets.challenges.Length * 3} {UiGlyphs.Star}");
            challengesPanel.Paint();
        }

        // ------------------------------------------------------------------ Opciones

        private void RefreshOptions()
        {
            optionsPanel.SetLabel(0, UiGlyphs.Choice("Dificultad (partida rápida):", GameSettings.DifficultyName(GameSettings.Difficulty)));
            optionsPanel.SetLabel(1, UiGlyphs.Choice("Línea guía:", GameSettings.ShowGuide ? "Sí" : "No"));
            optionsPanel.SetLabel(2, UiGlyphs.Choice("Viñeta de confort:", GameSettings.ComfortVignette ? "Sí" : "No"));
            optionsPanel.SetLabel(3, UiGlyphs.Choice("Volumen:", Mathf.RoundToInt(GameSettings.Volume * 100) + "%"));
        }
    }
}
