using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// La banda de Kanjo (Gran Final). Mientras Kanjo baja del deportivo, sus dos colegas entran por el boquete
    /// y aparcan con las luces de bajos encendidas (<see cref="Arrive"/>, lo lanza <see cref="KanjoEntrance"/>).
    /// A mitad de partida, una vez, uno de ellos sale derrapando y embiste la cabecera de la mesa: las bolas se
    /// sacuden hacia el otro lado. La cámara no se mueve (comodidad en VR): se lleva al jugador a un lateral, el
    /// golpe se nota en el mando y las troneras no se tragan nada durante la sacudida.
    /// </summary>
    public sealed class KanjoCrew : LevelModifier
    {
        public override string DisplayName => "La banda de Kanjo";

        [Tooltip("Coches de la banda, ya en su sitio de aparcamiento")]
        public Transform[] cars = new Transform[0];
        [Tooltip("Luces de bajos y faros de cada coche (se encienden al aparcar)")]
        public GameObject[] carLights = new GameObject[0];
        [Tooltip("Humo de ruedas de cada coche")]
        public ParticleSystem[] tireSmoke = new ParticleSystem[0];
        [Tooltip("Dirección de entrada: su +Z apunta hacia dentro del bar, cruzando el boquete")]
        public Transform entry;
        [Tooltip("Punto justo dentro del boquete por el que pasa cada coche antes de ir a su sitio")]
        public Transform[] via = new Transform[0];
        [Tooltip("Dónde se para el coche que embiste (morro contra la cabecera); su +Z apunta hacia la mesa")]
        public Transform ramStop;
        [Tooltip("Qué coche embiste")]
        public int rammer = 1;

        [Header("Cuándo")]
        public int ramAfterPocketed = 6;
        public int ramAfterShots = 10;

        [Header("Sacudida")]
        public float joltMin = 0.25f;
        public float joltMax = 0.5f;

        private static readonly string[] RamLines =
        {
            "¡Eh! ¡Que estamos jugando!", "Mis chicos no saben aparcar.", "Eso no cuenta como falta... creo.",
        };

        private Vector3[] parkPos;
        private Quaternion[] parkRot;
        private bool arrived, rammed;
        private RivalController rival;

        public void Init(GameObject rivalFigure) => rival = rivalFigure != null ? rivalFigure.GetComponent<RivalController>() : null;

        public override void OnMatchStart(TurnManager turns)
        {
            arrived = false;
            rammed = false;
            parkPos = new Vector3[cars.Length];
            parkRot = new Quaternion[cars.Length];
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] == null) continue;
                parkPos[i] = cars[i].position;
                parkRot[i] = cars[i].rotation;
                cars[i].gameObject.SetActive(false);
            }
            foreach (var l in carLights) if (l != null) l.SetActive(false);
        }

        public override void OnMatchEnd(TurnManager turns)
        {
            StopAllCoroutines();
            if (parkPos == null) return;
            for (int i = 0; i < cars.Length; i++)
                if (cars[i] != null) cars[i].SetPositionAndRotation(parkPos[i], parkRot[i]);
        }

        /// <summary>Entrada de la banda: los coches cruzan el boquete uno detrás de otro y aparcan.</summary>
        public IEnumerator Arrive()
        {
            if (arrived || parkPos == null) yield break;
            arrived = true;
            var audio = BillarAudio.Instance;
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] == null) continue;
                StartCoroutine(DriveIn(i));
                audio?.PlayEngine(entry != null ? entry.position : cars[i].position);
                yield return new WaitForSeconds(0.9f);
            }
        }

        private IEnumerator DriveIn(int i)
        {
            var car = cars[i];
            car.gameObject.SetActive(true);
            Vector3 fwd = parkRot[i] * Vector3.forward;
            Vector3 entryDir = entry != null ? entry.forward : fwd;
            entryDir.y = 0;
            entryDir.Normalize();
            var through = i < via.Length ? via[i] : null;
            if (through != null)
            {
                // Recto por el boquete hasta el punto de paso y, desde ahí, derrapando hasta su sitio.
                Vector3 inside = through.position;
                yield return Curve(i, inside - entryDir * 5f, entryDir, inside, entryDir, 1.1f, 0f, false, ease: false);
                yield return Curve(i, inside, entryDir, parkPos[i], fwd, 1.5f, 22f, true);
            }
            else
            {
                Vector3 from = entry != null ? entry.position : parkPos[i] - fwd * 5f;
                yield return Curve(i, from, entryDir, parkPos[i], fwd, 2.4f, 0f, false);
            }
            car.SetPositionAndRotation(parkPos[i], parkRot[i]);
            if (i < carLights.Length && carLights[i] != null) carLights[i].SetActive(true);
            BillarAudio.Instance?.PlayHorn(car.position, 0.9f + 0.15f * i);
        }

        public override IEnumerator BeforeTurn(TurnManager turns, int player)
        {
            if (!arrived) ShowParked();
            if (rammed || turns.Rules.IsBreak || cars.Length == 0 || ramStop == null) yield break;
            int left = 0;
            foreach (var b in turns.balls.InPlay()) if (!b.IsCue) left++;
            if (15 - left < ramAfterPocketed && turns.ShotsPlayed < ramAfterShots) yield break;
            rammed = true;
            yield return Ram(turns);
        }

        /// <summary>Si la entrada no se ha visto (sin coche de Kanjo), la banda ya está aparcada.</summary>
        private void ShowParked()
        {
            arrived = true;
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] == null) continue;
                cars[i].gameObject.SetActive(true);
                cars[i].SetPositionAndRotation(parkPos[i], parkRot[i]);
                if (i < carLights.Length && carLights[i] != null) carLights[i].SetActive(true);
            }
        }

        private IEnumerator Ram(TurnManager turns)
        {
            int i = Mathf.Clamp(rammer, 0, cars.Length - 1);
            var car = cars[i];
            var balls = turns.balls;
            var audio = BillarAudio.Instance;

            // El jugador mira desde el lateral sur, lejos de la trayectoria del coche.
            if (!TurnManager.DebugAiVsAi && !turns.aiVsAi)
                turns.view.EnterFreeView(TableViewRig.YawOf(new Vector3(-0.45f, 0f, -1f)));
            turns.toast.Show("¡Cuidado! La banda de Kanjo se ha venido arriba...", 2.5f);
            audio?.PlayEngine(car.position);
            yield return new WaitForSeconds(1.2f);

            // Quemado de rueda en el sitio (humo y motor) y acelerón contra la cabecera de la mesa.
            Vector3 stop = ramStop.position;
            Vector3 parkFwd = parkRot[i] * Vector3.forward;
            yield return Burnout(i, 1.3f);
            audio?.PlayDrift(car.position);
            yield return Curve(i, parkPos[i], parkFwd, stop, ramStop.forward, 0.55f, 10f, true);

            // ¡Golpe! Sacudida de las bolas hacia donde apunta el coche.
            audio?.PlayCrash(stop + ramStop.forward * 0.5f);
            BillarInput.Haptic(1f, 0.35f);
            using (new PocketGuard(balls))
            {
                Vector3 push = ramStop.forward;
                push.y = 0;
                push.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, push);
                foreach (var b in balls.InPlay())
                {
                    if (b.Body.isKinematic) continue;
                    b.Body.WakeUp();
                    Vector3 v = push * Random.Range(joltMin, joltMax) + side * Random.Range(-0.12f, 0.12f);
                    b.Body.AddForce(v, ForceMode.VelocityChange);
                }
                if (rival != null) rival.Say(RivalProfile.Pick(RamLines), 3f);
                yield return new WaitForSeconds(0.6f);

                // Marcha atrás a su sitio mientras las bolas se paran.
                StartCoroutine(Curve(i, stop, -ramStop.forward, parkPos[i], -parkFwd, 2.2f, -12f, true, true));
                float still = 0, wait = 8f;
                while (still < 0.45f && (wait -= Time.deltaTime) > 0)
                {
                    still = balls.AnyMoving() ? 0 : still + Time.deltaTime;
                    yield return null;
                }
                if (wait <= 0) balls.ForceStopAll();
            }
            yield return new WaitForSeconds(0.5f);
            car.SetPositionAndRotation(parkPos[i], parkRot[i]);
            turns.toast.Show("La mesa se ha movido... y las bolas también. ¡Seguimos!", 2.5f);
            yield return new WaitForSeconds(1f);
        }

        /// <summary>
        /// Mueve el coche de <paramref name="a"/> a <paramref name="c"/> por una curva que sale en la dirección
        /// <paramref name="aDir"/> y llega en <paramref name="cDir"/> (dirección de la marcha), con un giro extra de
        /// derrape a mitad de camino. <paramref name="reverse"/>: va marcha atrás (el morro mira al revés).
        /// </summary>
        private IEnumerator Curve(int i, Vector3 a, Vector3 aDir, Vector3 c, Vector3 cDir, float seconds, float driftDeg, bool smoke, bool reverse = false, bool ease = true)
        {
            aDir.y = 0; cDir.y = 0;
            float len = Vector3.Distance(a, c) * 0.4f;
            Vector3 p1 = a + aDir.normalized * len, p2 = c - cDir.normalized * len;
            var car = cars[i];
            var ps = i < tireSmoke.Length ? tireSmoke[i] : null;
            if (smoke && ps != null) ps.Play();
            var wheels = car.GetComponentsInChildren<Transform>(true);
            Vector3 prev = a;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float e = !ease ? k : reverse ? k * k * (3f - 2f * k) : 1f - (1f - k) * (1f - k) * (1f - k);   // frenada brusca al llegar
                Vector3 p = Bezier(a, p1, p2, c, e);
                Vector3 dir = Bezier(a, p1, p2, c, Mathf.Min(1f, e + 0.02f)) - Bezier(a, p1, p2, c, Mathf.Max(0f, e - 0.02f));
                dir.y = 0;
                if (reverse) dir = -dir;
                if (dir.sqrMagnitude > 1e-6f)
                    car.rotation = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0, Mathf.Sin(k * Mathf.PI) * driftDeg, 0);
                float moved = Vector3.Distance(prev, p);
                foreach (var w in wheels)
                    if (w.name.StartsWith("Rueda")) w.Rotate(Vector3.right, (reverse ? -1f : 1f) * moved / 0.33f * Mathf.Rad2Deg, Space.Self);
                car.position = p;
                prev = p;
                yield return null;
            }
            car.position = c;
            if (smoke && ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>Ruedas girando en el sitio con humo y el coche vibrando: aviso de que va a salir.</summary>
        private IEnumerator Burnout(int i, float seconds)
        {
            var car = cars[i];
            var ps = i < tireSmoke.Length ? tireSmoke[i] : null;
            if (ps != null) ps.Play();
            BillarAudio.Instance?.PlayDrift(car.position);
            var wheels = car.GetComponentsInChildren<Transform>(true);
            Vector3 basePos = parkPos[i];
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                foreach (var w in wheels)
                    if (w.name.StartsWith("Rueda_Trasera")) w.Rotate(Vector3.right, 1800f * Time.deltaTime, Space.Self);
                car.position = basePos + car.right * (Mathf.Sin(t * 47f) * 0.012f);
                yield return null;
            }
            car.position = basePos;
            if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}
