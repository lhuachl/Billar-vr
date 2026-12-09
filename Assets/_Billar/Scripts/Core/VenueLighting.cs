using System;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Iluminación de un escenario según el nivel: activa un grupo de luces y fija el ambiente.
    /// La luz de la mesa (la única con sombras) es común a todos los ajustes.
    /// </summary>
    public sealed class VenueLighting : MonoBehaviour
    {
        [Serializable]
        public struct Preset
        {
            public Venue venue;
            public GameObject lights;
            public Color sky, equator, ground;
            [Tooltip("Multiplicador de la luz de la mesa")]
            public float tableLight;
            [Tooltip("Objetos que solo existen en este ajuste (p. ej. la pared rota y el coche de la final)")]
            public GameObject[] show;
            [Tooltip("Objetos del escenario que se ocultan en este ajuste")]
            public GameObject[] hide;
        }

        public Light tableLight;
        public Preset[] presets = new Preset[0];
        private float baseIntensity = -1;

        public void Apply(Venue venue)
        {
            if (baseIntensity < 0 && tableLight != null) baseIntensity = tableLight.intensity;
            Preset? chosen = null;
            foreach (var p in presets) if (p.venue == venue) chosen = p;
            if (chosen == null && presets.Length > 0) chosen = presets[0];
            foreach (var p in presets) if (p.lights != null) p.lights.SetActive(chosen.HasValue && p.lights == chosen.Value.lights);
            // Primero se restaura todo lo de los demás ajustes y después se aplica el elegido.
            foreach (var p in presets)
            {
                if (p.show != null) foreach (var g in p.show) if (g != null) g.SetActive(false);
                if (p.hide != null) foreach (var g in p.hide) if (g != null) g.SetActive(true);
            }
            if (chosen.HasValue)
            {
                var ch = chosen.Value;
                if (ch.show != null) foreach (var g in ch.show) if (g != null) g.SetActive(true);
                if (ch.hide != null) foreach (var g in ch.hide) if (g != null) g.SetActive(false);
            }
            if (chosen == null) return;
            var c = chosen.Value;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = c.sky;
            RenderSettings.ambientEquatorColor = c.equator;
            RenderSettings.ambientGroundColor = c.ground;
            if (tableLight != null) tableLight.intensity = baseIntensity * (c.tableLight > 0 ? c.tableLight : 1f);
        }
    }
}
