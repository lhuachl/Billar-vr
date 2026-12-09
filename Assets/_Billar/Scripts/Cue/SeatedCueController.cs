using System;
using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Control del jugador en modo sentado:
    /// joystick derecho = girar el apuntado (grip derecho = ajuste fino), joystick izquierdo = efecto,
    /// mantener gatillo = cargar potencia, soltar = golpear, A = vista libre / volver, B = cancelar carga
    /// (o, si el turno empezó con bola en mano, volver a colocar la blanca).
    /// La carga solo empieza con una pulsación nueva: si el gatillo ya estaba apretado al empezar a apuntar
    /// (al colocar la blanca o al salir de la pausa), hay que soltarlo primero.
    /// </summary>
    public sealed class SeatedCueController : MonoBehaviour
    {
        public BallSet balls;
        public CueStrike strike;
        public CueVisual cue;
        public GuideLine guide;
        public TableViewRig view;
        public AimHud hud;

        public float aimSpeed = 50f;
        public float fineAimSpeed = 7f;
        public float spinSpeed = 1.4f;
        public float maxSpin = 0.85f;
        [Tooltip("Segundos para llegar a potencia máxima (después baja y vuelve a subir)")]
        public float chargeTime = 1.2f;

        public bool Active { get; private set; }
        public float Yaw { get; private set; }
        public float Power { get; private set; }
        public Vector2 Spin { get; private set; }

        /// <summary>Se llama cuando el jugador golpea.</summary>
        public event Action ShotFired;

        /// <summary>Si no es null, B (sin cargar) termina el apuntado y lo llama (volver a colocar la blanca).</summary>
        [NonSerialized] public Action onBack;

        private bool charging;
        private float chargeT;
        private bool firing;
        private bool needsRelease;
        /// <summary>Primer fotograma en que se aceptan botones (no reaccionar a la pulsación que abrió este estado).</summary>
        private int inputFrom;

        public Vector3 AimDirection => TableViewRig.DirOf(Yaw);

        public void BeginAiming(float initialYaw)
        {
            Active = true;
            firing = false;
            charging = false;
            needsRelease = true;
            inputFrom = Time.frameCount + 1;
            Power = 0;
            Spin = Vector2.zero;
            Yaw = initialYaw;
            view.PlaceBehind(balls.Cue.transform.position, Yaw);
            cue.Show(true);
            UpdateVisuals();
        }

        public void EndAiming()
        {
            Active = false;
            charging = false;
            onBack = null;
            guide.Hide();
            hud.Show(false);
            if (!firing) cue.Show(false);
        }

        private void Update()
        {
            if (!Active || firing) return;
            // En pausa se cancela la carga: al volver no debe salir un tiro que nadie ha soltado a propósito.
            if (Time.timeScale == 0f) { needsRelease = true; charging = false; Power = 0; inputFrom = Time.frameCount + 2; return; }
            if (Time.frameCount < inputFrom) { UpdateVisuals(); return; }
            // Una pulsación que empezó antes de poder apuntar no cuenta: hay que soltar el gatillo.
            if (needsRelease && !BillarInput.TriggerHeld) needsRelease = false;

            if (!charging && onBack != null && BillarInput.ButtonBDown)
            {
                var back = onBack;
                EndAiming();
                back();
                return;
            }

            if (BillarInput.ButtonADown)
            {
                charging = false;
                if (view.FreeView) view.PlaceBehind(balls.Cue.transform.position, Yaw);
                else view.EnterFreeViewFromCurrent();
            }

            if (view.FreeView)
            {
                view.UpdateFreeView(BillarInput.LeftStick.sqrMagnitude > BillarInput.RightStick.sqrMagnitude ? BillarInput.LeftStick : BillarInput.RightStick);
                UpdateVisuals();
                return;
            }

            // Apuntado (bloqueado mientras se carga para no estropear el tiro).
            if (!charging)
            {
                float x = BillarInput.RightStick.x;
                if (Mathf.Abs(x) > 0.12f)
                {
                    float speed = BillarInput.RightGripHeld ? fineAimSpeed : aimSpeed;
                    // Respuesta cúbica: los toques suaves giran muy poco.
                    float delta = x * x * x * speed * Time.deltaTime;
                    Yaw += delta;
                    view.Orbit(balls.Cue.transform.position, delta);
                }

                Vector2 ls = BillarInput.LeftStick;
                if (ls.sqrMagnitude > 0.02f) Spin = Vector2.ClampMagnitude(Spin + ls * spinSpeed * Time.deltaTime, maxSpin);
                if (BillarInput.LeftStickClickDown) Spin = Vector2.zero;
            }

            if (!charging && !needsRelease && BillarInput.TriggerPressed)
            {
                charging = true;
                chargeT = 0;
            }

            if (charging)
            {
                chargeT += Time.deltaTime;
                Power = Mathf.PingPong(chargeT / chargeTime, 1f);
                if (BillarInput.ButtonBDown) { charging = false; Power = 0; }
                else if (BillarInput.TriggerReleased || !BillarInput.TriggerHeld)
                {
                    charging = false;
                    if (Power > 0.03f) StartCoroutine(Fire(Power));
                    else Power = 0;
                }
            }

            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            var cueBall = balls.Cue;
            cue.Pose(cueBall.transform.position, AimDirection, charging ? Power : 0f, Spin);
            if (GameSettings.ShowGuide) guide.Draw(cueBall, AimDirection);
            else guide.Hide();
            hud.Show(true);
            hud.UpdateHud(cueBall.transform.position, AimDirection, charging ? Power : 0f, Spin, charging);
        }

        private IEnumerator Fire(float power)
        {
            firing = true;
            guide.Hide();
            Vector3 dir = AimDirection;
            Vector2 spin = Spin;
            yield return cue.StrikeAnimation(power, () =>
            {
                strike.Strike(balls.Cue, dir, power, spin);
                BillarInput.Haptic(0.3f + 0.7f * power, 0.08f + 0.08f * power);
            });
            Active = false;
            firing = false;
            hud.Show(false);
            ShotFired?.Invoke();
            yield return new WaitForSeconds(0.3f);
            cue.Show(false);
        }
    }
}
