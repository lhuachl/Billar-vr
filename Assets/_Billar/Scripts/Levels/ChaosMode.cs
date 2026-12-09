using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Caos» (la Gran Final): cada pocos turnos se activa otra rareza al azar
    /// (paño helado, bolas congeladas, troneras lunares o pinball si la mesa tiene topes).
    /// </summary>
    public sealed class ChaosMode : LevelModifier
    {
        public override string DisplayName => "Caos";

        public int turnsPerModifier = 2;

        private readonly List<LevelModifier> pool = new List<LevelModifier>();
        private LevelModifier current;
        private Toast toast;
        private Scoreboard[] boards = new Scoreboard[0];
        private int turnCount;
        private TurnManager turns;

        /// <summary>Rareza activa ahora mismo (null antes del primer turno).</summary>
        public LevelModifier Current => current;

        /// <summary>Se avisa al cambiar de rareza (el rival lo comenta).</summary>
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

        public override void OnMatchStart(TurnManager t)
        {
            turns = t;
            turnCount = 0;
        }

        public override void OnMatchEnd(TurnManager t)
        {
            if (current != null) current.OnMatchEnd(t);
            current = null;
        }

        public override IEnumerator BeforeTurn(TurnManager t, int player)
        {
            if (t.Rules.IsBreak || pool.Count == 0) yield break;
            if (turnCount++ % Mathf.Max(1, turnsPerModifier) == 0)
            {
                var previous = current;
                if (previous != null) previous.OnMatchEnd(t);
                var options = new List<LevelModifier>(pool);
                if (options.Count > 1 && previous != null) options.Remove(previous);
                current = options[Random.Range(0, options.Count)];
                current.OnMatchStart(t);
                if (toast != null) toast.Show("¡CAOS! Nueva rareza: " + current.DisplayName, 3f);
                foreach (var b in boards) if (b != null) b.SetFooterMessage("Caos: " + current.DisplayName);
                Changed?.Invoke(current);
                yield return new WaitForSeconds(1.5f);
            }
            if (current != null) yield return current.BeforeTurn(t, player);
        }

        public override IEnumerator AfterShot(TurnManager t, ShotRecord record, ShotOutcome outcome)
        {
            if (current != null) yield return current.AfterShot(t, record, outcome);
        }
    }
}
