using UnityEngine;

namespace Billar
{
    /// <summary>Un rival: modelo, voz y frases para cada situación.</summary>
    [CreateAssetMenu(menuName = "Billar/Rival", fileName = "Rival")]
    public sealed class RivalProfile : ScriptableObject
    {
        public string displayName = "Rival";
        [TextArea] public string tagline;
        public GameObject prefab;
        /// <summary>Juega con el rifle-taco láser en vez de un taco normal.</summary>
        public bool rifleCue;
        [Tooltip("Tono de la voz de galimatías (1 = normal)")]
        public float voicePitch = 1f;
        [Tooltip("Velocidad de la voz (sílabas por segundo)")]
        public float voiceRate = 9f;

        [Header("Frases")]
        [TextArea] public string[] intro = new string[0];
        [TextArea] public string[] goodShot = new string[0];
        [TextArea] public string[] miss = new string[0];
        [TextArea] public string[] foul = new string[0];
        [TextArea] public string[] playerFoul = new string[0];
        [TextArea] public string[] playerGoodShot = new string[0];
        [TextArea] public string[] win = new string[0];
        [TextArea] public string[] lose = new string[0];
        [TextArea] public string[] weird = new string[0];

        public static string Pick(string[] lines) => lines == null || lines.Length == 0 ? null : lines[Random.Range(0, lines.Length)];
    }
}
