using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Música de fondo: la canción del proyecto suena en bucle en todas las escenas y sigue por donde iba al cambiar
    /// de escena. Al acabar la partida suena el jingle de victoria o derrota del <see cref="SoundBank"/> y la música baja.
    /// Lo añade BillarAudio.
    /// </summary>
    public sealed class JukeboxMusic : MonoBehaviour
    {
        public static JukeboxMusic Instance { get; private set; }
        [Range(0, 1)] public float volume = 0.4f;
        [System.NonSerialized] public AudioClip song;
        [System.NonSerialized] public SoundBank bank;

        private static float songTime;
        private AudioSource music, jingle;
        private float duckUntil;

        private void Awake()
        {
            Instance = this;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.spatialBlend = 0f;
            music.volume = 0f;   // entra con un fundido
            music.playOnAwake = false;
            jingle = gameObject.AddComponent<AudioSource>();
            jingle.spatialBlend = 0f;
            jingle.playOnAwake = false;
        }

        private void Start()
        {
            if (song == null) return;
            music.clip = song;
            if (song.loadState != AudioDataLoadState.Loaded) song.LoadAudioData();
            music.time = songTime < song.length - 1f ? songTime : 0f;
            music.Play();
        }

        private void OnDestroy()
        {
            if (song != null && music != null && music.clip == song) songTime = music.time;
            if (Instance == this) Instance = null;
        }

        /// <summary>Jingle de victoria o derrota; la música baja mientras suena.</summary>
        public void PlayResult(bool won)
        {
            var c = bank == null ? null : won ? bank.victoria : bank.derrota;
            if (c == null) return;
            jingle.PlayOneShot(c, 0.6f);
            duckUntil = Time.unscaledTime + c.length;
        }

        private void Update()
        {
            float target = Time.unscaledTime < duckUntil ? volume * 0.25f : volume;
            music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * 0.5f);
        }
    }
}
