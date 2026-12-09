using System.Collections.Generic;

namespace Billar
{
    /// <summary>
    /// Reglas de un modo de juego. Los niveles raros pueden heredar de aquí o de EightBallRules.
    /// Jugador 0 = humano, jugador 1 = IA.
    /// </summary>
    public abstract class GameRules
    {
        /// <summary>Nombres de los jugadores: {"Tú", "Rival"} contra la IA o {"Jugador 1", "Jugador 2"}.</summary>
        public string[] Names { get; protected set; } = { "Tú", "Rival" };

        /// <summary>¿Partida contra la IA? (cambia la forma de escribir los mensajes)</summary>
        public bool VersusAI => Names[0] == "Tú";

        /// <summary>"ti" / "el rival" / "Jugador 2", para frases como "bola en mano para ...".</summary>
        public string Para(int p) => VersusAI ? (p == 0 ? "ti" : "el rival") : Names[p];

        /// <summary>"Tu turno" / "Turno del rival" / "Turno de Jugador 2".</summary>
        public string TurnOf(int p) => VersusAI ? (p == 0 ? "Tu turno" : "Turno del rival") : "Turno de " + Names[p];

        public int CurrentPlayer { get; protected set; }
        public bool IsBreak { get; protected set; } = true;
        public bool GameOver { get; protected set; }
        public int Winner { get; protected set; } = -1;

        /// <summary>Evalúa el tiro del jugador actual y avanza el estado (turno, grupos, fin de partida).</summary>
        public abstract ShotOutcome Evaluate(ShotRecord record);

        /// <summary>Bolas a las que puede apuntar el jugador (para la IA y el marcador).</summary>
        public abstract List<int> TargetBalls(int player);

        /// <summary>Texto corto del estado del jugador para el marcador.</summary>
        public abstract string Describe(int player);

        public abstract bool IsOnTable(int ball);
    }
}
