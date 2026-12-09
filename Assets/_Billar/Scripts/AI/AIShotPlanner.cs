using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    public struct AIShot
    {
        public Vector3 direction;
        public float power;
        public Vector2 spin;
        public float score;
        public int target;
        public int pocket;
        public bool safety;
    }

    /// <summary>
    /// Busca el mejor tiro con la técnica de la "bola fantasma": para cada bola objetivo y tronera,
    /// calcula dónde debe estar la blanca al contactar, comprueba que los caminos estén libres
    /// y puntúa por ángulo de corte y distancias. Geometría analítica, sin raycasts.
    /// </summary>
    public sealed class AIShotPlanner
    {
        private readonly TableGeometry table;
        private readonly BallSet balls;
        private readonly CueStrike strike;
        private const float R = TableGeometry.BallRadius;

        public float maxCutAngle = 76f;
        /// <summary>Velocidad extra con la que debe llegar la bola a la tronera (m/s).</summary>
        public float arriveSpeed = 0.65f;
        /// <summary>Factor por pérdidas (deslizamiento inicial, choque).</summary>
        public float speedFactor = 1.65f;

        public AIShotPlanner(TableGeometry table, BallSet balls, CueStrike strike)
        {
            this.table = table;
            this.balls = balls;
            this.strike = strike;
        }

        public AIShot PlanBreak(Vector3 cuePos)
        {
            Vector3 apex = table.FootSpot;
            var b1 = balls.Get(1);
            if (b1 != null && b1.InPlay) apex = b1.transform.position;
            Vector3 dir = Flat(apex - cuePos);
            return new AIShot { direction = dir, power = 1f, score = 1f, target = 1, pocket = -1 };
        }

        /// <summary>Todos los tiros posibles ordenados de mejor a peor (al menos uno, aunque sea de seguridad).</summary>
        public List<AIShot> Candidates(Vector3 cuePos, List<int> targets)
        {
            var list = new List<AIShot>();
            foreach (int n in targets)
            {
                var tb = balls.Get(n);
                if (tb == null || !tb.InPlay || tb.Frozen) continue;
                for (int p = 0; p < table.PocketCount; p++)
                {
                    if (!table.IsPocketOpen(p)) continue;
                    if (TryPocketShot(cuePos, tb, p, out var shot)) list.Add(shot);
                }
            }
            if (list.Count == 0) list.Add(SafetyShot(cuePos, targets));
            list.Sort((a, b) => b.score.CompareTo(a.score));
            return list;
        }

        private bool TryPocketShot(Vector3 cuePos, Ball target, int pocket, out AIShot shot)
        {
            shot = default;
            Vector3 T = target.transform.position;
            Vector3 P = table.PocketAimPoint(pocket);
            Vector3 dirTP = Flat(P - T);
            float dTP = Dist(T, P);

            // Ángulo de entrada a la tronera.
            float entry = Vector3.Angle(dirTP, table.PocketOutward(pocket));
            float limit = table.PocketEntryLimit(pocket);
            if (entry > limit) return false;

            Vector3 G = T - dirTP * (2f * R);
            Vector3 dirCG = Flat(G - cuePos);
            float dCG = Dist(cuePos, G);
            if (dCG < 0.01f) return false;
            float cut = Vector3.Angle(dirCG, dirTP);
            if (cut > maxCutAngle) return false;
            if (!table.IsInsidePlayArea(table.WorldToLocal2D(G), -0.002f)) return false;

            if (!PathClear(cuePos, G, target)) return false;
            if (!PathClear(T, P, target)) return false;

            float cosCut = Mathf.Cos(cut * Mathf.Deg2Rad);
            float score = cosCut * cosCut / (1f + 0.55f * dCG + 0.75f * dTP);
            // Troneras en un lado recto (laterales): penalizar las entradas muy de lado.
            if (limit >= 55f) score *= Mathf.Lerp(1f, 0.6f, entry / limit);

            // Velocidad: la bola objetivo debe llegar a la tronera con algo de sobra.
            float a = table.RollDecel;
            float vObj = Mathf.Sqrt(2f * a * dTP) + arriveSpeed;
            float vContact = vObj / (Mathf.Max(cosCut, 0.3f) * 0.95f);
            float v0 = Mathf.Sqrt(vContact * vContact + 2f * a * dCG) * speedFactor;
            v0 = Mathf.Clamp(v0, 0.7f, strike.maxSpeed * 0.8f);

            // Tiros casi rectos: un poco de retroceso para no meter la blanca detrás.
            Vector2 spin = cut < 10f ? new Vector2(0, -0.35f) : Vector2.zero;

            shot = new AIShot
            {
                direction = dirCG,
                power = strike.SpeedToPower(v0),
                spin = spin,
                score = score,
                target = target.number,
                pocket = pocket,
            };
            return true;
        }

        /// <summary>Sin tiro limpio: tocar la bola propia más accesible con fuerza media (para que haya banda).</summary>
        private AIShot SafetyShot(Vector3 cuePos, List<int> targets)
        {
            AIShot best = default;
            best.score = -1f;
            foreach (int n in targets)
            {
                var tb = balls.Get(n);
                if (tb == null || !tb.InPlay || tb.Frozen) continue;
                Vector3 T = tb.transform.position;
                bool clear = PathClear(cuePos, T, tb);
                float d = Dist(cuePos, T);
                float score = (clear ? 0.05f : 0.001f) / (1f + d);
                if (score > best.score)
                {
                    best = new AIShot
                    {
                        direction = Flat(T - cuePos),
                        power = strike.SpeedToPower(Mathf.Clamp(1.6f + d, 1.8f, 3.5f)),
                        score = score,
                        target = n,
                        pocket = -1,
                        safety = true,
                    };
                }
            }
            if (best.score < 0f) best = new AIShot { direction = Flat(table.Center - cuePos), power = 0.4f, safety = true, target = -1, pocket = -1 };
            return best;
        }

        /// <summary>Elige dónde poner la blanca con bola en mano: detrás de la bola fantasma del mejor tiro recto.</summary>
        public Vector3 ChooseCueBallPosition(List<int> targets)
        {
            Vector3 bestPos = table.HeadSpot;
            float bestScore = float.MinValue;
            var cue = balls.Cue;

            void Consider(Vector3 pos)
            {
                if (!balls.IsPositionFree(pos, cue)) return;
                var c = Candidates(pos, targets);
                float s = c.Count > 0 ? c[0].score : -1f;
                if (s > bestScore) { bestScore = s; bestPos = pos; }
            }

            foreach (int n in targets)
            {
                var tb = balls.Get(n);
                if (tb == null || !tb.InPlay || tb.Frozen) continue;
                Vector3 T = tb.transform.position;
                for (int p = 0; p < table.PocketCount; p++)
                {
                    if (!table.IsPocketOpen(p)) continue;
                    Vector3 dirTP = Flat(table.PocketAimPoint(p) - T);
                    foreach (float back in new[] { 0.25f, 0.4f, 0.6f })
                        Consider(T - dirTP * (2f * R + back));
                }
            }
            Vector2 mn = table.BoundsMin, mx = table.BoundsMax;
            for (float x = mn.x; x <= mx.x; x += 0.25f)
                for (float z = mn.y; z <= mx.y; z += 0.2f)
                    if (table.IsInsidePlayArea(new Vector2(x, z), 0.02f))
                        Consider(table.LocalToBallWorld(new Vector2(x, z)));
            return bestPos;
        }

        /// <summary>¿Puede pasar una bola de a a b sin chocar con otras (salvo ignore y la blanca)?</summary>
        private bool PathClear(Vector3 a, Vector3 b, Ball ignore)
        {
            if (BillarLayers.ObstacleBetween(a, b, R * 0.95f)) return false;   // topes, molino, faro, troncos...
            Vector3 ab = b - a; ab.y = 0;
            float len = ab.magnitude;
            if (len < 1e-4f) return true;
            Vector3 dir = ab / len;
            float min = 2f * R - 0.001f;
            foreach (var other in balls.InPlay())
            {
                if (other == ignore || other.IsCue) continue;
                Vector3 ap = other.transform.position - a; ap.y = 0;
                float t = Mathf.Clamp(Vector3.Dot(ap, dir), 0, len);
                Vector3 closest = dir * t;
                if ((ap - closest).sqrMagnitude < min * min) return false;
            }
            return true;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0; return v.normalized; }
        private static float Dist(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    }
}
