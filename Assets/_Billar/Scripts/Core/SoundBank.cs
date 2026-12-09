using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Todos los sonidos del juego, grabados (nada se genera por código). Cada evento tiene una o varias variaciones
    /// que se eligen al azar. Lo rellena el builder desde Assets/_Billar/Audio/SFX/&lt;Evento&gt;/; el origen y la licencia
    /// de cada archivo están en Assets/_Billar/Audio/FUENTES.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Billar/Banco de sonidos", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Header("Mesa")]
        public AudioClip[] bolas;
        public AudioClip[] banda;
        public AudioClip[] tronera;
        public AudioClip[] taco;
        public AudioClip rodar;

        [Header("Rarezas y Gran Final")]
        public AudioClip[] tope;
        public AudioClip[] hielo;
        public AudioClip[] portal;
        public AudioClip[] motor;
        public AudioClip[] choque;
        public AudioClip[] cascotes;
        [Tooltip("Chirrido de ruedas (derrapes de la banda de Kanjo)")]
        public AudioClip[] derrape;
        [Tooltip("Soplido del turbo (rareza Nitro)")]
        public AudioClip[] turbo;
        public AudioClip[] claxon;
        [Tooltip("Motor eléctrico de los coches teledirigidos (bucle)")]
        public AudioClip rc;

        [Header("Partida y público")]
        public AudioClip[] falta;
        public AudioClip[] aplausos;
        public AudioClip[] oooh;
        public AudioClip victoria;
        public AudioClip derrota;

        [Header("Interfaz y voces")]
        public AudioClip[] uiMover;
        public AudioClip[] uiAceptar;
        [Tooltip("Sílabas de galimatías: los personajes las encadenan con su propio tono")]
        public AudioClip[] voz;

        public static AudioClip Pick(AudioClip[] clips) =>
            clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
    }
}
