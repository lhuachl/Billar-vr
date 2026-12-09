using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// El oso polar disecado del bar ártico: comenta los tiros desde la pared, moviendo la mandíbula
    /// mientras habla con voz grave de galimatías.
    /// </summary>
    public sealed class BearCommentator : MonoBehaviour
    {
        public Transform jaw;
        public SpeechBubble bubble;
        [Tooltip("Apertura máxima de la mandíbula (grados sobre su X)")]
        public float jawOpen = 22f;
        [Range(0, 1)] public float talkChance = 0.7f;

        private TurnManager turns;
        private Quaternion jawRest;
        private float nextAllowed;

        private static readonly string[] Intro = { "Bienvenidos al Polo. Yo comento, vosotros falláis.", "Hace frío, pero esta partida va a estar caliente.", "¡Que empiece el espectáculo helado!" };
        private static readonly string[] PlayerPot = { "¡Qué tiro! Hasta se me ha erizado el pelo.", "Eso ha sido limpio como el hielo.", "¡Ooooh! ¡Al agujero!" };
        private static readonly string[] RivalPot = { "El pingüino no perdona.", "Aleteo perfecto del rival.", "Esto se pone frío para ti." };
        private static readonly string[] Foul = { "¡Falta! Eso no lo hace ni una foca.", "Uy, uy, uy... qué desastre.", "Me tapo los ojos. Bueno, no puedo." };
        private static readonly string[] Miss = { "Casi... casi.", "Ni frío ni caliente.", "Llevo treinta años colgado aquí y he visto peores. Pocos." };
        private static readonly string[] Weird = { "¿Esa bola acaba de salir por otra tronera?", "La luna manda, chavales.", "¡Hielo! ¡Hielo por todas partes!" };
        private static readonly string[] Win = { "¡Victoria! Que alguien me baje de esta pared para celebrarlo.", "¡Campeón del Polo!" };
        private static readonly string[] Lose = { "El pingüino se lleva la partida. Qué vergüenza polar.", "Otra vez será. Yo no me muevo de aquí." };

        public void Setup(TurnManager manager)
        {
            turns = manager;
            turns.ShotResolved += OnShot;
            turns.MatchEnded += OnEnd;
        }

        private void Awake()
        {
            if (jaw != null) jawRest = jaw.localRotation;
        }

        private void Start()
        {
            if (turns == null)
            {
                var tm = FindAnyObjectByType<TurnManager>();
                if (tm != null) Setup(tm);
            }
            Invoke(nameof(SayIntro), 3.5f);
        }

        private void OnDestroy()
        {
            if (turns == null) return;
            turns.ShotResolved -= OnShot;
            turns.MatchEnded -= OnEnd;
        }

        private void SayIntro() => Say(RivalProfile.Pick(Intro), 4f, true);

        private void OnShot(ShotReport r)
        {
            if (Random.value > talkChance) return;
            bool vsAI = turns.Rules != null && turns.Rules.VersusAI;
            string line;
            if (r.outcome.foul) line = RivalProfile.Pick(Foul);
            else if (r.record.pocketed.Count > 0) line = RivalProfile.Pick(r.shooter == 0 || !vsAI ? PlayerPot : RivalPot);
            else if (MoonPockets.PortalsThisShot > 0 || Random.value < 0.15f) line = RivalProfile.Pick(Weird);
            else line = RivalProfile.Pick(Miss);
            Say(line, 3f);
        }

        private void OnEnd(int winner) => Say(RivalProfile.Pick(winner == 0 ? Win : Lose), 5f, true);

        public void Say(string line, float seconds, bool force = false)
        {
            if (bubble == null || string.IsNullOrEmpty(line)) return;
            if (!force && Time.time < nextAllowed) return;
            nextAllowed = Time.time + seconds + 1f;
            bubble.Show(line, seconds);
        }

        private void Update()
        {
            if (jaw == null || bubble == null) return;
            float open = bubble.Speaking ? (0.5f + 0.5f * Mathf.Sin(Time.time * 22f)) * jawOpen : 0f;
            jaw.localRotation = Quaternion.Slerp(jaw.localRotation, jawRest * Quaternion.Euler(open, 0, 0), Time.deltaTime * 18f);
        }
    }
}
