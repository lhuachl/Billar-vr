using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>Las 16 bolas: colocación en triángulo, consultas y recolocación.</summary>
    public sealed class BallSet : MonoBehaviour
    {
        public TableGeometry table;
        public Ball[] balls = new Ball[16]; // índice = número de bola

        // Triángulo estándar de bola 8: la 8 en el centro, una lisa y una rayada en las esquinas traseras.
        private static readonly int[][] RackRows =
        {
            new[] { 1 },
            new[] { 9, 2 },
            new[] { 10, 8, 3 },
            new[] { 11, 4, 12, 5 },
            new[] { 6, 13, 14, 7, 15 },
        };

        public Ball Cue => balls[0];
        public Ball Get(int n) => balls[n];

        private void Awake()
        {
            foreach (var b in balls) if (b != null) b.Init(table);
        }

        public IEnumerable<Ball> InPlay()
        {
            foreach (var b in balls) if (b != null && b.InPlay) yield return b;
        }

        public bool AnyMoving()
        {
            foreach (var b in balls) if (b != null && b.IsMoving) return true;
            return false;
        }

        public void ForceStopAll()
        {
            foreach (var b in balls) if (b != null && b.InPlay) b.ForceStop();
        }

        /// <summary>Asigna la mesa en juego (la pone el MatchBootstrap al instanciar la mesa del nivel).</summary>
        public void SetTable(TableGeometry geometry)
        {
            table = geometry;
            foreach (var b in balls) if (b != null) b.Init(table);
        }

        /// <summary>Posiciones locales del triángulo según el punto de pie y la dirección de la mesa.</summary>
        public static Vector2[] RackLayout(TableDefinition def)
        {
            var result = new Vector2[16];
            float d = TableGeometry.BallRadius * 2f + 0.0004f;
            float rowStep = d * Mathf.Sqrt(3f) * 0.5f;
            Vector2 dir = def.rackDirection.sqrMagnitude > 0.01f ? def.rackDirection.normalized : Vector2.right;
            Vector2 side = new Vector2(-dir.y, dir.x);
            for (int row = 0; row < RackRows.Length; row++)
            {
                int count = RackRows[row].Length;
                for (int i = 0; i < count; i++)
                    result[RackRows[row][i]] = def.footSpot + dir * (row * rowStep) + side * ((i - (count - 1) * 0.5f) * d);
            }
            result[0] = def.headSpot;
            return result;
        }

        public void Rack()
        {
            var layout = RackLayout(table.definition);
            for (int n = 0; n <= 15; n++) balls[n].PlaceAt(table.LocalToBallWorld(layout[n]));
        }

        /// <summary>Desafíos: blanca y bolas en sus sitios; las demás fuera de la mesa.</summary>
        public void Arrange(ChallengeDefinition c)
        {
            for (int n = 1; n <= 15; n++) balls[n].gameObject.SetActive(false);
            balls[0].PlaceAt(table.LocalToBallWorld(c.cue));
            foreach (var s in c.balls) balls[s.number].PlaceAt(table.LocalToBallWorld(s.pos));
        }

        /// <summary>¿Cabe una bola aquí sin solaparse con otras, sin salirse del paño y sin meterse en un obstáculo?</summary>
        public bool IsPositionFree(Vector3 world, Ball ignore = null)
        {
            var local = table.WorldToLocal2D(world);
            if (!table.IsInsidePlayArea(local, 0.002f)) return false;
            if (table.PocketAt(world) >= 0) return false;
            if (InsideObstacle(world)) return false;
            float min = TableGeometry.BallRadius * 2f + 0.002f;
            foreach (var b in balls)
            {
                if (b == null || b == ignore || !b.InPlay) continue;
                Vector3 delta = b.transform.position - world;
                delta.y = 0;
                if (delta.sqrMagnitude < min * min) return false;
            }
            return true;
        }

        /// <summary>Coloca una bola en el punto del pie o, si está ocupado, en el primer hueco libre en la línea de la mesa.</summary>
        public void Respot(Ball ball)
        {
            var def = table.definition;
            Vector2 start = def.footSpot;
            Vector2 dir = def.rackDirection.sqrMagnitude > 0.01f ? def.rackDirection.normalized : Vector2.right;
            for (float dx = 0; dx < 2.5f; dx += 0.01f)
            {
                foreach (float sign in new[] { 1f, -1f })
                {
                    var w = table.LocalToBallWorld(start + dir * (dx * sign));
                    if (IsPositionFree(w, ball)) { ball.PlaceAt(w); return; }
                }
            }
            // Mesa muy llena: cualquier hueco libre.
            var free = FindFreeSpot(ball);
            ball.PlaceAt(free ?? table.FootSpot);
        }

        /// <summary>
        /// ¿La bola tocaría un obstáculo (topes, molino, isla...)? Además del solape, se mira hacia abajo desde
        /// arriba: una bola metida entera dentro de una malla cóncava no toca ningún triángulo.
        /// </summary>
        public static bool InsideObstacle(Vector3 world)
        {
            int mask = BillarLayers.ObstacleMask;
            if (mask == 0) return false;
            float r = TableGeometry.BallRadius;
            if (Physics.CheckSphere(world, r + 0.002f, mask, QueryTriggerInteraction.Ignore)) return true;
            const float above = 0.4f;
            return Physics.Raycast(world + Vector3.up * above, Vector3.down, above - r, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Un punto libre cualquiera de la zona de juego (rejilla de 4 cm), o null si no hay.</summary>
        public Vector3? FindFreeSpot(Ball ignore = null, float margin = 0.01f)
        {
            Vector2 mn = table.BoundsMin, mx = table.BoundsMax;
            for (float x = mn.x; x <= mx.x; x += 0.04f)
                for (float z = mn.y; z <= mx.y; z += 0.04f)
                {
                    var local = new Vector2(x, z);
                    if (!table.IsInsidePlayArea(local, margin)) continue;
                    var w = table.LocalToBallWorld(local);
                    if (IsPositionFree(w, ignore)) return w;
                }
            return null;
        }
    }
}
