using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Bocadillo sobre la cabeza de un personaje: mira siempre al jugador y "habla" con una voz de galimatías
    /// procedural (sílabas sintetizadas en <see cref="BillarAudio"/>).
    /// </summary>
    public sealed class SpeechBubble : MonoBehaviour
    {
        public TMP_Text text;
        public CanvasGroup group;
        public float voicePitch = 1f;
        public float syllablesPerSecond = 9f;

        /// <summary>¿Sigue «hablando»? (el oso mueve la mandíbula mientras tanto).</summary>
        public bool Speaking => syllablesLeft > 0;

        private Transform head;
        private float hideAt;
        private int syllablesLeft;
        private float nextSyllable;

        private void Awake()
        {
            if (group != null) group.alpha = 0;
        }

        public void Show(string line, float seconds)
        {
            if (string.IsNullOrEmpty(line)) return;
            text.text = line;
            hideAt = Time.time + Mathf.Max(seconds, line.Length * 0.06f);
            // Una sílaba cada ~3 letras, con un máximo para frases largas.
            syllablesLeft = Mathf.Clamp(line.Length / 3, 3, 28);
            nextSyllable = Time.time;
        }

        private void LateUpdate()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            float target = Time.time < hideAt ? 1f : 0f;
            if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, target, Time.deltaTime * 5f);
            if (head != null)
            {
                Vector3 to = transform.position - head.position;
                to.y = 0;
                if (to.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(to);
            }
            if (syllablesLeft > 0 && Time.time >= nextSyllable)
            {
                syllablesLeft--;
                nextSyllable = Time.time + 1f / syllablesPerSecond * Random.Range(0.8f, 1.25f);
                BillarAudio.Instance?.PlayVoice(transform.position, voicePitch);
            }
        }
    }
}
