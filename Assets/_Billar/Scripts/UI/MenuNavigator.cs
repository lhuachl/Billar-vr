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
    /// Los elementos marcados como <see cref="Item.strip"/> forman una franja horizontal (las cartas de la campaña):
    /// izquierda/derecha se mueve por ella y arriba/abajo sale de ella.
    /// El elemento enfocado se eleva (<see cref="Item.lift"/>) y el panel entra con un fundido; todo en tiempo sin escalar.
    /// Los colores y los prefabs están en Assets/_Billar/Prefabs/UI.
    /// </summary>
    public sealed class MenuNavigator : MonoBehaviour
    {
        [Serializable]
        public sealed class Item
        {
            public Image background;
            public TMP_Text label;
            [Tooltip("Número de la placa roja (opcional)")]
            public TMP_Text number;
            [Tooltip("Parte que se eleva al enfocar (la sombra se queda abajo)")]
            public RectTransform lift;
            [Tooltip("Pertenece a la franja horizontal (cartas)")]
            public bool strip;
            public bool disabled;
            [NonSerialized] public Action onConfirm;
            [NonSerialized] public Action<int> onAdjust;
            [NonSerialized] public Vector2 basePos;
        }

        public List<Item> items = new List<Item>();
        [Header("Colores (relleno · texto)")]
        public Color normalColor = new Color32(0xF3, 0xEB, 0xD8, 255);
        public Color selectedColor = new Color32(0xE8, 0xB9, 0x2F, 255);
        public Color disabledColor = new Color32(0xC9, 0xC0, 0xAC, 255);
        public Color labelColor = new Color32(0x1C, 0x1A, 0x17, 255);
        public Color labelSelectedColor = new Color32(0x1C, 0x1A, 0x17, 255);
        public Color labelDisabledColor = new Color32(0x7A, 0x72, 0x64, 255);
        [Header("Movimiento")]
        public float liftHeight = 5f, liftScale = 1.03f;
        public float stripLiftHeight = 40f, stripLiftScale = 1.12f, stripTilt = 8f;
        [Tooltip("Entrada del panel: desplazamiento (m) y duración (s)")]
        public float enterOffset = 0.02f, enterSeconds = 0.22f;
        public bool useUnscaledTime = true;

        public int Selected { get; private set; }
        /// <summary>Si es false, no responde al mando (p. ej. mientras una carta se da la vuelta).</summary>
        public bool Interactive { get => interactive; set { interactive = value; if (value) Committed = false; } }
        private bool interactive = true;
        /// <summary>Elemento aceptado: el panel deja de responder pero el enfocado sigue levantado (la carta se voltea en alto).</summary>
        public bool Committed { get; private set; }
        public void Commit() { interactive = false; Committed = true; }

        private float repeatAt, confirmBlockedUntil;
        private int lastDir, lastStrip = -1;
        private bool initialized;
        private CanvasGroup group;
        private Vector3 restPos;
        private float enterT;

        private float Now => useUnscaledTime ? Time.unscaledTime : Time.time;
        private float Dt => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        private void Init()
        {
            if (initialized) return;
            initialized = true;
            foreach (var it in items) if (it.lift != null) it.basePos = it.lift.anchoredPosition;
            group = GetComponentInChildren<CanvasGroup>(true);
        }

        private void OnEnable()
        {
            Init();
            restPos = transform.localPosition;   // quien abre el panel puede haberlo recolocado
            Interactive = true;
            Selected = Mathf.Clamp(Selected, 0, Mathf.Max(0, items.Count - 1));
            if (items.Count > 0 && items[Selected].disabled) Move(1);
            repeatAt = Now + 0.25f;
            confirmBlockedUntil = Now + 0.3f; // evita que el gatillo que abrió el menú lo confirme
            enterT = 0f;
            Paint();
            Animate(true);
        }

        private void OnDisable()
        {
            if (initialized) transform.localPosition = restPos;
        }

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

        public void SetNumber(int index, string text)
        {
            if (index >= 0 && index < items.Count && items[index].number != null) items[index].number.text = text;
        }

        private void Update()
        {
            Animate(false);
            if (items.Count == 0 || !Interactive) return;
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
                bool moved = true;
                if (vdir != 0) Move(vdir);
                else if (items[Selected].strip) MoveInStrip(hdir);
                else if (items[Selected].onAdjust != null) items[Selected].onAdjust(hdir);
                else moved = false;
                if (moved) BillarAudio.Instance?.PlayUiMove();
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

        private void StripRange(out int start, out int end)
        {
            start = items.FindIndex(i => i.strip);
            end = items.FindLastIndex(i => i.strip);
        }

        /// <summary>Arriba/abajo: la franja cuenta como una sola fila y al volver a ella se recupera la última carta.</summary>
        private void Move(int step)
        {
            int n = items.Count;
            StripRange(out int s0, out int s1);
            int i = Selected;
            if (s0 >= 0 && items[i].strip) { lastStrip = i; i = step > 0 ? s1 : s0; }
            for (int k = 0; k < n; k++)
            {
                i = (i + step + n) % n;
                if (items[i].strip)
                {
                    int target = lastStrip >= s0 && lastStrip <= s1 ? lastStrip : s0;
                    if (!items[target].disabled) { Selected = target; return; }
                    i = step > 0 ? s1 : s0;
                    continue;
                }
                if (!items[i].disabled) { Selected = i; return; }
            }
        }

        private void MoveInStrip(int step)
        {
            StripRange(out int s0, out int s1);
            int count = s1 - s0 + 1, i = Selected;
            for (int k = 0; k < count; k++)
            {
                i = s0 + ((i - s0 + step) % count + count) % count;
                if (!items[i].disabled) { Selected = i; lastStrip = i; return; }
            }
        }

        public void Paint()
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                bool sel = i == Selected;
                if (it.background != null) it.background.color = it.disabled ? disabledColor : sel ? selectedColor : normalColor;
                if (it.label != null) it.label.color = it.disabled ? labelDisabledColor : sel ? labelSelectedColor : labelColor;
            }
        }

        /// <summary>Elevación del elemento enfocado y entrada del panel (ease-out exponencial).</summary>
        private void Animate(bool snap)
        {
            float k = snap ? 1f : 1f - Mathf.Exp(-Dt * 18f);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.lift == null) continue;
                bool sel = i == Selected && !it.disabled && (Interactive || Committed);
                float h = sel ? (it.strip ? stripLiftHeight : liftHeight) : 0f;
                float sc = sel ? (it.strip ? stripLiftScale : liftScale) : 1f;
                var rot = Quaternion.Euler(sel && it.strip ? -stripTilt : 0f, 0f, 0f);
                it.lift.anchoredPosition = Vector2.Lerp(it.lift.anchoredPosition, it.basePos + Vector2.up * h, k);
                it.lift.localScale = Vector3.Lerp(it.lift.localScale, Vector3.one * sc, k);
                it.lift.localRotation = Quaternion.Slerp(it.lift.localRotation, rot, k);
            }
            if (enterT < 1f && enterSeconds > 0f)
            {
                enterT = snap ? 0f : Mathf.Min(1f, enterT + Dt / enterSeconds);
                float e = 1f - Mathf.Pow(1f - enterT, 3f);
                transform.localPosition = restPos + Vector3.down * (enterOffset * (1f - e));
                if (group != null) group.alpha = e;
            }
        }
    }
}
