using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Monta la partida en un escenario según <see cref="MatchSetup"/> (o el nivel por defecto si se abre la escena
    /// directamente): mesa, rival, rarezas, iluminación, textos y modo. Se ejecuta antes que el resto de scripts.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class MatchBootstrap : MonoBehaviour
    {
        public GameAssets assets;
        public LevelDefinition defaultLevel;

        [Header("Escena")]
        public Transform tableAnchor;
        public Transform rivalAnchor;
        public Transform modifiersRoot;
        public BallSet balls;
        public TableViewRig view;
        public AIOpponent ai;
        public TurnManager turns;
        public Scoreboard[] boards = new Scoreboard[0];
        public PauseMenu pause;
        public VenueLighting lighting;

        public LevelDefinition Level { get; private set; }
        public GameMode Mode { get; private set; }
        public TableGeometry Table { get; private set; }
        public GameObject Rival { get; private set; }

        private void Awake()
        {
            Level = MatchSetup.Level != null ? MatchSetup.Level : defaultLevel;
            Mode = MatchSetup.Level != null ? MatchSetup.Mode : GameMode.Campaign;
            var challenge = MatchSetup.CurrentChallenge;
            if (Mode == GameMode.Challenge && challenge == null) Mode = GameMode.Practice;

            // --- Mesa ---
            var def = Level.table != null ? Level.table : assets.tables[0];
            var tableGo = Instantiate(def.prefab, tableAnchor.position, tableAnchor.rotation);
            tableGo.name = def.name;
            Table = tableGo.GetComponent<TableGeometry>();
            balls.SetTable(Table);
            view.table = Table;

            // --- Rival ---
            Transform figure = null;
            bool hasRival = Mode != GameMode.TwoPlayers && Mode != GameMode.Practice && Mode != GameMode.Challenge;
            if (hasRival && Level.rival != null && Level.rival.prefab != null)
            {
                Rival = Instantiate(Level.rival.prefab, rivalAnchor.position, rivalAnchor.rotation);
                Rival.name = Level.rival.displayName;
                figure = Rival.transform;
                var controller = Rival.GetComponent<RivalController>();
                if (controller != null) controller.Setup(Level.rival, turns);
            }
            ai.Setup(Table, figure);
            ai.difficultyOverride = Level.useOptionsDifficulty ? (Difficulty?)null : Level.difficulty;
            ai.rifleCue = hasRival && Level.rival != null && Level.rival.rifleCue;

            // --- Rarezas ---
            var mods = new List<LevelModifier>();
            if (Mode != GameMode.Practice || Level.modifiers.Length > 0)
                foreach (var k in Level.modifiers)
                {
                    var m = CreateModifier(k);
                    if (m != null) mods.Add(m);
                }

            // Gran Final: la escena del deportivo va antes que cualquier otra rareza.
            if (Level.venue == Venue.BarFinal)
            {
                var entrance = FindAnyObjectByType<KanjoEntrance>(FindObjectsInactive.Include);
                if (entrance != null) { entrance.Init(Rival); mods.Insert(0, entrance); }
            }
            turns.modifiers = mods.ToArray();
            turns.mode = Mode;
            turns.level = Level;
            turns.challenge = challenge;
            if (challenge != null && challenge.pocket >= 0 && challenge.pocket < Table.definition.pockets.Length)
                PocketMarker.Create(Table.PocketWorld(challenge.pocket), assets.markerMaterial, Table.transform);
            turns.welcomeMessage = Welcome();
            if (pause != null) pause.turns = turns;

            // --- Escenario y textos ---
            if (lighting != null) lighting.Apply(Level.venue);
            JukeboxMusic.Request(JukeboxMusic.For(Level.venue));
            turns.confettiMaterial = assets.markerMaterial;
            foreach (var b in boards)
            {
                if (b == null) continue;
                b.SetTitle(Mode == GameMode.Practice ? "PRÁCTICA" : Mode == GameMode.TwoPlayers ? "2 JUGADORES" : Level.boardTitle);
                b.footer = Footer();
            }
        }

        private string Welcome()
        {
            switch (Mode)
            {
                case GameMode.Practice: return "Práctica libre en la mesa " + Table.definition.displayName.ToLower() + ". Pausa → Recolocar triángulo cuando quieras.";
                case GameMode.TwoPlayers: return "Partida a 2 jugadores: saca el Jugador 1. Pasaos el casco en cada turno.";
                default:
                    // Tarjeta del rival: nombre y lema debajo del saludo del nivel.
                    if (Level.rival != null && !string.IsNullOrEmpty(Level.rival.tagline))
                        return Level.welcome + "\n<size=80%><color=#FFD27A>" + Level.rival.displayName + "</color> · " + Level.rival.tagline + "</size>";
                    return Level.welcome;
            }
        }

        private string Footer()
        {
            switch (Mode)
            {
                case GameMode.Practice: return "Práctica libre";
                case GameMode.TwoPlayers: return "2 jugadores · mesa " + Table.definition.displayName.ToLower();
                case GameMode.Challenge: return "Desafío " + (MatchSetup.Challenge + 1) + " de " + MatchSetup.Challenges.Length + " · mesa " + Table.definition.displayName.ToLower();
                case GameMode.Quick: return "Partida rápida" + (Level.rival != null ? " · " + Level.rival.displayName : "");
                default:
                    var diff = Level.useOptionsDifficulty ? GameSettings.Difficulty : Level.difficulty;
                    return "Nivel " + Level.number + (Level.rival != null ? " · Rival: " + Level.rival.displayName : "") + " (" + GameSettings.DifficultyName(diff) + ")";
            }
        }

        private LevelModifier CreateModifier(ModifierKind kind)
        {
            var host = new GameObject("Rareza_" + kind);
            host.transform.SetParent(modifiersRoot != null ? modifiersRoot : transform, false);
            switch (kind)
            {
                case ModifierKind.Armadillo:
                    return ArmadilloCueBall.Install(host, balls, assets.armadilloWalker, assets.armadilloBall);
                default:
                    var m = ModifierFactory.Create(kind, host, this);
                    if (m == null)
                    {
                        Debug.LogWarning("[Billar] Rareza aún no disponible: " + kind);
                        Destroy(host);
                    }
                    return m;
            }
        }
    }

    /// <summary>
    /// Crea las rarezas que no necesitan prefabs propios. Las implementaciones viven en Scripts/Levels.
    /// </summary>
    public static partial class ModifierFactory
    {
        public static LevelModifier Create(ModifierKind kind, GameObject host, MatchBootstrap match)
        {
            LevelModifier result = null;
            CreateImpl(kind, host, match, ref result);
            return result;
        }

        static partial void CreateImpl(ModifierKind kind, GameObject host, MatchBootstrap match, ref LevelModifier result);
    }
}
