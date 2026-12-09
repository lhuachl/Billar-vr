using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// El rival del bar: piensa, camina hasta la blanca, alinea el taco a la vista del jugador y golpea
    /// usando el mismo CueStrike que el jugador. La dificultad añade error de ángulo y de fuerza.
    /// </summary>
    public sealed class AIOpponent : MonoBehaviour
    {
        public TableGeometry table;
        public BallSet balls;
        public CueStrike strike;
        public CueVisual cue;
        public Transform figure;

        [Header("Tiempos")]
        public float thinkTime = 0.7f;
        public float walkTime = 1.1f;
        public float aimTime = 1.3f;
        public float pullTime = 0.55f;

        private AIShotPlanner plannerCache;
        private System.Random rng = new System.Random();

        private AIShotPlanner planner => plannerCache ??= new AIShotPlanner(table, balls, strike);

        /// <summary>Asigna la mesa en juego (MatchBootstrap) y el modelo del rival.</summary>
        public void Setup(TableGeometry geometry, Transform rivalFigure)
        {
            table = geometry;
            figure = rivalFigure;
            plannerCache = null;
        }

        /// <summary>Dificultad de este rival (la pone el nivel; por defecto la de las opciones).</summary>
        [System.NonSerialized] public Difficulty? difficultyOverride;

        /// <summary>Error angular (grados, desviación típica) y de fuerza (fracción) según la dificultad.</summary>
        public static void ErrorsFor(Difficulty d, out float angleSigma, out float powerSigma, out int choiceSpread)
        {
            switch (d)
            {
                case Difficulty.Facil: angleSigma = 2.4f; powerSigma = 0.22f; choiceSpread = 3; break;
                case Difficulty.Dificil: angleSigma = 0.3f; powerSigma = 0.04f; choiceSpread = 1; break;
                default: angleSigma = 1.0f; powerSigma = 0.1f; choiceSpread = 2; break;
            }
        }

        public void TakeTurn(List<int> targets, bool isBreak, Action onFired)
            => StartCoroutine(TurnRoutine(targets, isBreak, onFired));

        public void PlaceCueBall(List<int> targets, Action onPlaced)
            => StartCoroutine(PlaceRoutine(targets, onPlaced));

        private IEnumerator PlaceRoutine(List<int> targets, Action onPlaced)
        {
            balls.Cue.Park();
            yield return new WaitForSeconds(thinkTime);
            Vector3 pos = planner.ChooseCueBallPosition(targets);
            balls.Cue.PlaceAt(pos);
            yield return new WaitForSeconds(0.4f);
            onPlaced?.Invoke();
        }

        private IEnumerator TurnRoutine(List<int> targets, bool isBreak, Action onFired)
        {
            yield return new WaitForSeconds(thinkTime);

            var cueBall = balls.Cue;
            Vector3 cuePos = cueBall.transform.position;
            ErrorsFor(difficultyOverride ?? GameSettings.Difficulty, out float angSigma, out float powSigma, out int spread);

            AIShot shot;
            if (isBreak) shot = planner.PlanBreak(cuePos);
            else
            {
                var options = planner.Candidates(cuePos, targets);
                int pick = 0;
                if (spread > 1 && options.Count > 1 && !options[0].safety)
                {
                    // El rival fácil a veces no ve el mejor tiro.
                    int limit = Mathf.Min(spread, options.Count);
                    pick = rng.NextDouble() < 0.35 ? rng.Next(limit) : 0;
                    if (options[pick].safety) pick = 0;
                }
                shot = options[pick];
            }

            float angleError = Gaussian() * angSigma * (isBreak ? 0.3f : 1f);
            float powerError = 1f + Gaussian() * powSigma;
            Vector3 dir = Quaternion.Euler(0, angleError, 0) * shot.direction;
            float power = Mathf.Clamp01(shot.power * powerError);
            // Con nitro el golpe sale más fuerte: el rival lo sabe y pega más suave.
            if (CueStrike.PowerScale > 1f) power = strike.SpeedToPower(strike.PowerToSpeed(power) / CueStrike.PowerScale);

            var rival = figure != null ? figure.GetComponent<RivalController>() : null;
            if (rival != null) rival.Play("Walk");
            yield return WalkTo(StandPosition(cuePos, dir), dir);
            if (rival != null) rival.Play("Aim");

            // Alinear el taco poco a poco, para que el jugador vea qué va a hacer.
            cue.Show(true);
            float startYaw = TableViewRig.YawOf(dir) + (rng.NextDouble() < 0.5 ? -9f : 9f);
            float endYaw = TableViewRig.YawOf(dir);
            for (float t = 0; t < aimTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / aimTime);
                cue.Pose(cuePos, TableViewRig.DirOf(Mathf.LerpAngle(startYaw, endYaw, k)), 0f, shot.spin);
                yield return null;
            }
            for (float t = 0; t < pullTime; t += Time.deltaTime)
            {
                cue.Pose(cuePos, dir, Mathf.Lerp(0, power * 0.85f, t / pullTime), shot.spin);
                yield return null;
            }
            yield return cue.StrikeAnimation(power, () => strike.Strike(cueBall, dir, power, shot.spin));
            onFired?.Invoke();
            yield return new WaitForSeconds(0.3f);
            cue.Show(false);
            if (rival != null) rival.Play("Idle");
        }

        /// <summary>Dónde se pone el rival: detrás de la blanca, justo fuera del borde de la mesa.</summary>
        private Vector3 StandPosition(Vector3 cuePos, Vector3 dir)
        {
            var local = table.WorldToLocal2D(cuePos);
            Vector3 back3 = table.transform.InverseTransformDirection(-dir);
            Vector2 back = new Vector2(back3.x, back3.z).normalized;
            // Retroceder desde la blanca hasta quedar ~45 cm fuera del contorno (vale para cualquier forma de mesa).
            float t = 0.3f;
            while (t < 4f && table.SignedDistanceToEdge(local + back * t) > -0.45f) t += 0.05f;
            t = Mathf.Max(0.9f, t);
            var standLocal = local + back * t;
            Vector3 world = table.transform.TransformPoint(new Vector3(standLocal.x, 0, standLocal.y));
            world.y = table.transform.position.y;
            return world;
        }

        private IEnumerator WalkTo(Vector3 target, Vector3 faceDir)
        {
            if (figure == null) yield break;
            Vector3 from = figure.position;
            Quaternion fromRot = figure.rotation;
            Quaternion toRot = Quaternion.LookRotation(new Vector3(faceDir.x, 0, faceDir.z));
            float duration = Mathf.Clamp(Vector3.Distance(from, target) / 1.6f, 0.3f, walkTime * 2f);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / duration);
                // Rodea la mesa en vez de atravesarla: interpola en ángulo alrededor del centro.
                Vector3 c = table.transform.position;
                Vector3 a = from - c, b = target - c;
                float ra = new Vector2(a.x, a.z).magnitude, rb = new Vector2(b.x, b.z).magnitude;
                float ya = Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg, yb = Mathf.Atan2(b.x, b.z) * Mathf.Rad2Deg;
                float y = Mathf.LerpAngle(ya, yb, k);
                float r = Mathf.Lerp(ra, rb, k);
                Vector3 p = c + Quaternion.Euler(0, y, 0) * Vector3.forward * r;
                p.y = from.y;
                figure.position = p;
                figure.rotation = Quaternion.Slerp(fromRot, toRot, k);
                yield return null;
            }
            figure.position = target;
            figure.rotation = toRot;
        }

        private float Gaussian()
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            float g = (float)(System.Math.Sqrt(-2.0 * System.Math.Log(u1)) * System.Math.Sin(2.0 * System.Math.PI * u2));
            return Mathf.Clamp(g, -2.5f, 2.5f);
        }
    }
}
