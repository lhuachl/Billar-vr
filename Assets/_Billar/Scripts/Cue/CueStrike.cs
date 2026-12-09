using System;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Aplica el golpe del taco a la blanca. Lo usan el jugador y la IA, así ambos tienen la misma física.
    /// </summary>
    public sealed class CueStrike : MonoBehaviour
    {
        [Tooltip("Velocidad de la blanca con potencia mínima (m/s)")] public float minSpeed = 0.25f;
        [Tooltip("Velocidad de la blanca con potencia máxima (m/s)")] public float maxSpeed = 7.5f;
        [Tooltip("Cuánto se separa el punto de golpe del centro con efecto máximo (fracción del radio)")]
        public float maxTipOffset = 0.55f;

        /// <summary>Multiplicador de la velocidad de salida (rareza «Nitro»). La IA lo tiene en cuenta.</summary>
        public static float PowerScale = 1f;
        [Tooltip("Velocidad máxima de la blanca con nitro (m/s): más rápido salta las bandas")]
        public float boostedMaxSpeed = 9f;

        /// <summary>Se dispara justo antes de aplicar el impulso (para empezar a registrar el tiro).</summary>
        public event Action BeforeStrike;
        /// <summary>Se dispara después del impulso.</summary>
        public event Action AfterStrike;

        /// <summary>Convierte potencia 0..1 a velocidad. Curva cuadrática para tener precisión en tiros suaves.</summary>
        public float PowerToSpeed(float power01) => Mathf.Lerp(minSpeed, maxSpeed, power01 * power01);

        public float SpeedToPower(float speed) => Mathf.Sqrt(Mathf.Clamp01(Mathf.InverseLerp(minSpeed, maxSpeed, speed)));

        /// <param name="direction">Dirección horizontal del tiro.</param>
        /// <param name="power01">Potencia 0..1.</param>
        /// <param name="spin">Punto de golpe: x = efecto lateral, y = arriba (seguir) / abajo (retroceso). Magnitud ≤ 1.</param>
        public void Strike(Ball cue, Vector3 direction, float power01, Vector2 spin)
        {
            direction.y = 0;
            direction.Normalize();
            spin = Vector2.ClampMagnitude(spin, 1f);

            BeforeStrike?.Invoke();

            float speed = PowerToSpeed(Mathf.Clamp01(power01));
            if (PowerScale != 1f) speed = Mathf.Min(speed * PowerScale, Mathf.Max(maxSpeed, boostedMaxSpeed));
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            float r = TableGeometry.BallRadius;
            Vector3 center = cue.Body.position;
            Vector3 contact = center - direction * r + (right * spin.x + Vector3.up * spin.y) * r * maxTipOffset;

            cue.Body.WakeUp();
            cue.Body.AddForceAtPosition(direction * (Ball.Mass * speed), contact, ForceMode.Impulse);

            BillarAudio.Instance?.PlayCueHit(center, power01);
            AfterStrike?.Invoke();
        }
    }
}
