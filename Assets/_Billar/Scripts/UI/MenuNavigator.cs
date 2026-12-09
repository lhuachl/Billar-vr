using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Billar
{
    /// <summary>
    /// Navegación de menús VR con joystick: arriba/abajo elige, izquierda/derecha cambia un valor,
    /// gatillo / A / Enter confirma. Funciona con cualquier mando o teclado, sin raycast.
    /// </summary>
    public sealed class MenuNavigator : MonoBehaviour
    {
        [Serializable]
        public sealed class Item
        {
            public Image background;
            public TMP_Text label;
            public bool disabled;
            [NonSerialized] public Action onConfirm;
            [NonSerialized] public Action<int> onAdjust;
        }

        public List<Item> items = new List<Item>();
        public Color normalColor = new Color(0.12f, 0.09f, 0.06f, 0.85f);
        public Color selectedColor = new Color(0.78f, 0.58f, 0.22f, 0.95f);
        public Color disabledColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
        public bool useUnscaledTime = true;

        public int Selected { get; private set; }

        private float repeatAt;
        private float confirmBlockedUntil;
        private int lastDir;

        private void OnEnable()
        {
            Selected = Mathf.Clamp(Selected, 0, Mathf.Max(0, items.Count - 1));
            if (items.Count > 0 && items[Selected].disabled) Move(1);
            repeatAt = Now + 0.25f;
            confirmBlockedUntil = Now + 0.3f; // evita que el gatillo que abrió el menú lo confirme
            Paint();
        }

        private float Now => useUnscaledTime ? Time.unscaledTime : Time.time;

        public void Bind(int index, Action confirm, Action<int> adjust = null)
        {
            if (index < 0 || index >= items.Count) return;
            items[index].onConfirm = confirm;
            items[index].onAdjust = adjust;
        }

        public void SetLabel(int index, string text)
        {
            if (index >= 0 && index < items.Count && items[index].label != null) items[index].label.text = text;
        }

        private void Update()
        {
            if (items.Count == 0) return;
            Vector2 s = BillarInput.RightStick;
            if (s.sqrMagnitude < 0.05f) s = BillarInput.LeftStick;

            int vdir = s.y > 0.6f ? -1 : s.y < -0.6f ? 1 : 0;
            int hdir = s.x > 0.6f ? 1 : s.x < -0.6f ? -1 : 0;
            int dir = vdir != 0 ? vdir * 10 : hdir;

            if (dir == 0) lastDir = 0;
            else if (dir != lastDir || Now >= repeatAt)
            {
                repeatAt = Now + (dir == lastDir ? 0.18f : 0.4f);
                lastDir = dir;
                if (vdir != 0) Move(vdir);
                else items[Selected].onAdjust?.Invoke(hdir);
                if (vdir != 0 || items[Selected].onAdjust != null) BillarAudio.Instance?.PlayUiMove();
                Paint();
            }

            if (BillarInput.ConfirmDown && Now > confirmBlockedUntil)
            {
                var item = items[Selected];
                if (!item.disabled)
                {
                    BillarAudio.Instance?.PlayUiConfirm();
                    if (item.onConfirm != null) item.onConfirm();
                    else item.onAdjust?.Invoke(1);
                    Paint();
                }
            }
        }

        private void Move(int step)
        {
            for (int i = 0; i < items.Count; i++)
            {
                Selected = (Selected + step + items.Count) % items.Count;
                if (!items[Selected].disabled) return;
            }
        }

        public void Paint()
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.background != null) it.background.color = it.disabled ? disabledColor : i == Selected ? selectedColor : normalColor;
                if (it.label != null) it.label.color = it.disabled ? new Color(0.5f, 0.5f, 0.5f) : i == Selected ? new Color(0.1f, 0.06f, 0.02f) : new Color(0.95f, 0.9f, 0.8f);
            }
        }
    }
}
