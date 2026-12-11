using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Nitro»: mientras está activa, la blanca sale un 50 % más rápida (con tope, para que no salte la
    /// banda), suena el turbo al golpear y deja una estela de llama. La IA lo sabe y pega más suave.
    /// </summary>
    public sealed class NitroBoost : LevelModifier
    {
        public override string DisplayName => "Nitro";
        public override string Hint => "la blanca sale disparada (×1,5)";

        public float powerScale = 1.5f;
        public Gradient flame;

        private CueStrike strike;
        private BallSet balls;
        private Material trailMaterial;
        private TrailRenderer trail;
        private Vector3 lastCuePos;
        private bool active;

        public void Init(CueStrike cueStrike, BallSet set, Material material)
        {
            strike = cueStrike;
            balls = set;
            trailMaterial = material;
        }

        public override void OnMatchStart(TurnManager turns)
        {
            if (active) return;
            active = true;
            CueStrike.PowerScale = powerScale;
            if (strike != null) strike.BeforeStrike += OnStrike;
            if (trail == null) trail = BuildTrail();
            if (trail != null) trail.Clear();
        }

        public override void OnMatchEnd(TurnManager turns)
        {
            if (!active) return;
            active = false;
            CueStrike.PowerScale = 1f;
            if (strike != null) strike.BeforeStrike -= OnStrike;
            if (trail != null) { trail.emitting = false; trail.Clear(); }
        }

        /// <summary>La estela solo sale con la blanca lanzada (así no pinta un rayo al recolocarla).</summary>
        private void Update()
        {
            if (trail == null) return;
            var cue = balls.Cue;
            // Solo rodando por el paño: ni al caer por una tronera, ni al recolocarla, ni si salta por los aires.
            if (!cue.InPlay || cue.Body.isKinematic)
            {
                if (trail.positionCount > 0) trail.Clear();
                if (trail.emitting) trail.emitting = false;
                return;
            }
            // Si la blanca salta de sitio (vuelve a un hueco libre), se corta la estela para no pintar un rayo.
            Vector3 pos = cue.transform.position;
            if ((pos - lastCuePos).sqrMagnitude > 0.15f * 0.15f && trail.positionCount > 0) trail.Clear();
            lastCuePos = pos;
            var table = balls.table;
            bool onFelt = table == null || Mathf.Abs(cue.transform.position.y - table.LocalToBallWorld(Vector2.zero).y) < 0.05f;
            bool fast = active && onFelt && cue.Body.linearVelocity.sqrMagnitude > 0.5f * 0.5f;
            if (trail.emitting != fast) trail.emitting = fast;
        }

        private void OnDestroy()
        {
            if (!active) return;
            CueStrike.PowerScale = 1f;
            if (strike != null) strike.BeforeStrike -= OnStrike;
        }

        private void OnStrike()
        {
            if (balls != null) BillarAudio.Instance?.PlayTurbo(balls.Cue.transform.position);
            BillarInput.Haptic(0.6f, 0.15f);
        }

        /// <summary>Estela de la blanca: azul en la bola, naranja detrás y desaparece en 0,35 s.</summary>
        private TrailRenderer BuildTrail()
        {
            if (balls == null || balls.Cue == null) return null;
            var go = new GameObject("EstelaNitro");
            go.transform.SetParent(balls.Cue.transform, false);
            var t = go.AddComponent<TrailRenderer>();
            t.time = 0.35f;
            t.minVertexDistance = 0.01f;
            t.widthMultiplier = TableGeometry.BallRadius * 1.6f;
            t.widthCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.receiveShadows = false;
            t.alignment = LineAlignment.View;
            t.sharedMaterial = trailMaterial;
            t.emitting = false;
            if (flame == null)
            {
                flame = new Gradient();
                flame.SetKeys(
                    new[] { new GradientColorKey(new Color(0.35f, 0.8f, 1f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.45f), new GradientColorKey(new Color(1f, 0.25f, 0.1f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            }
            t.colorGradient = flame;
            return t;
        }
    }
}
