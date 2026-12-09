using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Pinball»: los topes de goma de la mesa circular lanzan las bolas que los tocan,
    /// con un destello de luz y una campanilla. Funciona con cualquier obstáculo llamado «Obstaculo_Tope*».
    /// </summary>
    public sealed class PinballBumpers : LevelModifier
    {
        public override string DisplayName => "Pinball";

        /// <summary>Velocidad (m/s) que añade cada tope al rebote.</summary>
        public float kick = 0.85f;
        public float maxSpeed = 3.2f;

        /// <summary>Choques con topes en el tiro actual (los desafíos lo usan).</summary>
        public static int HitsThisShot;
        public static event System.Action<Ball> BumperHit;

        private TableGeometry table;
        private readonly Dictionary<Collider, Bumper> bumpers = new Dictionary<Collider, Bumper>();
        private bool active;

        private sealed class Bumper
        {
            public Light light;
            public Material material;
            public Color baseEmission;
            public float lastHit = -1f;
            public Coroutine flash;
        }

        public void Init(TableGeometry geometry) => table = geometry;

        public override void OnMatchStart(TurnManager turns)
        {
            if (active || table == null) return;
            active = true;
            if (bumpers.Count == 0) FindBumpers();
            Ball.ObstacleHit += OnHit;
            if (turns != null) turns.TurnStarted += ResetCount;
        }

        public override void OnMatchEnd(TurnManager turns)
        {
            if (!active) return;
            active = false;
            Ball.ObstacleHit -= OnHit;
            if (turns != null) turns.TurnStarted -= ResetCount;
            foreach (var b in bumpers.Values)
            {
                if (b.light != null) b.light.enabled = false;
                if (b.material != null) b.material.SetColor("_EmissionColor", b.baseEmission);
            }
        }

        private void OnDestroy() => Ball.ObstacleHit -= OnHit;   // por si la escena se descarga sin OnMatchEnd

        private void ResetCount(int player) => HitsThisShot = 0;

        private void FindBumpers()
        {
            int k = 0;
            foreach (var col in table.GetComponentsInChildren<Collider>(true))
            {
                if (!col.name.StartsWith("Obstaculo_Tope") || bumpers.ContainsKey(col)) continue;
                var b = new Bumper();
                var go = new GameObject("LuzTope_" + col.name);
                go.transform.SetParent(transform, false);
                go.transform.position = col.bounds.center + Vector3.up * 0.12f;
                b.light = go.AddComponent<Light>();
                b.light.type = LightType.Point;
                b.light.color = k++ % 2 == 0 ? new Color(1f, 0.25f, 0.8f) : new Color(0.25f, 0.9f, 1f);
                b.light.range = 0.45f;
                b.light.intensity = 0f;
                b.light.shadows = LightShadows.None;
                b.light.enabled = false;
                var r = col.GetComponent<Renderer>();
                if (r != null)
                {
                    b.material = r.material;
                    b.material.EnableKeyword("_EMISSION");
                    b.baseEmission = b.material.HasProperty("_EmissionColor") ? b.material.GetColor("_EmissionColor") : Color.black;
                }
                bumpers[col] = b;
            }
        }

        private void OnHit(Ball ball, Collider col)
        {
            if (!active || !bumpers.TryGetValue(col, out var b)) return;
            if (Time.time - b.lastHit < 0.05f) return;
            b.lastHit = Time.time;

            Vector3 dir = ball.transform.position - col.bounds.center;
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-6f) return;
            dir.Normalize();
            var body = ball.Body;
            Vector3 v = body.linearVelocity;
            Vector3 vh = new Vector3(v.x, 0, v.z);
            // Se quita la componente que va contra el tope y se lanza hacia fuera.
            float into = Vector3.Dot(vh, dir);
            if (into < 0) vh -= dir * into;
            vh += dir * kick;
            if (vh.magnitude > maxSpeed) vh = vh.normalized * maxSpeed;
            body.linearVelocity = new Vector3(vh.x, v.y, vh.z);

            HitsThisShot++;
            BumperHit?.Invoke(ball);
            BillarAudio.Instance?.PlayBumper(col.bounds.center);
            if (b.flash != null) StopCoroutine(b.flash);
            b.flash = StartCoroutine(Flash(b));
        }

        private IEnumerator Flash(Bumper b)
        {
            if (b.light != null) b.light.enabled = true;
            Color glow = b.light != null ? b.light.color : Color.white;
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                float k = 1f - t / 0.45f;
                if (b.light != null) b.light.intensity = 3.5f * k;
                if (b.material != null) b.material.SetColor("_EmissionColor", b.baseEmission + glow * (2.5f * k));
                yield return null;
            }
            if (b.light != null) { b.light.intensity = 0; b.light.enabled = false; }
            if (b.material != null) b.material.SetColor("_EmissionColor", b.baseEmission);
            b.flash = null;
        }
    }
}
