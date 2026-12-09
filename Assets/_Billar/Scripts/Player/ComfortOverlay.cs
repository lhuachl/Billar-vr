using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Ayudas de confort pegadas a la cámara: parpadeo negro al teletransportar
    /// y viñeta que oscurece los bordes mientras la vista gira.
    /// </summary>
    public sealed class ComfortOverlay : MonoBehaviour
    {
        public Renderer blinkQuad;
        public Renderer vignetteQuad;
        public float blinkDuration = 0.22f;
        [Tooltip("Velocidad de giro (grados/s) con la que la viñeta llega al máximo")]
        public float fullVignetteAt = 60f;

        private float blinkAlpha;
        private float vignetteTarget, vignetteAlpha;
        private MaterialPropertyBlock mpb;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            SetAlpha(blinkQuad, 0);
            SetAlpha(vignetteQuad, 0);
        }

        public void Blink() => blinkAlpha = 1f;

        public void ReportRotation(float degreesPerSecond)
        {
            if (!GameSettings.ComfortVignette) return;
            vignetteTarget = Mathf.Max(vignetteTarget, Mathf.Clamp01(degreesPerSecond / fullVignetteAt));
        }

        private void LateUpdate()
        {
            blinkAlpha = Mathf.MoveTowards(blinkAlpha, 0, Time.unscaledDeltaTime / blinkDuration);
            vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, vignetteTarget, Time.unscaledDeltaTime * 4f);
            vignetteTarget = 0;
            SetAlpha(blinkQuad, blinkAlpha);
            SetAlpha(vignetteQuad, vignetteAlpha * 0.85f);
        }

        private void SetAlpha(Renderer r, float a)
        {
            if (r == null) return;
            r.enabled = a > 0.001f;
            if (!r.enabled) return;
            mpb.SetColor(ColorId, new Color(0, 0, 0, a));
            r.SetPropertyBlock(mpb);
        }
    }
}
