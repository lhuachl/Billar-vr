using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Intermitentes de emergencia (Gran Final): las luces suben y bajan con un pulso suave, sin destellos
    /// bruscos (comodidad en VR). Los materiales emisivos de los pilotos, si los hay, siguen el mismo pulso.
    /// </summary>
    public sealed class HazardLights : MonoBehaviour
    {
        public Light[] lights = new Light[0];
        public Renderer[] lamps = new Renderer[0];
        public Color emission = new Color(1f, 0.6f, 0.1f);
        [Tooltip("Pulsos por segundo")]
        public float rate = 0.9f;
        public float maxIntensity = 1.6f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            // Pulso suave: medio ciclo encendido con forma de seno y el otro medio apagado.
            float s = Mathf.Sin(Time.time * rate * 2f * Mathf.PI);
            float k = s > 0 ? s : 0f;
            foreach (var l in lights) if (l != null) l.intensity = maxIntensity * k;
            if (lamps.Length == 0) return;
            block.SetColor(EmissionId, emission * (0.2f + 2.2f * k));
            foreach (var r in lamps) if (r != null) r.SetPropertyBlock(block);
        }
    }
}
