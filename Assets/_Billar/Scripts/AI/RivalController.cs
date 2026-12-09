using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Personaje del rival: reproduce sus animaciones (Idle, Walk, Aim, Celebrate, Angry) según lo que pasa en la
    /// partida y dice sus frases (bocadillo + voz) si tiene un <see cref="SpeechBubble"/>.
    /// </summary>
    public sealed class RivalController : MonoBehaviour
    {
        public Animator animator;
        public SpeechBubble bubble;

        public RivalProfile Profile { get; private set; }
        private TurnManager turns;
        private string current;
        private float reactUntil;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (bubble == null) bubble = GetComponentInChildren<SpeechBubble>(true);
        }

        public void Setup(RivalProfile profile, TurnManager turnManager)
        {
            Profile = profile;
            turns = turnManager;
            if (bubble != null) bubble.voicePitch = profile.voicePitch;
            turns.ShotResolved += OnShot;
            turns.MatchEnded += OnMatchEnded;
        }

        private void Start()
        {
            Play("Idle");
            if (Profile != null) Invoke(nameof(SayIntro), 1.2f);
        }

        private void SayIntro() => Say(RivalProfile.Pick(Profile.intro), 4f);

        private void OnDestroy()
        {
            if (turns == null) return;
            turns.ShotResolved -= OnShot;
            turns.MatchEnded -= OnMatchEnded;
        }

        public void Play(string state, bool force = false)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            if (!force && current == state) return;
            current = state;
            animator.CrossFadeInFixedTime(state, 0.2f);
        }

        /// <summary>Reacción breve; luego vuelve a reposo.</summary>
        public void React(string state, float seconds = 2.2f)
        {
            Play(state, true);
            reactUntil = Time.time + seconds;
        }

        public void Say(string line, float seconds = 3f)
        {
            if (string.IsNullOrEmpty(line) || bubble == null) return;
            bubble.Show(line, seconds);
        }

        private void Update()
        {
            if (reactUntil > 0 && Time.time > reactUntil)
            {
                reactUntil = 0;
                Play("Idle");
            }
        }

        private void OnShot(ShotReport r)
        {
            if (Profile == null || r.outcome.gameOver) return;
            bool rivalShot = r.shooter == 1;
            int pocketed = r.record.pocketed.Count;
            if (rivalShot)
            {
                if (r.outcome.foul) { React("Angry"); Say(RivalProfile.Pick(Profile.foul)); }
                else if (pocketed > 0) { React("Celebrate", 1.6f); Say(RivalProfile.Pick(Profile.goodShot)); }
                else Say(RivalProfile.Pick(Profile.miss));
            }
            else
            {
                if (r.outcome.foul) { React("Celebrate", 1.4f); Say(RivalProfile.Pick(Profile.playerFoul)); }
                else if (pocketed > 1 || (pocketed > 0 && Random.value < 0.4f)) { React("Angry", 1.6f); Say(RivalProfile.Pick(Profile.playerGoodShot)); }
            }
        }

        private void OnMatchEnded(int winner)
        {
            if (Profile == null) return;
            if (winner == 1) { React("Celebrate", 6f); Say(RivalProfile.Pick(Profile.win), 5f); }
            else { React("Angry", 6f); Say(RivalProfile.Pick(Profile.lose), 5f); }
        }
    }
}
