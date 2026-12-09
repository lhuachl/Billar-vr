using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Sonidos del juego, todos grabados: los efectos salen del <see cref="SoundBank"/>, la música de fondo es
    /// <see cref="backgroundMusic"/> y el ambiente del bar es <see cref="ambience"/>. Si a un evento le falta su
    /// sonido, se queda en silencio (y avisa una vez en la consola).
    /// </summary>
    public sealed class BillarAudio : MonoBehaviour
    {
        public static BillarAudio Instance { get; private set; }

        public SoundBank bank;
        public AudioClip ambience;
        [Tooltip("Canción de fondo (en bucle y sin cortarse entre escenas)")]
        public AudioClip backgroundMusic;
        [Range(0, 1)] public float ambienceVolume = 0.25f;

        private AudioSource ui, roll;
        private BallSet ballSet;
        private bool searchedBalls, warned;
        private AudioSource[] pool;
        private int next;
        private float lastBallHitTime;

        private void Awake()
        {
            Instance = this;
            pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("sfx" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.minDistance = 0.6f;
                s.maxDistance = 12f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                pool[i] = s;
            }

            if (ambience != null)
            {
                var amb = gameObject.AddComponent<AudioSource>();
                amb.clip = ambience;
                amb.loop = true;
                amb.volume = ambienceVolume;
                amb.spatialBlend = 0f;
                amb.Play();
            }

            ui = gameObject.AddComponent<AudioSource>();
            ui.spatialBlend = 0f;
            ui.playOnAwake = false;
            roll = gameObject.AddComponent<AudioSource>();
            roll.clip = bank != null ? bank.rodar : null;
            roll.loop = true;
            roll.volume = 0f;
            roll.spatialBlend = 0f;
            if (roll.clip != null) roll.Play();

            var jukebox = GetComponent<JukeboxMusic>();
            if (jukebox == null) jukebox = gameObject.AddComponent<JukeboxMusic>();
            jukebox.song = backgroundMusic;
            jukebox.bank = bank;
        }

        /// <summary>Rodar de las bolas: el bucle sube con la velocidad de las bolas en la mesa.</summary>
        private void Update()
        {
            if (roll.clip == null) return;
            if (!searchedBalls) { ballSet = FindAnyObjectByType<BallSet>(); searchedBalls = true; }
            float speed = 0f;
            if (ballSet != null)
                foreach (var b in ballSet.balls)
                    if (b != null && b.InPlay && b.Body != null && !b.Body.isKinematic) speed += b.Body.linearVelocity.magnitude;
            float target = Mathf.Clamp01(speed / 2.5f) * 0.4f;
            roll.volume = Mathf.MoveTowards(roll.volume, target, Time.deltaTime * 2f);
            roll.pitch = 0.85f + Mathf.Clamp01(speed / 3f) * 0.3f;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private AudioClip Get(AudioClip[] clips, string evento)
        {
            var c = SoundBank.Pick(clips);
            if (c == null && !warned) { warned = true; Debug.LogWarning("[Billar] Falta el sonido «" + evento + "» en el SoundBank."); }
            return c;
        }

        private void Play(AudioClip clip, Vector3 pos, float volume, float pitch = 1f)
        {
            if (clip == null || volume <= 0.01f) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.transform.position = pos;
            s.pitch = pitch;
            s.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private void PlayUi(AudioClip clip, float volume) { if (clip != null) ui.PlayOneShot(clip, volume); }

        public void PlayBallHit(Vector3 pos, float relSpeed)
        {
            if (bank == null || Time.time - lastBallHitTime < 0.015f) return;
            lastBallHitTime = Time.time;
            Play(Get(bank.bolas, "bolas"), pos, relSpeed / 4f, Random.Range(0.95f, 1.06f));
        }

        public void PlayCushion(Vector3 pos, float relSpeed) { if (bank) Play(Get(bank.banda, "banda"), pos, relSpeed / 3f, Random.Range(0.94f, 1.06f)); }
        public void PlayPocket(Vector3 pos) { if (bank) Play(Get(bank.tronera, "tronera"), pos, 0.9f, Random.Range(0.96f, 1.04f)); }
        public void PlayCueHit(Vector3 pos, float power01) { if (bank) Play(Get(bank.taco, "taco"), pos, 0.35f + power01 * 0.65f); }
        public void PlayBumper(Vector3 pos) { if (bank) Play(Get(bank.tope, "tope"), pos, 0.8f, Random.Range(0.97f, 1.04f)); }
        public void PlayIce(Vector3 pos) { if (bank) Play(Get(bank.hielo, "hielo"), pos, 0.9f, Random.Range(0.92f, 1.08f)); }
        public void PlayPortal(Vector3 pos) { if (bank) Play(Get(bank.portal, "portal"), pos, 0.8f, Random.Range(0.94f, 1.08f)); }
        public void PlayEngine(Vector3 pos) { if (bank) Play(Get(bank.motor, "motor"), pos, 1f); }

        public void PlayCrash(Vector3 pos)
        {
            if (bank == null) return;
            Play(Get(bank.choque, "choque"), pos, 1f);
            Play(Get(bank.cascotes, "cascotes"), pos, 0.8f, 0.9f);
        }

        // Sonidos «de la cabeza» (sin posición): menús, faltas y público.
        public void PlayDrift(Vector3 pos) { if (bank) Play(Get(bank.derrape, "derrape"), pos, 1f, Random.Range(0.95f, 1.05f)); }
        public void PlayTurbo(Vector3 pos) { if (bank) Play(Get(bank.turbo, "turbo"), pos, 0.9f, Random.Range(0.96f, 1.06f)); }
        public void PlayHorn(Vector3 pos, float pitch = 1f) { if (bank) Play(Get(bank.claxon, "claxon"), pos, 0.8f, pitch); }
        /// <summary>Bucle del motor de los coches teledirigidos (cada coche lo reproduce en su propio AudioSource).</summary>
        public AudioClip RcLoop => bank != null ? bank.rc : null;

        public void PlayUiMove() { if (bank) PlayUi(Get(bank.uiMover, "uiMover"), 0.45f); }
        public void PlayUiConfirm() { if (bank) PlayUi(Get(bank.uiAceptar, "uiAceptar"), 0.6f); }
        public void PlayFoul() { if (bank) PlayUi(Get(bank.falta, "falta"), 0.4f); }
        public void PlayApplause(float volume = 0.7f) { if (bank) PlayUi(Get(bank.aplausos, "aplausos"), volume); }
        public void PlayOoh() { if (bank) PlayUi(Get(bank.oooh, "oooh"), 0.55f); }

        /// <summary>Una sílaba de galimatías grabada (el tono depende del personaje).</summary>
        public void PlayVoice(Vector3 pos, float pitch)
        {
            if (bank == null) return;
            Play(Get(bank.voz, "voz"), pos, 0.5f, pitch * Random.Range(0.92f, 1.1f));
        }
    }
}
