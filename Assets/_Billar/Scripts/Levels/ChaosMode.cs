using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Caos» (la Gran Final): cada pocos turnos (por defecto, cada turno) se activa otra rareza al azar
    /// de su lista: paño helado, bolas congeladas, troneras lunares, pinball (si la mesa tiene topes), nitro y
    /// derrape. Cuando al jugador del turno solo le queda la bola 8, se juntan dos a la vez.
    /// </summary>
    public sealed class ChaosMode : LevelModifier
    {
        public override string DisplayName => "Caos";
        public override string Hint => "cada turno, una rareza distinta";

        public int turnsPerModifier = 1;

        private readonly List<LevelModifier> pool = new List<LevelModifier>();
        private readonly List<LevelModifier> current = new List<LevelModifier>();
        private Toast toast;
        private Scoreboard[] boards = new Scoreboard[0];
        private int turnCount;

        /// <summary>Rarezas activas ahora mismo (vacía antes del primer turno).</summary>
        public IReadOnlyList<LevelModifier> Current => current;

        /// <summary>Se avisa al cambiar de rareza (el rival lo comenta). Con dos a la vez, se avisa la primera.</summary>
        public static event System.Action<LevelModifier> Changed;

        public void Init(IEnumerable<LevelModifier> modifiers, Toast messages, Scoreboard[] scoreboards)
        {
            foreach (var m in modifiers)
            {
                if (m == null) continue;
                m.enabled = false;   // el TurnManager no las llama: las maneja el caos
                pool.Add(m);
            }
            toast = messages;
            if (scoreboards != null) boards = scoreboards;
        }

        public override void OnMatchStart(TurnManager t) => turnCount = 0;

        public override void OnMatchEnd(TurnManager t)
        {
            foreach (var m in current) m.OnMatchEnd(t);
            current.Clear();
        }

        public override IEnumerator BeforeTurn(TurnManager t, int player)
        {
            if (t.Rules.IsBreak || pool.Count == 0) yield break;
            if (turnCount++ % Mathf.Max(1, turnsPerModifier) == 0)
            {
                var previous = new List<LevelModifier>(current);
                foreach (var m in previous) m.OnMatchEnd(t);
                current.Clear();

                var targets = t.Rules.TargetBalls(player);
                bool onTheEight = targets.Count == 1 && targets[0] == 8;
                int count = onTheEight ? Mathf.Min(2, pool.Count) : 1;
                Pick(previous, count);
                foreach (var m in current) m.OnMatchStart(t);

                string names = current.Count == 2 ? current[0].DisplayName + " + " + current[1].DisplayName : current[0].DisplayName;
                string hint = current.Count == 1 && current[0].Hint != null ? ": " + current[0].Hint : "";
                if (toast != null)
                    toast.Show(onTheEight && current.Count == 2 ? "¡CAOS DOBLE para la bola 8! " + names : "¡CAOS! " + names + hint, 3.5f);
                foreach (var b in boards) if (b != null) b.SetFooterMessage("Caos: " + names);
                Changed?.Invoke(current[0]);
                yield return new WaitForSeconds(1.5f);
            }
            foreach (var m in current) yield return m.BeforeTurn(t, player);
        }

        public override IEnumerator AfterShot(TurnManager t, ShotRecord record, ShotOutcome outcome)
        {
            foreach (var m in current) yield return m.AfterShot(t, record, outcome);
        }

        /// <summary>Elige <paramref name="count"/> rarezas distintas, sin repetir las del turno anterior si se puede.</summary>
        private void Pick(List<LevelModifier> previous, int count)
        {
            var options = new List<LevelModifier>(pool);
            if (options.Count - previous.Count >= count) options.RemoveAll(previous.Contains);
            while (current.Count < count && options.Count > 0)
            {
                var m = options[Random.Range(0, options.Count)];
                options.Remove(m);
                if (current.Count > 0 && !Compatible(current[0], m)) continue;
                current.Add(m);
            }
        }

        /// <summary>Paño helado y derrape juntos convierten la mesa en una pista de patinaje sin fin.</summary>
        private static bool Compatible(LevelModifier a, LevelModifier b)
            => !((a is IcyFelt && b is DriftFelt) || (a is DriftFelt && b is IcyFelt));
    }
}
