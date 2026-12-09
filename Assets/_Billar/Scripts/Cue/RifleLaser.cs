using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Mira láser del rifle-taco de Kanjo: un rayo rojo que sale de la punta (el pivote del taco, que apunta a +Z)
    /// hasta lo primero que toca, con un parpadeo y un punto brillante en el impacto.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class RifleLaser : MonoBehaviour
    {
        public float maxLength = 2.5f;
        public Color color = new Color(1f, 0.15f, 0.1f, 0.9f);
        public Light dot;

        private LineRenderer line;
        private Transform tip;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.widthMultiplier = 0.0035f;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            // El pivote del CueVisual es la punta; el láser sale de ahí.
            tip = transform.parent != null ? transform.parent : transform;
        }

        private void LateUpdate()
        {
            Vector3 from = tip.position;
            Vector3 dir = tip.forward;
            dir.y = 0;   // el taco va algo inclinado: el láser, horizontal sobre el paño
            if (dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();
            float len = maxLength;
            // El rayo atraviesa la blanca (está pegada a la punta) y se corta en lo siguiente que toque.
            const float skip = 0.075f;
            if (Physics.Raycast(from + dir * skip, dir, out var hit, maxLength - skip, ~0, QueryTriggerInteraction.Ignore)) len = hit.distance + skip;
            Vector3 to = from + dir * len;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            float flicker = 0.75f + 0.25f * Mathf.Sin(Time.time * 40f);
            var c = color;
            c.a *= flicker;
            line.startColor = c;
            line.endColor = new Color(c.r, c.g, c.b, c.a * 0.4f);
            if (dot != null)
            {
                dot.transform.position = to - dir * 0.01f;
                dot.intensity = 0.6f * flicker;
            }
        }
    }
}
