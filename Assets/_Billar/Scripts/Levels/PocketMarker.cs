using UnityEngine;

namespace Billar
{
    /// <summary>Haz de luz dorado que palpita sobre la tronera obligatoria de un desafío.</summary>
    public sealed class PocketMarker : MonoBehaviour
    {
        private LineRenderer beam;
        private Light glow;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.3f, 0.75f);

        public static PocketMarker Create(Vector3 pocketWorld, Material material, Transform parent)
        {
            var go = new GameObject("MarcaTronera");
            go.transform.SetParent(parent, false);
            go.transform.position = pocketWorld;
            var m = go.AddComponent<PocketMarker>();
            m.beam = go.AddComponent<LineRenderer>();
            m.beam.sharedMaterial = material;
            m.beam.useWorldSpace = true;
            m.beam.positionCount = 2;
            m.beam.SetPosition(0, pocketWorld - Vector3.up * 0.02f);
            m.beam.SetPosition(1, pocketWorld + Vector3.up * 0.45f);
            m.beam.widthCurve = new AnimationCurve(new Keyframe(0, 0.07f), new Keyframe(1, 0.02f));
            m.beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m.beam.receiveShadows = false;
            m.glow = go.AddComponent<Light>();
            m.glow.type = LightType.Point;
            m.glow.color = Gold;
            m.glow.range = 0.35f;
            m.glow.shadows = LightShadows.None;
            return m;
        }

        private void Update()
        {
            float k = 0.6f + 0.4f * Mathf.Sin(Time.time * 4f);
            var c = Gold;
            c.a *= k;
            beam.startColor = c;
            beam.endColor = new Color(c.r, c.g, c.b, 0f);
            glow.intensity = 1.2f * k;
        }
    }
}
