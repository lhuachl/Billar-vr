using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Escena de entrada de «La Gran Final»: se oye un motor, el deportivo de Kanjo revienta la pared del bar,
    /// los cascotes salen volando y el coche frena derrapando dentro del bar. Después baja Kanjo y, mientras
    /// camina hacia la mesa, entra el resto de su banda (<see cref="KanjoCrew"/>).
    /// Se monta como rareza (la ejecuta el primer BeforeTurn) cuando el escenario es el bar destrozado.
    /// </summary>
    public sealed class KanjoEntrance : LevelModifier
    {
        public override string DisplayName => "Entrada de Kanjo";

        public Transform car;
        public Transform[] wheels = new Transform[0];
        public GameObject brokenWall;
        public GameObject[] intactWall = new GameObject[0];
        public Transform[] debris = new Transform[0];
        public Light headlights;
        public ParticleSystem dust;
        public KanjoCrew crew;
        [Tooltip("Puntos por los que pasa Kanjo al ir del coche a su sitio (rodeando la mesa)")]
        public Transform[] walkPath = new Transform[0];
        public float driveSeconds = 0.9f;
        public float startDistance = 7f;

        private bool done;
        private Vector3 parkedPos;
        private Quaternion parkedRot;
        private Vector3[] debrisPos;
        private Quaternion[] debrisRot;
        private GameObject rival;

        public void Init(GameObject rivalFigure) => rival = rivalFigure;

        public override void OnMatchStart(TurnManager turns)
        {
            if (car == null) { done = true; return; }
            parkedPos = car.position;
            parkedRot = car.rotation;
            debrisPos = new Vector3[debris.Length];
            debrisRot = new Quaternion[debris.Length];
            for (int i = 0; i < debris.Length; i++)
            {
                debrisPos[i] = debris[i].position;
                debrisRot[i] = debris[i].rotation;
                debris[i].gameObject.SetActive(false);
            }
            // Antes del choque: pared entera, sin coche ni Kanjo.
            if (brokenWall != null) brokenWall.SetActive(false);
            foreach (var w in intactWall) if (w != null) w.SetActive(true);
            car.gameObject.SetActive(false);
            if (rival != null) rival.SetActive(false);
            if (headlights != null) headlights.enabled = false;
        }

        public override IEnumerator BeforeTurn(TurnManager turns, int player)
        {
            if (done) yield break;
            done = true;
            var audio = BillarAudio.Instance;
            Vector3 forward = parkedRot * Vector3.forward;
            Vector3 start = parkedPos - forward * startDistance;

            // Motor acercándose.
            audio?.PlayEngine(start);
            turns.toast.Show("¿Qué es ese ruido...?", 1.6f);
            yield return new WaitForSeconds(1.6f);

            // ¡Choque!
            if (brokenWall != null) brokenWall.SetActive(true);
            foreach (var w in intactWall) if (w != null) w.SetActive(false);
            car.gameObject.SetActive(true);
            if (headlights != null) headlights.enabled = true;
            Vector3 hole = Hole(forward);
            audio?.PlayCrash(hole);
            if (dust != null) { dust.transform.position = hole + forward * 0.4f + Vector3.up * 0.8f; dust.Play(); }
            StartCoroutine(FlyDebris(forward));

            for (float t = 0; t < driveSeconds; t += Time.deltaTime)
            {
                float k = t / driveSeconds;
                float e = 1f - (1f - k) * (1f - k) * (1f - k);   // frenada fuerte al final
                car.position = Vector3.Lerp(start, parkedPos, e);
                // Derrape: gira un poco y vuelve.
                car.rotation = parkedRot * Quaternion.Euler(0, Mathf.Sin(k * Mathf.PI) * 14f, 0);
                float speed = startDistance / driveSeconds * 3f * (1f - k) * (1f - k);
                foreach (var w in wheels) if (w != null) w.Rotate(Vector3.right, speed / 0.33f * Mathf.Rad2Deg * Time.deltaTime, Space.Self);
                yield return null;
            }
            car.SetPositionAndRotation(parkedPos, parkedRot);
            audio?.PlayCushion(parkedPos, 6f);
            audio?.PlayDrift(parkedPos);
            yield return new WaitForSeconds(1.0f);
            if (crew != null) StartCoroutine(crew.Arrive());

            // Baja Kanjo junto a la puerta del conductor.
            if (rival != null)
            {
                Vector3 side = parkedRot * Vector3.right;
                // Baja por la izquierda del coche (a la derecha está la pared) y algo por delante.
                Vector3 door = parkedPos - side * 1.25f + forward * 1.6f;
                door.y = rival.transform.position.y;
                Vector3 anchor = rival.transform.position;
                Quaternion anchorRot = rival.transform.rotation;
                rival.transform.SetPositionAndRotation(door, Quaternion.LookRotation(Flat(anchor - door)));
                rival.SetActive(true);
                var rc = rival.GetComponent<RivalController>();
                if (rc != null)
                {
                    rc.Play("Walk", true);
                    rc.Say("¿Esto es el torneo? Perdón por la pared. Vengo con los chicos.", 3.5f);
                }
                // Camina por los puntos del recorrido (sin atravesar la mesa ni los coches) hasta su sitio.
                var path = new System.Collections.Generic.List<Vector3> { door };
                foreach (var w in walkPath) if (w != null) path.Add(new Vector3(w.position.x, door.y, w.position.z));
                path.Add(anchor);
                for (int k = 1; k < path.Count; k++)
                {
                    Vector3 a = path[k - 1], b = path[k];
                    float dist = Vector3.Distance(a, b);
                    if (dist < 1e-3f) continue;
                    rival.transform.rotation = Quaternion.LookRotation(Flat(b - a));
                    for (float d = 0; d < dist; d += 1.3f * Time.deltaTime)
                    {
                        rival.transform.position = Vector3.Lerp(a, b, d / dist);
                        yield return null;
                    }
                }
                rival.transform.SetPositionAndRotation(anchor, anchorRot);
                if (rc != null) rc.Play("Idle", true);
            }
            turns.toast.Show("LA GRAN FINAL: Kanjo «Night 01» y su banda han tomado el bar. Caos total: cada turno, una rareza.", 4f);
            yield return new WaitForSeconds(2f);
        }

        private IEnumerator FlyDebris(Vector3 forward)
        {
            var vel = new Vector3[debris.Length];
            var spin = new Vector3[debris.Length];
            Vector3 hole = Hole(forward);
            for (int i = 0; i < debris.Length; i++)
            {
                debris[i].gameObject.SetActive(true);
                debris[i].position = hole + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 1.4f), Random.Range(-0.6f, 0.6f));
                // Vuelan hacia su sitio final en el suelo, en parábola.
                vel[i] = (debrisPos[i] - debris[i].position) / 0.7f + Vector3.up * 2.4f;
                spin[i] = Random.insideUnitSphere * 720f;
            }
            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                for (int i = 0; i < debris.Length; i++)
                {
                    vel[i] += Vector3.down * (2.4f * 2f / 0.7f) * Time.deltaTime;
                    debris[i].position += vel[i] * Time.deltaTime;
                    debris[i].Rotate(spin[i] * Time.deltaTime, Space.World);
                }
                yield return null;
            }
            for (int i = 0; i < debris.Length; i++) debris[i].SetPositionAndRotation(debrisPos[i], debrisRot[i]);
        }

        /// <summary>Punto del boquete: donde la trayectoria del coche cruza la pared rota.</summary>
        private Vector3 Hole(Vector3 forward)
        {
            if (brokenWall == null) return parkedPos - forward * 1.5f;
            float back = Vector3.Dot(parkedPos - brokenWall.transform.position, forward);
            return parkedPos - forward * back;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }
    }
}
