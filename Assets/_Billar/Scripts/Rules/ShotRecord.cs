using System.Collections.Generic;

namespace Billar
{
    public enum BallGroup { None, Solids, Stripes }

    /// <summary>Lo que pasó en un tiro (datos puros, sin Unity).</summary>
    public sealed class ShotRecord
    {
        /// <summary>Número de la primera bola que tocó la blanca; -1 si no tocó ninguna.</summary>
        public int firstContact = -1;
        /// <summary>Alguna bola tocó banda después del primer contacto.</summary>
        public bool cushionAfterContact;
        /// <summary>Bolas de color entroneradas, en orden.</summary>
        public readonly List<int> pocketed = new List<int>();
        /// <summary>Bolas de color que saltaron fuera de la mesa.</summary>
        public readonly List<int> offTable = new List<int>();
        /// <summary>La blanca entró en tronera o salió de la mesa.</summary>
        public bool cueBallScratched;
        /// <summary>Tronera en la que entró cada bola (número → índice de tronera).</summary>
        public readonly Dictionary<int, int> pocketOf = new Dictionary<int, int>();
        /// <summary>Bandas (u obstáculos) que tocó cada bola después del primer contacto.</summary>
        public readonly Dictionary<int, int> cushionsOf = new Dictionary<int, int>();
        /// <summary>Topes de pinball tocados y portales usados en el tiro (rarezas).</summary>
        public int bumperHits, portals;
        /// <summary>Bolas que pasaron por la zona del desafío (p. ej. el túnel del molino).</summary>
        public readonly HashSet<int> zoneBalls = new HashSet<int>();

        public int CushionsOf(int ball) => cushionsOf.TryGetValue(ball, out int n) ? n : 0;
    }

    public sealed class ShotOutcome
    {
        public bool foul;
        public string foulReason;
        public bool turnContinues;
        public bool gameOver;
        public int winner = -1;
        public bool ballInHand;
        public bool groupsAssigned;
        /// <summary>Bolas que hay que volver a colocar en la mesa (saltadas, o la 8 en el saque).</summary>
        public readonly List<int> respot = new List<int>();
        public string message;
    }
}
