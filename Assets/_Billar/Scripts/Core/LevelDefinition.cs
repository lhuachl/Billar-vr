using UnityEngine;

namespace Billar
{
    /// <summary>Escenario: qué escena se carga y con qué iluminación.</summary>
    public enum Venue { Bar, BarNoche, BarArtico, BarAurora, BarFinal }

    public enum GameMode { Campaign, Quick, TwoPlayers, Practice, Challenge }

    /// <summary>Rarezas que se pueden activar en un nivel (y en partida rápida).</summary>
    public enum ModifierKind { Armadillo, Pinball, IcyFelt, FrozenBalls, MoonPockets, Chaos }

    /// <summary>
    /// Un nivel: escenario, mesa, rarezas, rival y textos. Los 7 niveles de la campaña son assets en
    /// Assets/_Billar/Data/Niveles; la partida rápida crea uno al vuelo.
    /// </summary>
    [CreateAssetMenu(menuName = "Billar/Nivel", fileName = "Nivel")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public string id = "nivel";
        public int number;
        public string title = "Nivel";
        [Tooltip("Título de la pizarra del bar")]
        public string boardTitle = "BOLA 8";
        [TextArea] public string description;
        [TextArea] public string welcome = "¡A jugar! Te toca sacar.";

        public Venue venue = Venue.Bar;
        public TableDefinition table;
        public ModifierKind[] modifiers = new ModifierKind[0];
        public RivalProfile rival;
        public Difficulty difficulty = Difficulty.Normal;
        [Tooltip("Usar la dificultad de las opciones en lugar de la del nivel")]
        public bool useOptionsDifficulty;

        [Header("Campaña")]
        public string trophyName;
        public LevelDefinition next;

        public static string SceneFor(Venue v) => v == Venue.BarArtico || v == Venue.BarAurora ? SceneNames.VenueArctic : SceneNames.VenueBar;

        public bool Has(ModifierKind k) => System.Array.IndexOf(modifiers, k) >= 0;
    }
}
