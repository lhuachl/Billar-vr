using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Bolas congeladas»: cada pocos turnos una bola se queda atrapada en un bloque de hielo y hace de
    /// obstáculo (rebota como una banda) hasta que se descongela. Nunca se congela la 8 ni la blanca, ni se
    /// deja a un jugador sin bolas a las que tirar.
    /// </summary>
    public sealed class FrozenBalls : LevelModifier
    {
        public override string DisplayName => "Bolas congeladas";

        public int everyTurns = 3;
        public int durationTurns = 2;
        public GameObject iceBlockPrefab;
        public PhysicsMaterial iceMaterial;

        private BallSet balls;
        private Toast toast;
        private int turnCount;
        private bool active;

        private sealed class Frozen
        {
            public Ball ball;
            public GameObject block;
            public int thawAt;
        }

        private readonly List<Frozen> frozen = new List<Frozen>();

        public void Init(BallSet set, Toast messages, GameObject prefab)
        {
            balls = set;
            toast = messages;
            iceBlockPrefab = prefab;
        }

        public override void OnMatchStart(TurnManager turns)
        {
            active = true;
            turnCount = 0;
        }

        public override void OnMatchEnd(TurnManager turns)
        {
            active = false;
            for (int i = frozen.Count - 1; i >= 0; i--) Thaw(frozen[i], false);
            frozen.Clear();
        }

        public override IEnumerator BeforeTurn(TurnManager turns, int player)
        {
            if (!active || turns.Rules.IsBreak) yield break;
            turnCount++;
            for (int i = frozen.Count - 1; i >= 0; i--)
            {
                if (turnCount < frozen[i].thawAt) continue;
                Thaw(frozen[i], true);
                frozen.RemoveAt(i);
                yield return new WaitForSeconds(0.4f);
            }
            if (turnCount % Mathf.Max(1, everyTurns) == 0)
            {
                var ball = PickBall(turns.Rules);
                if (ball != null)
                {
                    Freeze(ball);
                    if (toast != null) toast.Show("¡Brrr! La bola " + ball.number + " se ha congelado: ahora es un bloque de hielo", 3f);
                    yield return new WaitForSeconds(1.2f);
                }
            }
        }

        private Ball PickBall(GameRules rules)
        {
            var candidates = new List<Ball>();
            for (int n = 1; n <= 15; n++)
            {
                if (n == 8) continue;
                var b = balls.Get(n);
                if (b == null || !b.InPlay || b.Frozen || b.IsMoving) continue;
                if (!LeavesEnoughTargets(rules, n)) continue;
                candidates.Add(b);
            }
            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }

        /// <summary>Tras congelar la bola n, cada jugador debe conservar al menos 2 bolas suyas libres.</summary>
        private bool LeavesEnoughTargets(GameRules rules, int n)
        {
            for (int p = 0; p < 2; p++)
            {
                var targets = rules.TargetBalls(p);
                if (!targets.Contains(n)) continue;
                int free = 0;
                foreach (int t in targets)
                {
                    if (t == n || t == 8) continue;
                    var b = balls.Get(t);
                    if (b != null && b.InPlay && !b.Frozen) free++;
                }
                if (free < 2) return false;
            }
            return true;
        }

        private void Freeze(Ball ball)
        {
            ball.SetFrozen(true);
            var pos = ball.transform.position;
            GameObject block;
            if (iceBlockPrefab != null)
                block = Instantiate(iceBlockPrefab, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            else
            {
                block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(block.GetComponent<Collider>());
                block.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                block.transform.localScale = Vector3.one * 0.075f;
            }
            block.name = "BloqueHielo_" + ball.number;
            // Colisión propia: una caja algo mayor que la bola que actúa como banda.
            if (block.GetComponent<Collider>() == null)
            {
                var box = block.AddComponent<BoxCollider>();
                box.size = new Vector3(0.074f, 0.07f, 0.074f) / Mathf.Max(0.0001f, block.transform.lossyScale.x);
                box.sharedMaterial = iceMaterial;
            }
            if (block.GetComponent<Cushion>() == null) block.AddComponent<Cushion>();
            int layer = LayerMask.NameToLayer(BillarLayers.ObstacleName);
            if (layer >= 0) block.layer = layer;
            frozen.Add(new Frozen { ball = ball, block = block, thawAt = turnCount + durationTurns });
            BillarAudio.Instance?.PlayIce(pos);
            StartCoroutine(Grow(block.transform));
        }

        private static IEnumerator Grow(Transform t)
        {
            Vector3 full = t.localScale;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.35f)
            {
                if (t == null) yield break;
                float e = 1f - (1f - k) * (1f - k);
                t.localScale = full * Mathf.Lerp(0.2f, 1f, e);
                yield return null;
            }
            if (t != null) t.localScale = full;
        }

        private void Thaw(Frozen f, bool announce)
        {
            if (f.block != null) Destroy(f.block);
            if (f.ball != null && f.ball.Frozen)
            {
                f.ball.SetFrozen(false);
                if (announce)
                {
                    BillarAudio.Instance?.PlayIce(f.ball.transform.position);
                    if (toast != null) toast.Show("La bola " + f.ball.number + " se ha descongelado", 2f);
                }
            }
        }
    }
}
