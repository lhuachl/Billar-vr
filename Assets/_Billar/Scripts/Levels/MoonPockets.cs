using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Troneras lunares»: solo 2 troneras están despiertas (brillan en violeta) y cambian con cada
    /// turno, como fases de la luna. Las dormidas son portales: escupen la bola por otra tronera, hacia dentro.
    /// Los cristales de amatista del modelo (si los hay) se encienden junto a su tronera.
    /// </summary>
    public sealed class MoonPockets : LevelModifier
    {
        public override string DisplayName => "Troneras lunares";

        public int awakeCount = 2;
        public Color awakeColor = new Color(0.75f, 0.35f, 1f);
        public Color sleepColor = new Color(0.25f, 0.35f, 0.8f);

        /// <summary>Portales usados en el tiro actual (los desafíos lo usan).</summary>
        public static int PortalsThisShot;

        private TableGeometry table;
        private BallSet balls;
        private Scoreboard[] boards = new Scoreboard[0];
        private bool[] awake;
        private Light[] lights;
        private List<Material>[] crystalMats;
        private int phase;
        private bool active;
        private readonly Dictionary<Ball, float> lastPortal = new Dictionary<Ball, float>();

        public void Init(TableGeometry geometry, BallSet set, Scoreboard[] scoreboards)
        {
            table = geometry;
            balls = set;
            if (scoreboards != null) boards = scoreboards;
        }

        public bool IsAwake(int pocket) => awake == null || (pocket >= 0 && pocket < awake.Length && awake[pocket]);

        /// <summary>Troneras despiertas en una fase (repartidas lo más separadas posible).</summary>
        public static bool[] AwakeFor(int pocketCount, int phase, int count)
        {
            var result = new bool[pocketCount];
            if (pocketCount == 0) return result;
            count = Mathf.Clamp(count, 1, pocketCount);
            int start = ((phase % pocketCount) + pocketCount) % pocketCount;
            for (int k = 0; k < count; k++)
                result[(start + Mathf.RoundToInt(k * pocketCount / (float)count)) % pocketCount] = true;
            return result;
        }

        public override void OnMatchStart(TurnManager turns)
        {
            if (active || table == null) return;
            active = true;
            if (lights == null) BuildVisuals();
            foreach (var l in lights) l.enabled = true;
            table.PocketOpenFilter = IsAwake;
            Ball.PocketInterceptor = Intercept;
            if (turns != null) turns.TurnStarted += OnTurn;
            phase = Random.Range(0, table.PocketCount);
            ApplyPhase();
        }

        public override void OnMatchEnd(TurnManager turns)
        {
            if (!active) return;
            active = false;
            if (table != null) table.PocketOpenFilter = null;
            Ball.PocketInterceptor = null;
            if (turns != null) turns.TurnStarted -= OnTurn;
            awake = null;
            if (lights != null) foreach (var l in lights) if (l != null) l.enabled = false;
            SetCrystals(null);
        }

        // Si la escena se descarga sin OnMatchEnd (orden de destrucción), que no quede el portal enganchado a Ball.
        private void OnDestroy()
        {
            if (Ball.PocketInterceptor != null && ReferenceEquals(Ball.PocketInterceptor.Target, this)) Ball.PocketInterceptor = null;
        }

        private void OnTurn(int player) => PortalsThisShot = 0;

        public override IEnumerator BeforeTurn(TurnManager turns, int player)
        {
            if (!active || turns.Rules.IsBreak) yield break;
            phase++;
            ApplyPhase();
            yield return new WaitForSeconds(0.5f);
        }

        private void ApplyPhase()
        {
            awake = AwakeFor(table.PocketCount, phase, awakeCount);
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].color = awake[i] ? awakeColor : sleepColor;
                lights[i].intensity = awake[i] ? 2.2f : 0.35f;
                lights[i].range = awake[i] ? 0.5f : 0.25f;
            }
            SetCrystals(awake);
            string msg = "Luna: brillan las troneras " + Names();
            foreach (var b in boards) if (b != null) b.SetFooterMessage(msg);
            BillarAudio.Instance?.PlayPortal(table.Center);
        }

        private string Names()
        {
            var list = new List<string>();
            for (int i = 0; i < awake.Length; i++) if (awake[i]) list.Add((i + 1).ToString());
            return string.Join(" y ", list);
        }

        private void BuildVisuals()
        {
            int n = table.PocketCount;
            lights = new Light[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("LuzLunar_" + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.position = table.PocketWorld(i) + Vector3.up * 0.1f - table.PocketOutward(i) * 0.03f;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.enabled = false;
                lights[i] = l;
            }
            // Cristales de amatista del modelo: cada pieza se asocia a la tronera más cercana.
            crystalMats = new List<Material>[n];
            for (int i = 0; i < n; i++) crystalMats[i] = new List<Material>();
            foreach (var r in table.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                int idx = -1;
                for (int k = 0; k < shared.Length; k++)
                    if (shared[k] != null && shared[k].name.Contains("Amatista")) idx = k;
                if (idx < 0) continue;
                // Solo piezas pequeñas (un cristal por punta), no la mesa entera.
                if (r.bounds.size.magnitude > 0.5f) continue;
                int pocket = table.NearestPocket(table.WorldToLocal2D(r.bounds.center));
                var mat = r.materials[idx];
                mat.EnableKeyword("_EMISSION");
                crystalMats[pocket].Add(mat);
            }
        }

        private void SetCrystals(bool[] on)
        {
            if (crystalMats == null) return;
            for (int i = 0; i < crystalMats.Length; i++)
                foreach (var m in crystalMats[i])
                    if (m != null) m.SetColor("_EmissionColor", on != null && on[i] ? awakeColor * 2.2f : Color.black);
        }

        /// <summary>Gancho de Ball: true si la tronera estaba dormida y la bola ha salido por un portal.</summary>
        private bool Intercept(Ball ball, int pocket)
        {
            if (!active || IsAwake(pocket)) return false;
            if (lastPortal.TryGetValue(ball, out float t) && Time.time - t < 0.15f) return true;

            Vector3 v = ball.Body.linearVelocity;
            float speed = Mathf.Max(new Vector3(v.x, 0, v.z).magnitude * 0.85f, 0.45f);
            var exits = new List<int>();
            for (int i = 0; i < table.PocketCount; i++) if (i != pocket) exits.Add(i);
            // Orden aleatorio, primero las dormidas (de portal a portal).
            for (int i = exits.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (exits[i], exits[j]) = (exits[j], exits[i]); }
            exits.Sort((a, b) => (IsAwake(a) ? 1 : 0) - (IsAwake(b) ? 1 : 0));
            foreach (int exit in exits)
            {
                Vector3 inward = -table.PocketOutward(exit);
                Vector3 pos = table.PocketWorld(exit) + inward * (table.PocketRadius(exit) + TableGeometry.BallRadius * 2.4f);
                if (!table.IsInsidePlayArea(table.WorldToLocal2D(pos))) continue;
                if (!balls.IsPositionFree(pos, ball)) continue;
                Vector3 from = ball.transform.position;
                ball.TeleportTo(pos, inward * speed);
                lastPortal[ball] = Time.time;
                PortalsThisShot++;
                Debug.Log($"[Billar] Portal: bola {ball.number}, tronera {pocket + 1} → {exit + 1}");
                BillarAudio.Instance?.PlayPortal(from);
                BillarAudio.Instance?.PlayPortal(pos);
                StartCoroutine(Pulse(pocket));
                StartCoroutine(Pulse(exit));
                return true;
            }
            return false;   // sin salida libre: la tronera se la traga
        }

        private IEnumerator Pulse(int i)
        {
            var l = lights[i];
            float baseI = l.intensity;
            Color baseC = l.color;
            l.color = Color.white;
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                if (l == null) yield break;
                l.intensity = Mathf.Lerp(4f, baseI, t / 0.4f);
                yield return null;
            }
            if (l == null || !active) yield break;
            l.color = awake != null && awake[i] ? awakeColor : sleepColor;
            l.intensity = awake != null && awake[i] ? 2.2f : 0.35f;
        }
    }
}
