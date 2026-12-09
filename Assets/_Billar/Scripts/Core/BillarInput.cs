using UnityEngine;
using UnityEngine.InputSystem;

namespace Billar
{
    /// <summary>
    /// Entrada unificada: mandos de Meta Quest (OVRInput) con teclado de respaldo para probar en el editor.
    /// Teclado: flechas = joystick derecho, WASD = joystick izquierdo, Espacio = gatillo derecho,
    /// Shift = grip derecho, Tab = botón A, B = botón B, Esc = menú, C = clic del joystick izquierdo.
    /// </summary>
    public static class BillarInput
    {
        private static int cachedFrame = -1;
        private static Vector2 rightStick, leftStick;
        private static float rightTrigger, rightGrip;
        private static bool triggerHeld, prevTriggerHeld;
        private static bool aDown, bDown, menuDown, leftClickDown;

        public static Vector2 RightStick { get { Refresh(); return rightStick; } }
        public static Vector2 LeftStick { get { Refresh(); return leftStick; } }
        public static float RightTrigger { get { Refresh(); return rightTrigger; } }
        public static bool RightGripHeld { get { Refresh(); return rightGrip > 0.5f; } }
        public static bool TriggerHeld { get { Refresh(); return triggerHeld; } }
        public static bool TriggerPressed { get { Refresh(); return triggerHeld && !prevTriggerHeld; } }
        public static bool TriggerReleased { get { Refresh(); return !triggerHeld && prevTriggerHeld; } }
        public static bool ButtonADown { get { Refresh(); return aDown; } }
        public static bool ButtonBDown { get { Refresh(); return bDown; } }
        public static bool MenuDown { get { Refresh(); return menuDown; } }
        public static bool LeftStickClickDown { get { Refresh(); return leftClickDown; } }

        /// <summary>Confirmar en menús: gatillo, A o Enter.</summary>
        public static bool ConfirmDown
        {
            get
            {
                Refresh();
                var kb = Keyboard.current;
                return TriggerPressed || aDown || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));
            }
        }

        private static void Refresh()
        {
            if (cachedFrame == Time.frameCount) return;
            cachedFrame = Time.frameCount;
            prevTriggerHeld = triggerHeld;

            Vector2 rs = Vector2.zero, ls = Vector2.zero;
            float trig = 0, grip = 0;
            bool a = false, b = false, menu = false, lclick = false;

            if (OVRManager.instance != null)
            {
                rs = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch);
                ls = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
                trig = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
                grip = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.RTouch);
                a = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch);
                b = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch);
                menu = OVRInput.GetDown(OVRInput.Button.Start, OVRInput.Controller.LTouch);
                lclick = OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch);
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 k = Vector2.zero;
                if (kb.leftArrowKey.isPressed) k.x -= 1;
                if (kb.rightArrowKey.isPressed) k.x += 1;
                if (kb.upArrowKey.isPressed) k.y += 1;
                if (kb.downArrowKey.isPressed) k.y -= 1;
                if (k.sqrMagnitude > 0) rs = k;
                Vector2 w = Vector2.zero;
                if (kb.aKey.isPressed) w.x -= 1;
                if (kb.dKey.isPressed) w.x += 1;
                if (kb.wKey.isPressed) w.y += 1;
                if (kb.sKey.isPressed) w.y -= 1;
                if (w.sqrMagnitude > 0) ls = w;
                if (kb.spaceKey.isPressed) trig = 1;
                if (kb.leftShiftKey.isPressed) grip = 1;
                a |= kb.tabKey.wasPressedThisFrame;
                b |= kb.bKey.wasPressedThisFrame;
                menu |= kb.escapeKey.wasPressedThisFrame;
                lclick |= kb.cKey.wasPressedThisFrame;
            }

            rightStick = rs; leftStick = ls; rightTrigger = trig; rightGrip = grip;
            // Histéresis para que el gatillo analógico no rebote.
            triggerHeld = prevTriggerHeld ? trig > 0.35f : trig > 0.6f;
            aDown = a; bDown = b; menuDown = menu; leftClickDown = lclick;
        }

        public static void Haptic(float amplitude, float duration)
        {
            if (OVRManager.instance == null) return;
            HapticRunner.Run(amplitude, duration);
        }
    }

    /// <summary>Apaga la vibración tras un tiempo (OVRInput no tiene duración propia).</summary>
    internal sealed class HapticRunner : MonoBehaviour
    {
        private static HapticRunner instance;
        private float stopAt;

        public static void Run(float amplitude, float duration)
        {
            if (instance == null)
            {
                var go = new GameObject("[HapticRunner]");
                go.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(go);
                instance = go.AddComponent<HapticRunner>();
            }
            OVRInput.SetControllerVibration(0.6f, Mathf.Clamp01(amplitude), OVRInput.Controller.RTouch);
            instance.stopAt = Time.unscaledTime + duration;
            instance.enabled = true;
        }

        private void Update()
        {
            if (Time.unscaledTime < stopAt) return;
            OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.RTouch);
            enabled = false;
        }
    }
}
