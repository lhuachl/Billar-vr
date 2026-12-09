using System.Collections.Generic;
using System.Linq;

namespace Billar
{
    /// <summary>
    /// Reglas de un desafío: un solo jugador, sin rival. Gana al meter todas las bolas objetivo cumpliendo las
    /// condiciones; pierde con la blanca dentro, una condición incumplida, la 8 cuando no toca o sin tiros.
    /// </summary>
    public sealed class ChallengeRules : GameRules
    {
        private readonly ChallengeDefinition def;
        private readonly List<int> remaining;
        private readonly HashSet<int> onTable = new HashSet<int>();
        private bool portalUsed, zoneDone;

        public int Shots { get; private set; }
        public int Stars { get; private set; }

        public ChallengeRules(ChallengeDefinition definition)
        {
            def = definition;
            Names = new[] { "Tú", "—" };
            remaining = def.targets.ToList();
            foreach (var b in def.balls) onTable.Add(b.number);
            CurrentPlayer = 0;
            IsBreak = false;
        }

        public override bool IsOnTable(int ball) => onTable.Contains(ball);
        public override List<int> TargetBalls(int player) => def.inOrder && remaining.Count > 0 ? new List<int> { remaining[0] } : remaining.ToList();
        public override string Describe(int player) =>
            player == 0 ? $"Tiros {Shots}/{def.MaxShots} · faltan {remaining.Count}" : "Par: " + def.par;

        public override ShotOutcome Evaluate(ShotRecord r)
        {
            var o = new ShotOutcome { turnContinues = true };
            Shots++;
            if (r.portals > 0) portalUsed = true;
            if (def.needZone && r.zoneBalls.Count > 0) zoneDone = true;

            string fail = null;
            if (r.cueBallScratched) fail = "¡La blanca se ha ido!";
            else if (def.firstContact >= 0 && r.firstContact != def.firstContact)
                fail = r.firstContact < 0 ? "La blanca no ha tocado ninguna bola." : $"La blanca tenía que tocar primero la {def.firstContact}.";

            foreach (int n in r.offTable)
            {
                if (remaining.Contains(n)) { onTable.Remove(n); fail ??= $"La {n} ha salido de la mesa."; }
                else o.respot.Add(n);   // las que no cuentan vuelven a la mesa
            }
            foreach (int n in r.pocketed)
            {
                onTable.Remove(n);
                if (!remaining.Contains(n))
                {
                    if (n == 8 && !def.targets.Contains(8)) fail ??= "¡La 8 no tocaba!";
                    continue;
                }
                if (fail != null) continue;
                if (def.inOrder && remaining[0] != n) fail = $"En orden: primero la {remaining[0]}.";
                else if (def.pocket >= 0 && r.pocketOf.TryGetValue(n, out int p) && p != def.pocket) fail = $"La {n} entró en otra tronera.";
                else if (def.minCushions > 0 && r.CushionsOf(n) < def.minCushions)
                    fail = $"La {n} tenía que tocar {(def.minCushions == 1 ? "una banda" : def.minCushions + " bandas")} antes.";
                else if (def.minBumpers > 0 && r.bumperHits < def.minBumpers)
                    fail = $"Solo {r.bumperHits} {(r.bumperHits == 1 ? "tope" : "topes")}: hacían falta {def.minBumpers}.";
                else remaining.Remove(n);
            }

            if (fail == null && remaining.Count == 0)
            {
                if (def.needPortal && !portalUsed) fail = "Todo dentro... pero sin pasar por un portal.";
                else if (def.needZone && !zoneDone) fail = "Todo dentro... pero ninguna bola pasó por " + def.zoneName + ".";
            }

            if (fail != null)
            {
                Finish(1);
                o.message = fail + " Inténtalo otra vez.";
            }
            else if (remaining.Count == 0)
            {
                Stars = def.StarsFor(Shots);
                Finish(0);
                o.message = Shots == 1 ? "¡Desafío superado al primer tiro!" : $"¡Desafío superado en {Shots} tiros!";
            }
            else if (Shots >= def.MaxShots)
            {
                Finish(1);
                o.message = "Se acabaron los tiros.";
            }
            else
            {
                int left = def.MaxShots - Shots;
                o.message = (r.pocketed.Count > 0 ? "¡Bien! " : "") + $"Faltan {remaining.Count} · te {(left == 1 ? "queda 1 tiro" : "quedan " + left + " tiros")}.";
            }
            o.gameOver = GameOver;
            o.winner = Winner;
            return o;
        }

        private void Finish(int winner)
        {
            GameOver = true;
            Winner = winner;
        }
    }
}
