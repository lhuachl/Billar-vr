using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Línea guía de apuntado: recorrido de la blanca hasta la primera bola o banda,
    /// "bola fantasma" en el punto de contacto y dirección de salida de la bola golpeada.
    /// </summary>
    public sealed class GuideLine : MonoBehaviour
    {
        public LineRenderer cuePath;
        public LineRenderer objectPath;
        public LineRenderer deflectPath;
        public Transform ghostBall;
        public LayerMask mask = ~0;
        public float objectLineLength = 0.35f;

        private readonly RaycastHit[] hits = new RaycastHit[16];

        public void Hide()
        {
            cuePath.enabled = objectPath.enabled = deflectPath.enabled = false;
            if (ghostBall) ghostBall.gameObject.SetActive(false);
        }

        public void Draw(Ball cue, Vector3 dir)
        {
            dir.y = 0; dir.Normalize();
            float r = TableGeometry.BallRadius;
            Vector3 origin = cue.transform.position;

            int n = Physics.SphereCastNonAlloc(origin, r * 0.99f, dir, hits, 4f, mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            RaycastHit hit = default;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.attachedRigidbody == cue.Body) continue;
                if (hits[i].distance <= 0f) continue;
                if (hits[i].distance < best) { best = hits[i].distance; hit = hits[i]; }
            }

            cuePath.enabled = true;
            if (best == float.MaxValue)
            {
                SetLine(cuePath, origin, origin + dir * 1.5f);
                objectPath.enabled = deflectPath.enabled = false;
                if (ghostBall) ghostBall.gameObject.SetActive(false);
                return;
            }

            Vector3 ghost = origin + dir * best;
            SetLine(cuePath, origin, ghost);
            if (ghostBall) { ghostBall.gameObject.SetActive(true); ghostBall.position = ghost; }

            var other = hit.collider.GetComponent<Ball>();
            if (other != null)
            {
                Vector3 objDir = other.transform.position - ghost; objDir.y = 0; objDir.Normalize();
                SetLine(objectPath, other.transform.position, other.transform.position + objDir * objectLineLength);
                objectPath.enabled = true;
                // La blanca sale perpendicular a la bola golpeada (aproximación sin efecto).
                Vector3 tangent = dir - Vector3.Dot(dir, objDir) * objDir;
                if (tangent.sqrMagnitude > 0.0004f)
                {
                    SetLine(deflectPath, ghost, ghost + tangent.normalized * objectLineLength * 0.5f * tangent.magnitude);
                    deflectPath.enabled = true;
                }
                else deflectPath.enabled = false;
            }
            else
            {
                Vector3 normal = hit.normal; normal.y = 0; normal.Normalize();
                Vector3 reflected = Vector3.Reflect(dir, normal);
                SetLine(objectPath, ghost, ghost + reflected * objectLineLength);
                objectPath.enabled = true;
                deflectPath.enabled = false;
            }
        }

        private static void SetLine(LineRenderer lr, Vector3 a, Vector3 b)
        {
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
        }
    }
}
