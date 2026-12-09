using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Mecánica "rara" de un nivel. El TurnManager la llama al empezar la partida, antes de cada turno
    /// y después de evaluar cada tiro (si la partida no ha terminado).
    /// </summary>
    public abstract class LevelModifier : MonoBehaviour
    {
        /// <summary>Nombre para mostrar (partida rápida, modo caos).</summary>
        public virtual string DisplayName => GetType().Name;

        /// <summary>Qué hace, en una frase corta (el modo caos la enseña al activarla). Puede ser null.</summary>
        public virtual string Hint => null;

        public virtual void OnMatchStart(TurnManager turns) { }

        public virtual void OnMatchEnd(TurnManager turns) { }

        public virtual IEnumerator BeforeTurn(TurnManager turns, int player)
        {
            yield break;
        }

        public virtual IEnumerator AfterShot(TurnManager turns, ShotRecord record, ShotOutcome outcome)
        {
            yield break;
        }
    }
}
