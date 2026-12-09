using UnityEngine;
using UnityEngine.UI;

namespace Billar
{
    /// <summary>Barra de potencia e indicador de efecto, flotando junto a la blanca y mirando al jugador.</summary>
    public sealed class AimHud : MonoBehaviour
    {
        public Image powerFill;
        public RectTransform spinDot;
        public float spinRadiusPixels = 38f;
        public Vector3 offset = new Vector3(0.16f, 0.1f, 0f);
        public Gradient powerColors;

        private Transform head;

        private void Awake()
        {
            if (Camera.main != null) head = Camera.main.transform;
        }

        public void Show(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        public void UpdateHud(Vector3 cueBall, Vector3 aimDir, float power, Vector2 spin, bool charging)
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            Vector3 right = Vector3.Cross(Vector3.up, aimDir).normalized;
            transform.position = cueBall + right * offset.x + Vector3.up * offset.y;
            if (head != null)
            {
                Vector3 toHead = head.position - transform.position;
                if (toHead.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(-toHead, Vector3.up);
            }
            if (powerFill != null)
            {
                powerFill.fillAmount = power;
                if (powerColors != null) powerFill.color = powerColors.Evaluate(power);
            }
            if (spinDot != null) spinDot.anchoredPosition = spin * spinRadiusPixels;
        }
    }
}
