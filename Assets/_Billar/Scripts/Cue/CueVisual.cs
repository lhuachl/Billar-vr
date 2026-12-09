using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Taco visual. El pivote del objeto está en la punta y su eje +Z apunta de la culata hacia la punta.
    /// No colisiona con nada: el golpe real lo aplica CueStrike.
    /// </summary>
    public sealed class CueVisual : MonoBehaviour
    {
        public float restGap = 0.012f;
        public float maxPullBack = 0.28f;
        [Tooltip("Inclinación del taco para que la culata pase por encima de la banda (grados)")]
        public float elevation = 6f;

        [Header("Modelos")]
        public GameObject normalModel;
        /// <summary>Rifle-taco del jefe final (opcional).</summary>
        public GameObject rifleModel;

        /// <summary>Cambia entre el taco normal y el rifle-taco con láser.</summary>
        public void UseRifle(bool rifle)
        {
            if (rifleModel == null) return;
            if (normalModel != null) normalModel.SetActive(!rifle);
            rifleModel.SetActive(rifle);
        }

        private Vector3 ballCenter, direction;
        private Vector2 spin;
        private float pull;

        public void Show(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        /// <param name="pull01">Retroceso 0..1 (carga de potencia).</param>
        public void Pose(Vector3 cueBallCenter, Vector3 dir, float pull01, Vector2 spinOffset)
        {
            ballCenter = cueBallCenter;
            direction = new Vector3(dir.x, 0, dir.z).normalized;
            spin = spinOffset;
            pull = restGap + pull01 * maxPullBack;
            Apply(pull);
        }

        private void Apply(float distance)
        {
            if (direction.sqrMagnitude < 0.5f) return;
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            float r = TableGeometry.BallRadius;
            Vector3 aimPoint = ballCenter + (right * spin.x + Vector3.up * spin.y) * r * 0.55f;
            Quaternion rot = Quaternion.LookRotation(direction) * Quaternion.Euler(elevation, 0, 0);
            Vector3 axis = rot * Vector3.forward;
            transform.SetPositionAndRotation(aimPoint - axis * (r + distance), rot);
        }

        /// <summary>Anima el taco hacia delante hasta la bola. Llama a onContact al tocarla.</summary>
        public IEnumerator StrikeAnimation(float power01, System.Action onContact)
        {
            float start = pull;
            float duration = Mathf.Lerp(0.14f, 0.06f, power01);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(start, 0f, t / duration));
                yield return null;
            }
            Apply(0f);
            onContact?.Invoke();
            // Pequeño seguimiento y retirada.
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(-0.03f, 0.08f, t / 0.25f));
                yield return null;
            }
        }
    }
}
