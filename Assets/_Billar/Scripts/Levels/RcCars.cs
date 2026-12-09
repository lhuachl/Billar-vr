using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Coches teledirigidos» (mesa Circuito): tres miniaturas de los coches de la banda esperan en boxes,
    /// sobre la isla central. Cada pocos turnos saltan a la pista, dan una vuelta siguiendo la línea de carrera
    /// (<see cref="TableDefinition.raceLine"/>) y empujan las bolas que pillan; luego vuelven a boxes. Mientras
    /// corren, las troneras no se tragan nada (<see cref="PocketGuard"/>). Kanjo los maneja con un mando.
    /// </summary>
    public sealed class RcCars : LevelModifier
    {
        public override string DisplayName => "Coches teledirigidos";
        public override string Hint => "cada pocos turnos dan una vuelta y mueven las bolas";

        public int everyTurns = 3;
        [Tooltip("Velocidad en pista (m/s)")]
        public float speed = 1.4f;
        public float startGap = 0.55f;
        public Color[] colors = { new Color(1f, 0.18f, 0.53f), new Color(0.18f, 0.9f, 1f), new Color(1f, 0.78f, 0.15f) };

        private static readonly string[] Lines =
        {
            "¡Vuelta de calentamiento!", "Mis pequeños también corren.", "Abran paso, que vienen los míos.", "Esto es el Gran Premio del bar.",
        };

        private TableGeometry table;
        private BallSet balls;
        private Toast toast;
        private GameObject carPrefab, remotePrefab;
        private RivalController rival;
        private GameObject remote;
        private readonly List<Car> cars = new List<Car>();
        private Vector3[] line;      // línea de carrera en mundo (a la altura del paño)
        private float[] cumulative;  // distancia acumulada en cada vértice
        private float lapLength;
        private int turnCount, saved;
        private bool active;

        private sealed class Car
        {
            public Transform root;
            public Rigidbody body;
            public Collider[] colliders;
            public Transform[] wheels;
            public AudioSource engine;
            public Vector3 parkPos;
            public Quaternion parkRot;
        }

        public void Init(TableGeometry geometry, BallSet set, Toast messages, GameObject car, GameObject remoteModel, GameObject rivalFigure)
        {
            table = geometry;
            balls = set;
            toast = messages;
            carPrefab = car;
            remotePrefab = remoteModel;
            rival = rivalFigure != null ? rivalFigure.GetComponent<RivalController>() : null;
        }

        public override void OnMatchStart(TurnManager turns)
        {
            if (active || table == null || carPrefab == null) return;
            var raw = table.definition.raceLine;
            if (raw == null || raw.Length < 3) return;
            active = true;
            turnCount = 0;
            BuildLine(raw);
            if (cars.Count == 0) SpawnCars();
            foreach (var c in cars) Park(c);
            if (remote == null && remotePrefab != null && rival != null) remote = AttachRemote();
            if (remote != null) remote.SetActive(false);
        }

        public override void OnMatchEnd(TurnManager turns)
        {
            active = false;
            StopAllCoroutines();
            foreach (var c in cars) Park(c);
            if (remote != null) remote.SetActive(false);
        }

        public override IEnumerator BeforeTurn(TurnManager turns, int player)
        {
            if (!active || turns.Rules.IsBreak) yield break;
            // Primera carrera en el 2.º turno tras la salida y luego cada «everyTurns».
            turnCount++;
            if (turnCount < 2 || (turnCount - 2) % Mathf.Max(1, everyTurns) != 0) yield break;
            yield return Race(turns);
        }

        /// <summary>Una carrera completa: salida escalonada, una vuelta, vuelta a boxes y esperar a las bolas.</summary>
        public IEnumerator Race(TurnManager turns)
        {
            saved = 0;
            toast?.Show("¡Carrera de coches teledirigidos! Las bolas que pillen se quedan donde caigan.", 3f);
            if (rival != null) { rival.Say(RivalProfile.Pick(Lines), 3f); rival.Play("Aim", true); }
            if (remote != null) remote.SetActive(true);
            BillarAudio.Instance?.PlayHorn(table.Center, 1.6f);
            yield return new WaitForSeconds(0.8f);

            using (new PocketGuard(balls, b => saved++))
            {
                int running = cars.Count;
                for (int i = 0; i < cars.Count; i++)
                    StartCoroutine(Drive(cars[i], i * startGap, () => running--));
                float limit = 20f;
                while (running > 0 && (limit -= Time.deltaTime) > 0) yield return null;

                // Que se paren las bolas antes de seguir (con las troneras aún vigiladas).
                float still = 0, wait = 8f;
                while (still < 0.4f && (wait -= Time.deltaTime) > 0)
                {
                    still = balls.AnyMoving() ? 0 : still + Time.deltaTime;
                    yield return null;
                }
                if (wait <= 0) balls.ForceStopAll();
            }

            if (remote != null) remote.SetActive(false);
            if (rival != null) rival.Play("Idle", true);
            if (saved > 0) toast?.Show(saved == 1 ? "¡Fuera de pista! Una bola ha vuelto al paño." : "¡Fuera de pista! " + saved + " bolas han vuelto al paño.", 2.5f);
        }

        private IEnumerator Drive(Car car, float delay, System.Action done)
        {
            yield return new WaitForSeconds(delay);
            // Salto de boxes a la pista (al punto de salida).
            Vector3 start = line[0];
            Quaternion startRot = RotationAt(0f);
            yield return Hop(car, car.parkPos, car.parkRot, start, startRot, true);

            if (car.engine != null) car.engine.Play();
            for (float d = 0; d < lapLength; d += speed * Time.fixedDeltaTime)
            {
                Vector3 p = PointAt(d);
                Quaternion r = RotationAt(d);
                car.body.MovePosition(p);
                car.body.MoveRotation(r);
                SpinWheels(car, speed * Time.fixedDeltaTime);
                if (car.engine != null) car.engine.pitch = 1f + 0.15f * Mathf.Sin(d * 3f);
                yield return new WaitForFixedUpdate();
            }
            if (car.engine != null) car.engine.Stop();

            yield return Hop(car, line[0], startRot, car.parkPos, car.parkRot, false);
            Park(car);
            done();
        }

        /// <summary>Salto en parábola entre boxes (sobre la isla) y la pista. Choca solo cuando está en el paño.</summary>
        private IEnumerator Hop(Car car, Vector3 from, Quaternion fromRot, Vector3 to, Quaternion toRot, bool landing)
        {
            SetColliders(car, false);
            car.body.isKinematic = true;
            const float seconds = 0.45f;
            for (float t = 0; t < seconds; t += Time.fixedDeltaTime)
            {
                float k = t / seconds;
                Vector3 p = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.08f);
                car.body.MovePosition(p);
                car.body.MoveRotation(Quaternion.Slerp(fromRot, toRot, k));
                yield return new WaitForFixedUpdate();
            }
            car.body.MovePosition(to);
            car.body.MoveRotation(toRot);
            if (landing) { SetColliders(car, true); BillarAudio.Instance?.PlayBumper(to); }
        }

        // ------------------------------------------------------------------ Montaje

        private void BuildLine(Vector2[] raw)
        {
            float y = table.FeltY;
            line = new Vector3[raw.Length + 1];
            for (int i = 0; i < raw.Length; i++)
            {
                var w = table.transform.TransformPoint(new Vector3(raw[i].x, 0, raw[i].y));
                line[i] = new Vector3(w.x, y, w.z);
            }
            line[raw.Length] = line[0];   // bucle cerrado
            cumulative = new float[line.Length];
            for (int i = 1; i < line.Length; i++) cumulative[i] = cumulative[i - 1] + Vector3.Distance(line[i - 1], line[i]);
            lapLength = cumulative[line.Length - 1];
        }

        private Vector3 PointAt(float d)
        {
            d = Mathf.Repeat(d, lapLength);
            int i = 1;
            while (i < cumulative.Length - 1 && cumulative[i] < d) i++;
            float seg = cumulative[i] - cumulative[i - 1];
            return Vector3.Lerp(line[i - 1], line[i], seg > 1e-5f ? (d - cumulative[i - 1]) / seg : 0f);
        }

        /// <summary>Hacia dónde mira el coche: un poco por delante en la línea (curvas suaves).</summary>
        private Quaternion RotationAt(float d)
        {
            Vector3 dir = PointAt(d + 0.06f) - PointAt(d - 0.02f);
            dir.y = 0;
            return Quaternion.LookRotation(dir.sqrMagnitude > 1e-6f ? dir : table.transform.right, Vector3.up);
        }

        private void SpawnCars()
        {
            // Boxes: encima de la isla central, en fila y mirando hacia la salida.
            Bounds island = IslandBounds();
            Vector3 along = table.transform.right;
            for (int i = 0; i < 3; i++)
            {
                var go = Instantiate(carPrefab, table.transform);
                go.name = "CocheRC_" + (i + 1);
                var car = new Car { root = go.transform };
                car.body = go.GetComponent<Rigidbody>();
                if (car.body == null) car.body = go.AddComponent<Rigidbody>();
                car.body.isKinematic = true;
                car.body.interpolation = RigidbodyInterpolation.Interpolate;
                car.colliders = go.GetComponentsInChildren<Collider>(true);
                var wheels = new List<Transform>();
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Rueda")) wheels.Add(t);
                car.wheels = wheels.ToArray();
                Paint(go, colors[i % colors.Length]);

                float offset = (i - 1) * Mathf.Min(0.16f, island.size.x / 3.2f);
                car.parkPos = new Vector3(island.center.x, island.max.y + 0.002f, island.center.z) + along * offset;
                car.parkRot = Quaternion.LookRotation(along, Vector3.up);

                var clip = BillarAudio.Instance != null ? BillarAudio.Instance.RcLoop : null;
                if (clip != null)
                {
                    car.engine = go.AddComponent<AudioSource>();
                    car.engine.clip = clip;
                    car.engine.loop = true;
                    car.engine.playOnAwake = false;
                    car.engine.spatialBlend = 1f;
                    car.engine.minDistance = 0.3f;
                    car.engine.maxDistance = 6f;
                    car.engine.volume = 0.5f;
                }
                cars.Add(car);
            }
        }

        private Bounds IslandBounds()
        {
            foreach (var c in table.GetComponentsInChildren<Collider>(true))
                if (c.name.StartsWith("Obstaculo_Isla")) return c.bounds;
            // Sin isla: boxes en el centro de la mesa, a ras de paño.
            return new Bounds(table.Center + Vector3.down * TableGeometry.BallRadius, new Vector3(0.5f, 0f, 0.1f));
        }

        private void Park(Car car)
        {
            if (car.root == null) return;
            SetColliders(car, false);
            car.root.SetPositionAndRotation(car.parkPos, car.parkRot);
            car.body.position = car.parkPos;
            car.body.rotation = car.parkRot;
            if (car.engine != null) car.engine.Stop();
        }

        private static void SetColliders(Car car, bool on)
        {
            foreach (var c in car.colliders) if (c != null) c.enabled = on;
        }

        private static void SpinWheels(Car car, float distance)
        {
            const float radius = 0.0103f;   // radio de rueda de CocheRC.fbx
            float deg = distance / radius * Mathf.Rad2Deg;
            foreach (var w in car.wheels) if (w != null) w.Rotate(Vector3.right, deg, Space.Self);
        }

        /// <summary>Pinta la carrocería (materiales cuyo nombre empieza por «RC_Pintura») sin tocar el asset.</summary>
        private static void Paint(GameObject go, Color color)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("RC_Pintura")) continue;
                    r.GetPropertyBlock(mpb, i);
                    mpb.SetColor("_BaseColor", color);
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }

        /// <summary>El mando, en la mano derecha de Kanjo.</summary>
        private GameObject AttachRemote()
        {
            Transform hand = null;
            var anim = rival.GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman) hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null)
                foreach (var t in rival.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("hand") && (n.Contains("right") || n.EndsWith(".r") || n.EndsWith("_r") || n.Contains("mano_d"))) { hand = t; break; }
                }
            if (hand == null) return null;
            var go = Instantiate(remotePrefab, hand);
            go.name = "MandoRC";
            go.transform.localPosition = new Vector3(0, 0.06f, 0.02f);
            go.transform.localRotation = Quaternion.identity;
            return go;
        }
    }
}
