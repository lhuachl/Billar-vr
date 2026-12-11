using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Geometría de la mesa en juego, sacada de su <see cref="TableDefinition"/>: contorno (rectángulo, círculo o
    /// polígono), troneras, puntos de saque y zonas especiales. Trabaja en el espacio local de la mesa (x, z).
    /// </summary>
    public sealed class TableGeometry : MonoBehaviour
    {
        public const float BallRadius = 0.028575f; // 2 1/4"

        public TableDefinition definition;

        /// <summary>Deceleración por rodadura actual (el hielo la cambia en tiempo de juego).</summary>
        public float RollDecel { get; set; }

        private Vector2[] poly;   // contorno en sentido antihorario
        private TableDefinition polyFor;   // definición con la que se calculó (si cambia, se recalcula)
        private Vector2 boundsMin, boundsMax;

        public float FeltHeight => definition.feltHeight;
        public float FeltY => transform.position.y + definition.feltHeight * transform.lossyScale.y;
        public Vector3 Center => transform.TransformPoint(new Vector3(0, definition.feltHeight, 0));
        public Vector3 HeadSpot => LocalToBallWorld(definition.headSpot);
        public Vector3 FootSpot => LocalToBallWorld(definition.footSpot);
        /// <summary>Eje principal de la mesa: de la cabecera al pie.</summary>
        public Vector3 LongAxis
        {
            get
            {
                Vector2 d = definition.footSpot - definition.headSpot;
                if (d.sqrMagnitude < 1e-6f) d = Vector2.right;
                return transform.TransformDirection(new Vector3(d.x, 0, d.y)).normalized;
            }
        }
        public Vector2 BoundsMin { get { EnsurePoly(); return boundsMin; } }
        public Vector2 BoundsMax { get { EnsurePoly(); return boundsMax; } }
        public Vector2[] Contour { get { EnsurePoly(); return poly; } }
        public int PocketCount => definition.pockets.Length;

        private void Awake()
        {
            RollDecel = definition != null ? definition.rollDecel : 0.16f;
            EnsurePoly();
        }

        private void EnsurePoly()
        {
            if (poly != null && poly.Length > 0 && polyFor == definition) return;
            polyFor = definition;
            poly = BuildContour(definition);
            boundsMin = new Vector2(float.MaxValue, float.MaxValue);
            boundsMax = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in poly) { boundsMin = Vector2.Min(boundsMin, p); boundsMax = Vector2.Max(boundsMax, p); }
        }

        /// <summary>Contorno como polígono antihorario (el círculo se aproxima con 96 lados).</summary>
        public static Vector2[] BuildContour(TableDefinition def)
        {
            switch (def.shape)
            {
                case TableDefinition.Shape.Rectangle:
                    return new[]
                    {
                        new Vector2(-def.halfLength, -def.halfWidth), new Vector2(def.halfLength, -def.halfWidth),
                        new Vector2(def.halfLength, def.halfWidth), new Vector2(-def.halfLength, def.halfWidth),
                    };
                case TableDefinition.Shape.Circle:
                {
                    const int n = 96;
                    var pts = new Vector2[n];
                    for (int i = 0; i < n; i++)
                    {
                        float a = 2 * Mathf.PI * i / n;
                        pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * def.radius;
                    }
                    return pts;
                }
                default:
                {
                    var pts = (Vector2[])def.contour.Clone();
                    if (SignedArea(pts) < 0) System.Array.Reverse(pts);
                    return pts;
                }
            }
        }

        public static float SignedArea(Vector2[] p)
        {
            float a = 0;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 u = p[i], v = p[(i + 1) % p.Length];
                a += u.x * v.y - v.x * u.y;
            }
            return a * 0.5f;
        }

        public static bool PointInPolygon(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y))
                    inside = !inside;
            }
            return inside;
        }

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-9f));
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Distancia del punto al borde del contorno (positiva dentro de la mesa, negativa fuera).</summary>
        public float SignedDistanceToEdge(Vector2 p)
        {
            EnsurePoly();
            float d = float.MaxValue;
            for (int i = 0; i < poly.Length; i++) d = Mathf.Min(d, DistanceToSegment(p, poly[i], poly[(i + 1) % poly.Length]));
            return PointInPolygon(poly, p) ? d : -d;
        }

        // ------------------------------------------------------------------ Coordenadas

        /// <summary>Punto local XZ (sobre el paño) → posición mundial del centro de una bola.</summary>
        public Vector3 LocalToBallWorld(Vector2 p) => transform.TransformPoint(new Vector3(p.x, definition.feltHeight + BallRadius, p.y));

        public Vector2 WorldToLocal2D(Vector3 w)
        {
            var l = transform.InverseTransformPoint(w);
            return new Vector2(l.x, l.z);
        }

        public Vector3 LocalDirToWorld(Vector2 d) => transform.TransformDirection(new Vector3(d.x, 0, d.y));

        // ------------------------------------------------------------------ Zona de juego

        /// <summary>¿Un centro de bola en esta posición local está dentro de la zona jugable (con margen)?</summary>
        public bool IsInsidePlayArea(Vector2 local, float margin = 0f) => SignedDistanceToEdge(local) >= BallRadius + margin;

        // ------------------------------------------------------------------ Troneras

        public Vector3 PocketWorld(int i) => LocalToBallWorld(definition.pockets[i].center);
        public float PocketRadius(int i) => definition.pockets[i].radius;
        public float PocketEntryLimit(int i) => definition.pockets[i].entryLimit;
        public Vector3 PocketOutward(int i) => LocalDirToWorld(definition.pockets[i].outward).normalized;

        /// <summary>
        /// Troneras abiertas según la rareza activa (troneras lunares: solo las despiertas). La IA solo apunta a las abiertas.
        /// </summary>
        public System.Func<int, bool> PocketOpenFilter;
        public bool IsPocketOpen(int i) => PocketOpenFilter == null || PocketOpenFilter(i);

        /// <summary>Punto al que apuntar para meter una bola: algo hacia dentro del centro de la tronera.</summary>
        public Vector3 PocketAimPoint(int i)
        {
            var p = definition.pockets[i];
            return LocalToBallWorld(p.center - p.outward.normalized * (p.radius * 0.55f));
        }

        /// <summary>¿El centro de la bola está en la boca de una tronera (o fuera del contorno, por un hueco)?</summary>
        public int PocketAt(Vector3 ballWorld)
        {
            var p = WorldToLocal2D(ballWorld);
            var pockets = definition.pockets;
            for (int i = 0; i < pockets.Length; i++)
                if ((p - pockets[i].center).sqrMagnitude < pockets[i].radius * pockets[i].radius) return i;
            if (SignedDistanceToEdge(p) < -0.005f) return NearestPocket(p);
            return -1;
        }

        public int NearestPocket(Vector2 local)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < definition.pockets.Length; i++)
            {
                float d = (local - definition.pockets[i].center).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ Zonas especiales

        public bool InWater(Vector3 world)
        {
            var p = WorldToLocal2D(world);
            foreach (var e in definition.water) if (e.Contains(p)) return true;
            return false;
        }

        public bool InSand(Vector3 world)
        {
            var p = WorldToLocal2D(world);
            foreach (var e in definition.sand) if (e.Contains(p)) return true;
            return false;
        }

        /// <summary>Deceleración de rodadura en este punto (la arena frena mucho más).</summary>
        public float DecelAt(Vector3 world) => InSand(world) ? RollDecel * definition.sandDecelFactor : RollDecel;

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (definition == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            float y = definition.feltHeight + BallRadius;
            var c = BuildContour(definition);
            Gizmos.color = Color.yellow;
            for (int i = 0; i < c.Length; i++)
                Gizmos.DrawLine(new Vector3(c[i].x, y, c[i].y), new Vector3(c[(i + 1) % c.Length].x, y, c[(i + 1) % c.Length].y));
            Gizmos.color = Color.red;
            foreach (var p in definition.pockets) Gizmos.DrawWireSphere(new Vector3(p.center.x, definition.feltHeight, p.center.y), p.radius);
        }
#endif
    }
}
