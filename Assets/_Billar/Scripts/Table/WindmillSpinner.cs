using UnityEngine;

namespace Billar
{
    /// <summary>Hace girar las aspas del molino (cuerpo cinemático: empujan a las bolas que pillan).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class WindmillSpinner : MonoBehaviour
    {
        [Tooltip("Grados por segundo alrededor del eje X local")]
        public float speed = 60f;
        private Rigidbody body;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            body.MoveRotation(body.rotation * Quaternion.AngleAxis(speed * Time.fixedDeltaTime, Vector3.right));
        }
    }
}
