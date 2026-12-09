using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Música de la gramola generada por código: un bucle de 8 compases por escenario (swing de bar, lounge de noche,
    /// campanas árticas, arpegios místicos y un tema rápido para la final) y una fanfarria al ganar o perder.
    /// Lo añade BillarAudio; el estilo lo pide el MatchBootstrap (o el menú) con <see cref="Request"/>.
    /// Si hay <see cref="song"/> (la canción de fondo del proyecto), suena esa en todas partes, en bucle, y sigue
    /// por donde iba al cambiar de escena; los temas generados quedan de reserva.
    /// </summary>
    public sealed class JukeboxMusic : MonoBehaviour
    {
        public enum Style { Lounge, Swing, Arctic, Mystic, Final }

        public static JukeboxMusic Instance { get; private set; }
        [Range(0, 1)] public float volume = 0.16f;
        [Range(0, 1)] public float songVolume = 0.4f;
        [System.NonSerialized] public AudioClip song;
        private static float songTime;

        private static Style requested = Style.Lounge;
        private static readonly Dictionary<Style, AudioClip> Cache = new Dictionary<Style, AudioClip>();
        private static AudioClip win, lose;
        private AudioSource music, jingle;
        private float duckUntil;

        public static Style For(Venue v)
        {
            switch (v)
            {
                case Venue.Bar: return Style.Swing;
                case Venue.BarArtico: return Style.Arctic;
                case Venue.BarAurora: return Style.Mystic;
                case Venue.BarFinal: return Style.Final;
                default: return Style.Lounge;
            }
        }

        public static void Request(Style s)
        {
            requested = s;
            if (Instance != null) Instance.PlayNow(s);
        }

        private void Awake()
        {
            Instance = this;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.spatialBlend = 0f;
            music.volume = volume;
            music.playOnAwake = false;
            jingle = gameObject.AddComponent<AudioSource>();
            jingle.spatialBlend = 0f;
            jingle.playOnAwake = false;
        }

        private void Start()
        {
            if (song != null)
            {
                volume = songVolume;
                music.volume = 0f;   // entra con un fundido
                music.clip = song;
                if (song.loadState != AudioDataLoadState.Loaded) song.LoadAudioData();
                music.time = songTime < song.length - 1f ? songTime : 0f;
                music.Play();
            }
            else PlayNow(requested);
        }

        private void OnDestroy()
        {
            if (song != null && music != null && music.clip == song) songTime = music.time;
            if (Instance == this) Instance = null;
        }

        private void PlayNow(Style s)
        {
            if (song != null) return;
            StopAllCoroutines();
            StartCoroutine(PlayRoutine(s));
        }

        /// <summary>Genera el tema en otro hilo (en el Quest tarda medio segundo) y lo pone al terminar.</summary>
        private System.Collections.IEnumerator PlayRoutine(Style s)
        {
            if (!Cache.TryGetValue(s, out var clip) || clip == null)
            {
                var song = SongFor(s);
                var task = System.Threading.Tasks.Task.Run(() => RenderData(song));
                while (!task.IsCompleted) yield return null;
                if (task.Exception != null) { Debug.LogException(task.Exception); yield break; }
                var data = task.Result;
                clip = AudioClip.Create("Musica_" + s, data.Length, 1, SR, false);
                clip.SetData(data, 0);
                Cache[s] = clip;
            }
            if (music.clip == clip && music.isPlaying) yield break;
            music.clip = clip;
            music.Play();
        }

        /// <summary>Fanfarria de victoria o «trombón triste»; la música baja mientras suena.</summary>
        public void PlayResult(bool won)
        {
            if (win == null) { win = RenderJingle(true); lose = RenderJingle(false); }
            var c = won ? win : lose;
            jingle.PlayOneShot(c, 0.55f);
            duckUntil = Time.unscaledTime + c.length;
        }

        private void Update()
        {
            float target = Time.unscaledTime < duckUntil ? volume * 0.25f : volume;
            music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * 0.5f);
        }

        // ------------------------------------------------------------------ Síntesis

        private const int SR = 22050;

        private enum Timbre { Bass, Piano, Pad, Bell, Lead, Hat, Snare, Kick }

        private sealed class Song
        {
            public float bpm;
            public bool swing;
            public int[] roots;        // MIDI de la fundamental de cada compás
            public int[][] chords;     // intervalos del acorde de cada compás
            public Timbre chordTimbre, melodyTimbre;
            public bool minorScale;
            public int key;            // MIDI de la tónica (para la escala de la melodía)
            public float melodyDensity;
            public int drums;          // 0 nada · 1 escobillas · 2 bossa · 3 rock
            public int seed;
        }

        private static readonly int[] Maj7 = { 0, 4, 7, 11 }, Min7 = { 0, 3, 7, 10 }, Dom7 = { 0, 4, 7, 10 }, Min = { 0, 3, 7, 12 }, Maj = { 0, 4, 7, 12 };

        private static Song SongFor(Style s)
        {
            switch (s)
            {
                case Style.Swing:
                    return new Song { bpm = 112, swing = true, roots = new[] { 53, 50, 55, 48, 57, 50, 55, 48 },
                        chords = new[] { Maj7, Min7, Min7, Dom7, Min7, Dom7, Min7, Dom7 }, chordTimbre = Timbre.Piano, melodyTimbre = Timbre.Piano,
                        key = 65, melodyDensity = 0.3f, drums = 1, seed = 11 };
                case Style.Arctic:
                    return new Song { bpm = 76, roots = new[] { 57, 53, 48, 52, 57, 53, 48, 52 },
                        chords = new[] { Min7, Maj7, Maj7, Min7, Min7, Maj7, Maj7, Min7 }, chordTimbre = Timbre.Pad, melodyTimbre = Timbre.Bell,
                        key = 69, minorScale = true, melodyDensity = 0.22f, drums = 0, seed = 23 };
                case Style.Mystic:
                    return new Song { bpm = 84, roots = new[] { 50, 46, 55, 57, 50, 46, 55, 57 },
                        chords = new[] { Min, Maj, Min, Dom7, Min, Maj, Min, Dom7 }, chordTimbre = Timbre.Bell, melodyTimbre = Timbre.Pad,
                        key = 62, minorScale = true, melodyDensity = 0.12f, drums = 0, seed = 37 };
                case Style.Final:
                    return new Song { bpm = 132, roots = new[] { 52, 48, 50, 47, 52, 48, 50, 47 },
                        chords = new[] { Min, Maj, Maj, Dom7, Min, Maj, Maj, Dom7 }, chordTimbre = Timbre.Pad, melodyTimbre = Timbre.Lead,
                        key = 64, minorScale = true, melodyDensity = 0.45f, drums = 3, seed = 51 };
                default:
                    return new Song { bpm = 92, roots = new[] { 48, 57, 50, 55, 48, 57, 50, 55 },
                        chords = new[] { Maj7, Min7, Min7, Dom7, Maj7, Min7, Min7, Dom7 }, chordTimbre = Timbre.Piano, melodyTimbre = Timbre.Bell,
                        key = 60, melodyDensity = 0.18f, drums = 2, seed = 7 };
            }
        }

        private static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        private static float[] RenderData(Song song)
        {
            var rng = new System.Random(song.seed);
            float beat = 60f / song.bpm;
            int bars = song.roots.Length;
            int total = Mathf.RoundToInt(bars * 4 * beat * SR);
            var buf = new float[total];
            int[] scale = song.minorScale ? new[] { 0, 3, 5, 7, 10 } : new[] { 0, 2, 4, 7, 9 };

            for (int bar = 0; bar < bars; bar++)
            {
                float t0 = bar * 4 * beat;
                int root = song.roots[bar];
                int[] ch = song.chords[bar];
                int nextRoot = song.roots[(bar + 1) % bars];

                // Bajo: caminante (swing/lounge), corcheas (final) o redondas (ártico/místico).
                if (song.drums == 3)
                    for (int e = 0; e < 8; e++) Note(buf, t0 + e * beat * 0.5f, beat * 0.45f, Hz(root - 12 + (e % 4 == 3 ? 7 : 0)), Timbre.Bass, 0.5f, rng);
                else if (song.drums == 0)
                    Note(buf, t0, beat * 4f, Hz(root - 12), Timbre.Bass, 0.4f, rng);
                else
                {
                    int[] walk = { 0, ch[1], ch[2], nextRoot - root + (rng.Next(2) == 0 ? -1 : 1) };
                    for (int b = 0; b < 4; b++) Note(buf, t0 + b * beat, beat * 0.9f, Hz(root - 12 + walk[b]), Timbre.Bass, 0.5f, rng);
                }

                // Acordes.
                if (song.chordTimbre == Timbre.Pad)
                    foreach (int iv in ch) Note(buf, t0, beat * 4f, Hz(root + iv), Timbre.Pad, 0.12f, rng);
                else if (song.chordTimbre == Timbre.Bell)
                    for (int a = 0; a < 8; a++) Note(buf, t0 + a * beat * 0.5f, beat * 1.5f, Hz(root + 12 + ch[a % ch.Length]), Timbre.Bell, 0.13f, rng);
                else
                {
                    float[] hits = song.swing ? new[] { 1f, 2.66f } : new[] { 0f, 1.5f, 3f };
                    foreach (float h in hits)
                        foreach (int iv in ch) Note(buf, t0 + h * beat, beat * 0.8f, Hz(root + 12 + iv), Timbre.Piano, 0.09f, rng);
                }

                // Batería.
                for (int e = 0; e < 8; e++)
                {
                    float off = song.swing && e % 2 == 1 ? 0.66f : 0.5f;
                    float t = t0 + (e / 2) * beat + (e % 2 == 1 ? off * beat : 0f);
                    switch (song.drums)
                    {
                        case 1:
                            Note(buf, t, 0.06f, 0, Timbre.Hat, e % 2 == 0 ? 0.08f : 0.05f, rng);
                            if (e == 2 || e == 6) Note(buf, t, 0.2f, 0, Timbre.Snare, 0.08f, rng);
                            break;
                        case 2:
                            Note(buf, t, 0.05f, 0, Timbre.Hat, 0.05f, rng);
                            if (e == 0 || e == 3 || e == 6) Note(buf, t, 0.08f, 0, Timbre.Snare, 0.06f, rng);
                            if (e == 0 || e == 4) Note(buf, t, 0.3f, 0, Timbre.Kick, 0.35f, rng);
                            break;
                        case 3:
                            Note(buf, t, 0.05f, 0, Timbre.Hat, 0.07f, rng);
                            if (e % 2 == 0) Note(buf, t, 0.3f, 0, Timbre.Kick, 0.5f, rng);
                            if (e == 2 || e == 6) Note(buf, t, 0.25f, 0, Timbre.Snare, 0.2f, rng);
                            break;
                    }
                }

                // Melodía: pentatónica, preferentemente notas del acorde.
                for (int e = 0; e < 8; e++)
                {
                    if (rng.NextDouble() > song.melodyDensity) continue;
                    float off = song.swing && e % 2 == 1 ? 0.66f : 0.5f;
                    float t = t0 + (e / 2) * beat + (e % 2 == 1 ? off * beat : 0f);
                    int deg = scale[rng.Next(scale.Length)];
                    int midi = song.key + 12 + deg - (rng.Next(3) == 0 ? 12 : 0);
                    float len = beat * (rng.Next(3) == 0 ? 1.5f : 0.5f);
                    Note(buf, t, len, Hz(midi), song.melodyTimbre, song.melodyTimbre == Timbre.Lead ? 0.08f : 0.14f, rng);
                }
            }

            Normalize(buf, 0.85f);
            return buf;
        }

        /// <summary>Suma una nota al búfer (en bucle: lo que pasa del final vuelve al principio).</summary>
        private static void Note(float[] buf, float start, float dur, float f, Timbre timbre, float amp, System.Random rng)
        {
            float tail = timbre == Timbre.Bell ? 1.2f : timbre == Timbre.Piano ? 0.6f : timbre == Timbre.Pad ? 0.4f : 0.1f;
            int n = Mathf.RoundToInt((dur + tail) * SR);
            int s0 = Mathf.RoundToInt(start * SR);
            float w = 2f * Mathf.PI * f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float rel = t > dur ? Mathf.Exp(-(t - dur) * (timbre == Timbre.Bell ? 3f : 12f)) : 1f;
                float v;
                switch (timbre)
                {
                    case Timbre.Bass:
                        v = (Mathf.Sin(w * t) + 0.25f * Mathf.Sin(2 * w * t)) * Mathf.Min(1, t * 200) * Mathf.Exp(-t * 3f);
                        break;
                    case Timbre.Piano:
                        v = (Mathf.Sin(w * t) + 0.35f * Mathf.Sin(2 * w * t) + 0.1f * Mathf.Sin(3 * w * t)) * Mathf.Min(1, t * 300) * Mathf.Exp(-t * 2.5f)
                            * (1f + 0.15f * Mathf.Sin(2 * Mathf.PI * 5f * t));
                        break;
                    case Timbre.Pad:
                        v = (Mathf.Sin(w * t) + 0.5f * Mathf.Sin(w * 1.006f * t) + 0.3f * Mathf.Sin(2 * w * t)) * Mathf.Min(1, t / 0.3f);
                        break;
                    case Timbre.Bell:
                        v = (Mathf.Sin(w * t) + 0.5f * Mathf.Sin(2.76f * w * t) * Mathf.Exp(-t * 4f) + 0.25f * Mathf.Sin(5.4f * w * t) * Mathf.Exp(-t * 8f))
                            * Mathf.Min(1, t * 500) * Mathf.Exp(-t * 1.5f);
                        break;
                    case Timbre.Lead:
                        v = (Mathf.Sin(w * t) + 0.33f * Mathf.Sin(3 * w * t) + 0.2f * Mathf.Sin(5 * w * t)) * Mathf.Min(1, t * 100)
                            * (1f + 0.05f * Mathf.Sin(2 * Mathf.PI * 6f * t));
                        break;
                    case Timbre.Hat:
                        v = (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 60f);
                        break;
                    case Timbre.Snare:
                        v = ((float)(rng.NextDouble() * 2 - 1) * 0.8f + Mathf.Sin(2 * Mathf.PI * 190 * t) * 0.3f) * Mathf.Exp(-t * 18f);
                        break;
                    default: // Kick
                        v = Mathf.Sin(2 * Mathf.PI * (50f + 100f * Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 8f);
                        break;
                }
                buf[(s0 + i) % buf.Length] += v * amp * rel;
            }
        }

        private static void Normalize(float[] buf, float peak)
        {
            float max = 1e-4f;
            foreach (float v in buf) max = Mathf.Max(max, Mathf.Abs(v));
            float k = peak / max;
            for (int i = 0; i < buf.Length; i++) buf[i] *= k;
        }

        private static AudioClip RenderJingle(bool won)
        {
            var rng = new System.Random(3);
            var buf = new float[(int)(SR * 3.2f)];   // cabe la cola de las campanas (sin dar la vuelta)
            if (won)
            {
                int[] notes = { 60, 64, 67, 72, 76, 79 };
                for (int i = 0; i < notes.Length; i++) Note(buf, i * 0.11f, 0.3f, Hz(notes[i]), Timbre.Piano, 0.25f, rng);
                foreach (int m in new[] { 72, 76, 79, 84 }) Note(buf, 0.75f, 1.0f, Hz(m), Timbre.Bell, 0.18f, rng);
            }
            else
            {
                int[] notes = { 67, 66, 65, 64 };
                for (int i = 0; i < notes.Length; i++) Note(buf, i * 0.45f, i == 3 ? 0.9f : 0.4f, Hz(notes[i] - 12), Timbre.Lead, 0.3f, rng);
            }
            Normalize(buf, 0.8f);
            var clip = AudioClip.Create(won ? "Victoria" : "Derrota", buf.Length, 1, SR, false);
            clip.SetData(buf, 0);
            return clip;
        }
    }
}
