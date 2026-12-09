using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Nivel 2 · El Armadillo: la bola blanca es un armadillo hecho bola.
    /// Después de cada tiro se despierta, se desenrolla, camina hasta otro punto libre del paño
    /// y se vuelve a enrollar: el siguiente tiro se juega desde donde haya decidido quedarse.
    /// (Si la blanca entró en tronera hay bola en mano y no se mueve.)
    /// </summary>
    public sealed class ArmadilloCueBall : LevelModifier
    {
        public BallSet balls;
        [Tooltip("Raíz del armadillo andando; su +Z es hacia donde mira la cabeza")]
        public Transform walker;
        public Animator animator;

        [Header("Paseo")]
        public float walkSpeed = 0.2f;
        [Tooltip("Velocidad (m/s) a la que el ciclo de Walk_Loop encaja con los pasos")]
        public float naturalWalkSpeed = 0.13f;
        public float minDistance = 0.25f;
        public float maxDistance = 0.65f;
        public float pocketClearance = 0.16f;

        [Header("Animaciones")]
        public string uncurlState = "RollOut";
        public string walkState = "Walk_Loop";
        public string curlState = "RollIntoBall";
        public float uncurlTime = 1.5f;
        public float curlTime = 1.97f;

        private static readonly string[] Messages =
        {
            "¡El armadillo se ha despertado!",
            "El armadillo se va a dar una vuelta...",
            "El armadillo no está a gusto ahí.",
            "¡La blanca tiene vida propia!",
        };

        public override string DisplayName => "Armadillo";

        private void Awake()
        {
            if (walker != null) walker.gameObject.SetActive(false);
        }

        /// <summary>
        /// Añade la rareza a la partida: la blanca toma el aspecto del armadillo enrollado y se crea el armadillo andando.
        /// </summary>
        public static ArmadilloCueBall Install(GameObject host, BallSet balls, GameObject walkerPrefab, GameObject ballVisual)
        {
            var mod = host.AddComponent<ArmadilloCueBall>();
            mod.balls = balls;
            var w = Instantiate(walkerPrefab, host.transform);
            w.SetActive(false);
            mod.walker = w.transform;
            mod.animator = w.GetComponentInChildren<Animator>(true);

            var cue = balls.Cue;
            var mf = cue.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = null;   // la bola blanca deja de verse; el armadillo ocupa su lugar
            var look = Instantiate(ballVisual, cue.transform);
            look.transform.localPosition = Vector3.zero;
            look.transform.localRotation = Quaternion.identity;
            cue.RefreshRenderers();

            var ctrl = mod.animator != null ? mod.animator.runtimeAnimatorController : null;
            if (ctrl != null)
                foreach (var c in ctrl.animationClips)
                {
                    if (c.name == "RollOut") mod.uncurlTime = c.length;
                    if (c.name == "RollIntoBall") mod.curlTime = c.length;
                }
            return mod;
        }

        public override IEnumerator AfterShot(TurnManager turns, ShotRecord record, ShotOutcome outcome)
        {
            var cue = balls.Cue;
            if (record.cueBallScratched || !cue.InPlay || walker == null) yield break;

            Vector3 start = cue.transform.position;
            if (!PickTarget(start, out Vector3 target)) yield break;

            turns.toast.Show(Messages[Random.Range(0, Messages.Length)], 2.5f);
            float r = TableGeometry.BallRadius;
            Vector3 dir = target - start; dir.y = 0; dir.Normalize();
            Vector3 from = start - Vector3.up * r, to = target - Vector3.up * r;

            cue.Park();
            walker.SetPositionAndRotation(from, Quaternion.LookRotation(dir));
            walker.gameObject.SetActive(true);

            animator.speed = 1f;
            animator.Play(uncurlState, 0, 0f);
            yield return new WaitForSeconds(uncurlTime);

            animator.Play(walkState, 0, 0f);
            animator.speed = walkSpeed / naturalWalkSpeed;
            float duration = Vector3.Distance(from, to) / walkSpeed;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                walker.position = Vector3.Lerp(from, to, t / duration);
                yield return null;
            }
            walker.position = to;

            animator.speed = 1f;
            animator.Play(curlState, 0, 0f);
            yield return new WaitForSeconds(curlTime);

            walker.gameObject.SetActive(false);
            cue.PlaceAt(target);
            cue.transform.rotation = Quaternion.LookRotation(dir);
        }

        /// <summary>Un punto libre del paño, lejos de las troneras, con el camino despejado de bolas.</summary>
        public bool PickTarget(Vector3 start, out Vector3 target)
        {
            var table = balls.table;
            float margin = 0.07f;
            for (int attempt = 0; attempt < 120; attempt++)
            {
                bool strict = attempt < 90;
                Vector2 mn = table.BoundsMin, mx = table.BoundsMax;
                var local = new Vector2(Random.Range(mn.x, mx.x), Random.Range(mn.y, mx.y));
                if (!table.IsInsidePlayArea(local, margin)) continue;
                Vector3 p = table.LocalToBallWorld(local);
                Vector3 d = p - start; d.y = 0;
                float dist = d.magnitude;
                if (dist < minDistance || (strict && dist > maxDistance)) continue;
                if (NearPocket(table, local)) continue;
                if (!balls.IsPositionFree(p, balls.Cue)) continue;
                if (strict && !PathClear(start, p)) continue;
                target = p;
                return true;
            }
            target = start;
            return false;
        }

        private bool NearPocket(TableGeometry table, Vector2 local)
        {
            foreach (var p in table.definition.pockets)
                if ((local - p.center).sqrMagnitude < pocketClearance * pocketClearance) return true;
            return false;
        }

        /// <summary>El armadillo (unos 5 cm de ancho) no pasa por encima de las bolas.</summary>
        private bool PathClear(Vector3 a, Vector3 b)
        {
            if (BillarLayers.ObstacleBetween(a, b, 0.03f)) return false;   // no atraviesa topes ni el molino
            Vector3 ab = b - a; ab.y = 0;
            float len = ab.magnitude;
            if (len < 1e-4f) return true;
            Vector3 dir = ab / len;
            float min = TableGeometry.BallRadius + 0.035f;
            foreach (var other in balls.InPlay())
            {
                if (other.IsCue) continue;
                Vector3 ap = other.transform.position - a; ap.y = 0;
                float t = Mathf.Clamp(Vector3.Dot(ap, dir), 0, len);
                if ((ap - dir * t).sqrMagnitude < min * min) return false;
            }
            return true;
        }
    }
}
