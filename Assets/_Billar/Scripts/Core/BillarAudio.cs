using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Sonidos del billar. Si no hay clips asignados, genera unos sencillos por código
    /// (choque de bolas, banda, tronera, golpe de taco, rodar de las bolas, menús, público y murmullo de bar).
    /// <see cref="backgroundMusic"/> (si está) es la música de fondo y <see cref="ambience"/> el ambiente del bar.
    /// </summary>
    public sealed class BillarAudio : MonoBehaviour
    {
        public static BillarAudio Instance { get; private set; }

        public AudioClip ballHit, cushion, pocket, cueHit, ambience;
        [Tooltip("Canción de fondo (en bucle y sin cortarse entre escenas). Vacío = música generada")]
        public AudioClip backgroundMusic;
        private AudioClip[] voice;
        private AudioClip bumper, ice, portal, engine, crash, rolling, uiMove, uiConfirm, foul, applause, ooh;
        [Range(0, 1)] public float ambienceVolume = 0.25f;

        private AudioSource ui, roll;
        private BallSet ballSet;
        private bool searchedBalls;

        private AudioSource[] pool;
        private int next;
        private float lastBallHitTime;

        private void Awake()
        {
            Instance = this;
            if (ballHit == null) ballHit = Synth("ball", 0.05f, (t, n) => Mathf.Sin(2 * Mathf.PI * 3100 * t) * Mathf.Exp(-t * 140) * 0.8f + n * Mathf.Exp(-t * 300) * 0.4f);
            if (cushion == null) cushion = Synth("cushion", 0.12f, (t, n) => Mathf.Sin(2 * Mathf.PI * 160 * t) * Mathf.Exp(-t * 35) * 0.9f + n * Mathf.Exp(-t * 120) * 0.25f);
            if (pocket == null) pocket = Synth("pocket", 0.35f, (t, n) => (Mathf.Sin(2 * Mathf.PI * 110 * t) * Mathf.Exp(-t * 12) + Mathf.Sin(2 * Mathf.PI * 240 * t) * Mathf.Exp(-t * 20) * 0.5f) * 0.7f + n * Mathf.Exp(-t * 60) * 0.2f);
            if (cueHit == null) cueHit = Synth("cue", 0.06f, (t, n) => Mathf.Sin(2 * Mathf.PI * 1800 * t) * Mathf.Exp(-t * 110) * 0.6f + n * Mathf.Exp(-t * 400) * 0.6f);
            if (ambience == null) ambience = BrownNoise("ambience", 6f);
            bumper = Synth("bumper", 0.4f, (t, n) => (Mathf.Sin(2 * Mathf.PI * 880 * t) + 0.6f * Mathf.Sin(2 * Mathf.PI * 1320 * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * 2640 * t)) * Mathf.Exp(-t * 9) * 0.45f);
            ice = Synth("ice", 0.5f, (t, n) => n * Mathf.Exp(-t * 14) * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 37 * t)) * 0.7f + Mathf.Sin(2 * Mathf.PI * 2200 * t) * Mathf.Exp(-t * 30) * 0.3f);
            portal = Synth("portal", 0.6f, (t, n) => Mathf.Sin(2 * Mathf.PI * (300 + 1400 * t * t) * t) * Mathf.Sin(Mathf.Clamp01(t / 0.6f) * Mathf.PI) * 0.5f);
            engine = Synth("engine", 1.6f, (t, n) => { float f = 55f + 140f * t * t; float saw = 2f * ((f * t) % 1f) - 1f; return (saw * 0.5f + n * 0.15f) * Mathf.Clamp01(t * 1.5f) * 0.6f; });
            crash = Synth("crash", 1.4f, (t, n) => (n * Mathf.Exp(-t * 3.5f) * 0.9f + Mathf.Sin(2 * Mathf.PI * 48 * t) * Mathf.Exp(-t * 5f) * 0.8f + (Random.value < 0.002f ? 1f : 0f) * Mathf.Exp(-t * 2f)) * 0.9f);
            rolling = Rumble("rodar", 4f);
            uiMove = Synth("ui_mover", 0.05f, (t, n) => Mathf.Sin(2 * Mathf.PI * 1250 * t) * Mathf.Exp(-t * 90) * 0.5f);
            uiConfirm = Synth("ui_ok", 0.22f, (t, n) => (Mathf.Sin(2 * Mathf.PI * (t < 0.07f ? 880 : 1320) * t)) * Mathf.Exp(-t * 14) * 0.5f);
            foul = Synth("falta", 0.45f, (t, n) => { float sq = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 110 * t)) * 0.5f + Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 116 * t)) * 0.5f; return sq * 0.3f * Mathf.Clamp01((0.45f - t) * 12f); });
            applause = Applause("aplausos", 3.2f);
            ooh = Crowd("ooh", 1.3f);
            voice = new AudioClip[5];
            float[] formants = { 700f, 400f, 300f, 500f, 600f };   // a, e, i, o, u aproximadas
            for (int i = 0; i < voice.Length; i++)
            {
                float f1 = formants[i];
                voice[i] = Synth("voz" + i, 0.085f, (t, n) =>
                {
                    float f0 = 190f * (1f + 0.04f * Mathf.Sin(2 * Mathf.PI * 9f * t));
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.085f) * Mathf.PI);
                    float buzz = Mathf.Sin(2 * Mathf.PI * f0 * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * f0 * 2 * t) * 0.3f;
                    float formant = Mathf.Sin(2 * Mathf.PI * f1 * t) * Mathf.Sin(2 * Mathf.PI * f0 * t);
                    return (buzz * 0.55f + formant * 0.45f) * env * 0.7f;
                });
            }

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

            var amb = gameObject.AddComponent<AudioSource>();
            amb.clip = ambience;
            amb.loop = true;
            amb.volume = ambienceVolume;
            amb.spatialBlend = 0f;
            amb.Play();

            ui = gameObject.AddComponent<AudioSource>();
            ui.spatialBlend = 0f;
            ui.playOnAwake = false;
            roll = gameObject.AddComponent<AudioSource>();
            roll.clip = rolling;
            roll.loop = true;
            roll.volume = 0f;
            roll.spatialBlend = 0f;
            roll.Play();

            var jukebox = GetComponent<JukeboxMusic>();
            if (jukebox == null) jukebox = gameObject.AddComponent<JukeboxMusic>();
            jukebox.song = backgroundMusic;
        }

        /// <summary>Rodar de las bolas: un rumor que sube con la velocidad de las bolas en la mesa.</summary>
        private void Update()
        {
            if (!searchedBalls) { ballSet = FindAnyObjectByType<BallSet>(); searchedBalls = true; }
            float speed = 0f;
            if (ballSet != null)
                foreach (var b in ballSet.balls)
                    if (b != null && b.InPlay && b.Body != null && !b.Body.isKinematic) speed += b.Body.linearVelocity.magnitude;
            float target = Mathf.Clamp01(speed / 2.5f) * 0.45f;
            roll.volume = Mathf.MoveTowards(roll.volume, target, Time.deltaTime * 2f);
            roll.pitch = 0.85f + Mathf.Clamp01(speed / 3f) * 0.35f;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Play(AudioClip clip, Vector3 pos, float volume, float pitch = 1f)
        {
            if (clip == null || volume <= 0.01f) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.transform.position = pos;
            s.pitch = pitch;
            s.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void PlayBallHit(Vector3 pos, float relSpeed)
        {
            if (Time.time - lastBallHitTime < 0.015f) return;
            lastBallHitTime = Time.time;
            Play(ballHit, pos, relSpeed / 4f, Random.Range(0.95f, 1.08f));
        }

        public void PlayCushion(Vector3 pos, float relSpeed) => Play(cushion, pos, relSpeed / 3f, Random.Range(0.9f, 1.1f));
        public void PlayPocket(Vector3 pos) => Play(pocket, pos, 0.9f, Random.Range(0.92f, 1.05f));
        public void PlayCueHit(Vector3 pos, float power01) => Play(cueHit, pos, 0.3f + power01 * 0.7f);
        public void PlayBumper(Vector3 pos) => Play(bumper, pos, 0.8f, Random.Range(0.97f, 1.04f));
        public void PlayIce(Vector3 pos) => Play(ice, pos, 0.9f, Random.Range(0.9f, 1.1f));
        public void PlayPortal(Vector3 pos) => Play(portal, pos, 0.8f, Random.Range(0.9f, 1.15f));
        public void PlayEngine(Vector3 pos) => Play(engine, pos, 1f);
        public void PlayCrash(Vector3 pos) => Play(crash, pos, 1f);

        // Sonidos «de la cabeza» (sin posición): menús, faltas y público.
        public void PlayUiMove() => ui.PlayOneShot(uiMove, 0.5f);
        public void PlayUiConfirm() => ui.PlayOneShot(uiConfirm, 0.6f);
        public void PlayFoul() => ui.PlayOneShot(foul, 0.45f);
        public void PlayApplause(float volume = 0.7f) => ui.PlayOneShot(applause, volume);
        public void PlayOoh() => ui.PlayOneShot(ooh, 0.5f);

        /// <summary>Una sílaba de voz de galimatías (el tono depende del personaje).</summary>
        public void PlayVoice(Vector3 pos, float pitch)
        {
            if (voice == null || voice.Length == 0) return;
            Play(voice[Random.Range(0, voice.Length)], pos, 0.55f, pitch * Random.Range(0.85f, 1.2f));
        }

        private static AudioClip Synth(string name, float seconds, System.Func<float, float, float> f)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float attack = Mathf.Clamp01(t * 2000f);
                data[i] = Mathf.Clamp(f(t, noise) * attack, -1, 1);
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Rumor grave en bucle (bolas rodando sobre el paño).</summary>
        private static AudioClip Rumble(string name, float seconds)
        {
            const int rate = 22050;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rng = new System.Random(19);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.06f;
                lp2 += (lp - lp2) * 0.06f;
                float grain = 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * 23f * t) * Mathf.Sin(2 * Mathf.PI * 3.1f * t);
                data[i] = lp2 * 9f * grain;
            }
            int fade = rate / 5;
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] = data[i] * k + data[n - fade + i] * (1 - k); }
            System.Array.Resize(ref data, n - fade);
            Normalize(data, 0.8f);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Aplausos: cientos de palmadas cortas de ruido, que crecen y se apagan.</summary>
        private static AudioClip Applause(string name, float seconds)
        {
            const int rate = 22050;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rng = new System.Random(5);
            int claps = (int)(seconds * 140);
            for (int c = 0; c < claps; c++)
            {
                float t0 = (float)rng.NextDouble() * seconds;
                float env = Mathf.Clamp01(t0 / 0.3f) * Mathf.Clamp01((seconds - t0) / 1.4f);
                float amp = (0.3f + (float)rng.NextDouble() * 0.7f) * env;
                float decay = 250f + (float)rng.NextDouble() * 250f;
                int s0 = (int)(t0 * rate), len = rate / 25;
                float hp = 0, prev = 0;
                for (int i = 0; i < len && s0 + i < n; i++)
                {
                    float w = (float)(rng.NextDouble() * 2 - 1);
                    hp = w - prev; prev = w;   // palmada: ruido agudo
                    data[s0 + i] += hp * amp * Mathf.Exp(-i / (float)rate * decay);
                }
            }
            Normalize(data, 0.85f);
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>«¡Oooh!» del público: muchas voces graves desafinadas con formante de «o».</summary>
        private static AudioClip Crowd(string name, float seconds)
        {
            const int rate = 22050;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rng = new System.Random(13);
            for (int v = 0; v < 14; v++)
            {
                float f0 = 110f + (float)rng.NextDouble() * 140f, ph = (float)rng.NextDouble() * 6f;
                float delay = (float)rng.NextDouble() * 0.12f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)rate - delay;
                    if (t < 0) continue;
                    float bend = 1f - 0.18f * Mathf.Clamp01(t / seconds);   // la voz cae al final
                    float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((seconds - delay - t) / 0.5f);
                    float w = 2 * Mathf.PI * f0 * bend * t + ph;
                    float src = Mathf.Sin(w) + 0.5f * Mathf.Sin(2 * w) + 0.3f * Mathf.Sin(3 * w) + 0.15f * Mathf.Sin(4 * w);
                    data[i] += src * env;
                }
            }
            // Formante de «o» (~450 Hz): paso banda sencillo de dos polos.
            float r = 0.97f, th = 2 * Mathf.PI * 450f / rate, a1 = 2 * r * Mathf.Cos(th), a2 = -r * r, y1 = 0, y2 = 0;
            for (int i = 0; i < n; i++) { float y = data[i] * 0.05f + a1 * y1 + a2 * y2; y2 = y1; y1 = y; data[i] = y + data[i] * 0.02f; }
            Normalize(data, 0.8f);
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void Normalize(float[] buf, float peak)
        {
            float max = 1e-4f;
            foreach (float v in buf) max = Mathf.Max(max, Mathf.Abs(v));
            float k = peak / max;
            for (int i = 0; i < buf.Length; i++) buf[i] *= k;
        }

        private static AudioClip BrownNoise(string name, float seconds)
        {
            const int rate = 22050;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rng = new System.Random(7);
            float last = 0;
            for (int i = 0; i < n; i++)
            {
                last = Mathf.Clamp(last + (float)(rng.NextDouble() * 2 - 1) * 0.02f, -1, 1) * 0.998f;
                // Ondulación lenta para que suene a murmullo y no a ruido plano.
                float swell = 0.7f + 0.3f * Mathf.Sin(i / (float)rate * 0.9f) * Mathf.Sin(i / (float)rate * 2.3f);
                data[i] = last * 0.6f * swell;
            }
            // Fundido en los extremos para que el bucle no haga clic.
            int fade = rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] *= k;
                data[n - 1 - i] *= k;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
