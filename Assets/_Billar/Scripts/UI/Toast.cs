using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>Mensaje breve que aparece delante del jugador y le sigue la mirada con suavidad.</summary>
    public sealed class Toast : MonoBehaviour
    {
        public TMP_Text text;
        public CanvasGroup group;
        [Tooltip("Lo que entra deslizando desde abajo al aparecer (opcional)")]
        public RectTransform body;
        public float slidePixels = 18f;
        public float distance = 1.1f;
        public float heightOffset = -0.12f;

        private Transform head;
        private float hideAt;

        private void Awake()
        {
            if (Camera.main != null) head = Camera.main.transform;
            group.alpha = 0;
        }

        public void Show(string message, float seconds = 2.8f)
        {
            if (string.IsNullOrEmpty(message)) return;
            text.text = message;
            hideAt = Time.unscaledTime + seconds;
            SnapToView();
        }

        private void SnapToView()
        {
            if (head == null) return;
            Vector3 fwd = head.forward; fwd.y = 0;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            transform.position = head.position + fwd * distance + Vector3.up * heightOffset;
            transform.rotation = Quaternion.LookRotation(fwd);
        }

        private void LateUpdate()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            float target = Time.unscaledTime < hideAt ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 4f);
            if (body != null) { float e = 1f - Mathf.Pow(1f - group.alpha, 3f); body.anchoredPosition = new Vector2(0f, -slidePixels * (1f - e)); }
            if (group.alpha <= 0f || head == null) return;
            // Seguimiento perezoso: solo se recoloca si te giras bastante.
            Vector3 fwd = head.forward; fwd.y = 0; fwd.Normalize();
            Vector3 to = transform.position - head.position; to.y = 0;
            if (to.magnitude > distance + 1f) { SnapToView(); return; }
            if (Vector3.Angle(fwd, to) > 35f || Mathf.Abs(to.magnitude - distance) > 0.5f)
            {
                Vector3 goal = head.position + fwd * distance + Vector3.up * heightOffset;
                transform.position = Vector3.Lerp(transform.position, goal, Time.unscaledDeltaTime * 3f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd), Time.unscaledDeltaTime * 3f);
            }
        }
    }
}
