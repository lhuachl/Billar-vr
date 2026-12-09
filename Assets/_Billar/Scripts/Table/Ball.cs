using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Bola de billar. La física de choque la hace PhysX; aquí se añade la resistencia a la rodadura,
    /// la parada limpia y la captura en troneras (por posición, no por agujeros en el collider).
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class Ball : MonoBehaviour
    {
        public const float Mass = 0.17f;
        private const float StopSpeed = 0.012f;
        private const float StopSpin = 1.2f;

        [Range(0, 15)] public int number;

        public Rigidbody Body { get; private set; }
        public bool IsCue => number == 0;
        public bool Pocketed { get; private set; }
        public bool OffTable { get; private set; }
        public bool InPlay => !Pocketed && !OffTable && gameObject.activeSelf;
        public bool IsMoving => InPlay && !Body.isKinematic && (Body.linearVelocity.sqrMagnitude > StopSpeed * StopSpeed || Body.angularVelocity.sqrMagnitude > StopSpin * StopSpin);

        private TableGeometry table;
        private SphereCollider sphere;
        private Renderer[] renderers;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            sphere = GetComponent<SphereCollider>();
            renderers = GetComponentsInChildren<Renderer>(true);
            Body.mass = Mass;
            Body.linearDamping = 0f;
            Body.angularDamping = 0.05f;
            Body.maxAngularVelocity = 200f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.sleepThreshold = 0.0001f;
        }

        public void Init(TableGeometry geometry) => table = geometry;

        /// <summary>Vuelve a buscar los renderers (al cambiar el aspecto de la bola, p. ej. el armadillo).</summary>
        public void RefreshRenderers() => renderers = GetComponentsInChildren<Renderer>(true);

        /// <summary>
        /// Gancho para las rarezas: si devuelve true, la tronera no se traga la bola (p. ej. un portal la ha
        /// teletransportado). Lo asigna una rareza al empezar la partida y lo limpia al terminar.
        /// </summary>
        public static System.Func<Ball, int, bool> PocketInterceptor;

        /// <summary>Choque de una bola con una banda u obstáculo (los topes del pinball lo escuchan).</summary>
        public static event System.Action<Ball, Collider> ObstacleHit;

        private void FixedUpdate()
        {
            if (!InPlay || Body.isKinematic || table == null) return;

            Vector3 p = Body.position;
            int pocket = table.PocketAt(p);
            if (pocket >= 0 && p.y < table.FeltY + TableGeometry.BallRadius + 0.02f)
            {
                if (PocketInterceptor != null && PocketInterceptor(this, pocket)) return;
                StartCoroutine(SinkInto(pocket));
                return;
            }
            if (p.y < table.FeltY - 0.15f)
            {
                MarkOffTable();
                return;
            }

            bool onFelt = p.y < table.FeltY + TableGeometry.BallRadius + 0.004f;
            if (!onFelt) return;

            // Agua (minigolf): la bola se hunde y vuelve a colocarse; si es la blanca, cuenta como falta.
            if (table.InWater(p))
            {
                BillarAudio.Instance?.PlayPocket(p);
                MarkOffTable();
                return;
            }
            float decel = table.DecelAt(p);

            Vector3 v = Body.linearVelocity;
            Vector3 vh = new Vector3(v.x, 0, v.z);
            float speed = vh.magnitude;
            Vector3 w = Body.angularVelocity;

            if (speed < StopSpeed && w.sqrMagnitude < StopSpin * StopSpin)
            {
                Body.linearVelocity = new Vector3(0, Mathf.Min(v.y, 0), 0);
                Body.angularVelocity = Vector3.zero;
                return;
            }

            // Rodadura: se frena la velocidad y el giro en la misma proporción para no pelear con la fricción del paño.
            if (speed > 1e-4f)
            {
                float newSpeed = Mathf.Max(0, speed - decel * Time.fixedDeltaTime);
                float k = newSpeed / speed;
                Body.linearVelocity = vh * k + Vector3.up * v.y;
                Vector3 up = Vector3.up;
                Vector3 wVertical = Vector3.Project(w, up);
                Vector3 wRoll = w - wVertical;
                // El efecto lateral (giro vertical) se pierde más rápido.
                Body.angularVelocity = wRoll * k + wVertical * Mathf.Max(0, 1 - 1.8f * Time.fixedDeltaTime);
            }
            else
            {
                Body.angularVelocity = w * Mathf.Max(0, 1 - 3f * Time.fixedDeltaTime);
            }
        }

        private void OnCollisionEnter(Collision c)
        {
            float rel = c.relativeVelocity.magnitude;
            var other = c.collider.GetComponent<Ball>();
            if (other != null && (other.Frozen || Frozen))
            {
                // Una bola congelada es un bloque de hielo: cuenta como banda, no como bola tocada.
                if (!Frozen)
                {
                    ShotTracker.Instance?.ReportCushion(this);
                    BillarAudio.Instance?.PlayCushion(c.GetContact(0).point, rel);
                }
            }
            else if (other != null)
            {
                // Solo una de las dos bolas informa del choque.
                if (number < other.number)
                {
                    ShotTracker.Instance?.ReportBallContact(this, other);
                    BillarAudio.Instance?.PlayBallHit(c.GetContact(0).point, rel);
                }
            }
            else if (c.collider.GetComponent<Cushion>() != null)
            {
                ShotTracker.Instance?.ReportCushion(this);
                BillarAudio.Instance?.PlayCushion(c.GetContact(0).point, rel);
                ObstacleHit?.Invoke(this, c.collider);
            }
        }

        private IEnumerator SinkInto(int pocket)
        {
            Pocketed = true;
            Vector3 from = Body.position;
            Vector3 pocketCenter = table.PocketWorld(pocket);
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            sphere.enabled = false;
            ShotTracker.Instance?.ReportPocketed(this, pocket);
            BillarAudio.Instance?.PlayPocket(pocketCenter);

            Vector3 to = pocketCenter + Vector3.down * 0.12f;
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                float k = t / 0.25f;
                transform.position = Vector3.Lerp(from, to, k * k);
                yield return null;
            }
            Hide();
        }

        private void MarkOffTable()
        {
            OffTable = true;
            Body.isKinematic = true;
            sphere.enabled = false;
            ShotTracker.Instance?.ReportOffTable(this);
            Hide();
        }

        private void Hide()
        {
            foreach (var r in renderers) r.enabled = false;
        }

        /// <summary>Vuelve a poner la bola en juego en una posición.</summary>
        public void PlaceAt(Vector3 position)
        {
            StopAllCoroutines();
            Frozen = false;
            Pocketed = false;
            OffTable = false;
            gameObject.SetActive(true);
            foreach (var r in renderers) r.enabled = true;
            sphere.enabled = true;
            Body.isKinematic = false;
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.Sleep();
        }

        /// <summary>Quita la bola de la mesa sin animación (p. ej. la blanca mientras se coloca).</summary>
        public void Park()
        {
            StopAllCoroutines();
            Body.isKinematic = true;
            sphere.enabled = false;
            Hide();
        }

        /// <summary>Mueve la bola a otra posición conservando una velocidad (portales).</summary>
        public void TeleportTo(Vector3 position, Vector3 velocity)
        {
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = velocity;
            Body.WakeUp();
        }

        public bool Frozen { get; private set; }

        /// <summary>Congela la bola (queda quieta como un obstáculo) o la descongela.</summary>
        public void SetFrozen(bool frozen)
        {
            if (!InPlay) return;
            Frozen = frozen;
            if (!Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
            Body.isKinematic = frozen;
            if (!frozen) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
        }

        public void ForceStop()
        {
            if (Body.isKinematic) return;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }
    }
}
