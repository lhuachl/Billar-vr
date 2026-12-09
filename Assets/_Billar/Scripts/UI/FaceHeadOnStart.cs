using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Coloca este objeto delante de la cabeza del jugador al arrancar (cuando el seguimiento ya está listo),
    /// a la altura de sus ojos. Útil para menús en VR, donde no se sabe la altura ni la orientación real del jugador.
    /// </summary>
    public sealed class FaceHeadOnStart : MonoBehaviour
    {
        public float distance = 1.4f;
        public float heightOffset = -0.1f;
        public float delay = 0.4f;
        [Tooltip("Volver a colocar si el jugador pulsa el clic del joystick izquierdo")]
        public bool allowRecenter = true;
        public float minEyeHeight = 0.6f;
        public float seatedEyeHeight = 1.25f;

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(delay);
            Place();
        }

        private void Update()
        {
            if (allowRecenter && BillarInput.LeftStickClickDown) Place();
        }

        public void Place()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var head = cam.transform;
            // Sin seguimiento (o sentado muy bajo) la cabeza queda casi en el suelo: subir el rig a altura de sentado.
            var rig = cam.GetComponentInParent<OVRCameraRig>();
            if (rig != null && head.position.y - rig.transform.position.y < minEyeHeight)
                rig.transform.position += Vector3.up * (seatedEyeHeight - (head.position.y - rig.transform.position.y));
            Vector3 fwd = head.forward; fwd.y = 0;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            transform.position = head.position + fwd * distance + Vector3.up * heightOffset;
            transform.rotation = Quaternion.LookRotation(fwd);
        }
    }
}
