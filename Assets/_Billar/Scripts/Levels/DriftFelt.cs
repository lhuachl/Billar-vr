using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Derrape»: el paño tiene «peralte» y las bolas en movimiento tuercen hacia un lado (fuerza lateral,
    /// perpendicular a su velocidad). El lado se sortea al activarse y se anuncia.
    /// </summary>
    public sealed class DriftFelt : LevelModifier
    {
        public override string DisplayName => "Derrape";
        public override string Hint => "las bolas tuercen " + (side < 0 ? "a la izquierda" : "a la derecha");

        [Tooltip("Aceleración lateral (m/s²)")]
        public float lateral = 0.35f;

        private BallSet balls;
        private float side = 1f;
        private bool active;

        public void Init(BallSet set) => balls = set;

        public override void OnMatchStart(TurnManager turns)
        {
            active = true;
            side = Random.value < 0.5f ? -1f : 1f;
        }

        public override void OnMatchEnd(TurnManager turns) => active = false;

        private void FixedUpdate()
        {
            if (!active || balls == null) return;
            foreach (var b in balls.InPlay())
            {
                if (b.Body.isKinematic) continue;
                Vector3 v = b.Body.linearVelocity;
                v.y = 0;
                float speed = v.magnitude;
                if (speed < 0.05f) continue;
                // Izquierda de la dirección de avance = cruz (velocidad, arriba). Más suave a poca velocidad.
                Vector3 left = Vector3.Cross(v / speed, Vector3.up);
                float k = Mathf.Clamp01(speed / 0.6f);
                b.Body.AddForce(left * (-side) * lateral * k, ForceMode.Acceleration);
            }
        }
    }
}
