using System.Collections.Generic;
using System.Linq;

namespace Billar
{
    /// <summary>
    /// Práctica libre: sin rival, sin faltas ni grupos. Siempre tira el jugador 0; si la blanca entra, bola en mano.
    /// </summary>
    public sealed class FreePlayRules : GameRules
    {
        private readonly HashSet<int> onTable = new HashSet<int>();

        public FreePlayRules()
        {
            Reset();
        }

        public void Reset()
        {
            onTable.Clear();
            for (int i = 1; i <= 15; i++) onTable.Add(i);
            CurrentPlayer = 0;
            IsBreak = true;
        }

        public int Remaining => onTable.Count;
        public override bool IsOnTable(int ball) => onTable.Contains(ball);
        public override List<int> TargetBalls(int player) => onTable.ToList();
        public override string Describe(int player) => player == 0 ? "Práctica · quedan " + onTable.Count : "—";

        public override ShotOutcome Evaluate(ShotRecord r)
        {
            var o = new ShotOutcome();
            foreach (int n in r.pocketed) onTable.Remove(n);
            o.respot.AddRange(r.offTable);
            IsBreak = false;
            o.turnContinues = true;
            o.ballInHand = r.cueBallScratched;
            if (onTable.Count == 0) o.message = "¡Mesa limpia! En la pausa puedes recolocar el triángulo para seguir.";
            else if (r.pocketed.Count > 0) o.message = r.pocketed.Count == 1 ? "¡Dentro!" : "¡Dentro " + r.pocketed.Count + "!";
            else if (r.cueBallScratched) o.message = "La blanca se fue: colócala donde quieras.";
            else o.message = "Quedan " + onTable.Count + " bolas.";
            return o;
        }
    }
}
