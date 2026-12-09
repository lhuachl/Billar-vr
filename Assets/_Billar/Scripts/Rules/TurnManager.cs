using System;
using System.Collections;
using UnityEngine;

namespace Billar
{
    /// <summary>Lo que pasó en un tiro, para quien quiera reaccionar (rival, comentarista, logros...).</summary>
    public struct ShotReport
    {
        public int shooter;
        public ShotRecord record;
        public ShotOutcome outcome;
    }

    /// <summary>
    /// Orquesta la partida: turno del jugador o de la IA → bolas en movimiento → evaluar reglas → rarezas → siguiente turno.
    /// El modo (campaña, partida rápida, práctica, desafío) lo fija el MatchBootstrap antes de empezar.
    /// </summary>
    public sealed class TurnManager : MonoBehaviour
    {
        public enum State { Starting, PlayerAiming, PlacingCueBall, AITurn, BallsMoving, GameOver }

        public BallSet balls;
        public ShotTracker tracker;
        public CueStrike strike;
        public SeatedCueController player;
        public CueBallPlacer placer;
        public AIOpponent ai;
        public TableViewRig view;
        public Scoreboard scoreboard;
        public Toast toast;
        public PauseMenu pause;

        [Tooltip("Depuración: la IA juega por los dos jugadores")]
        public bool aiVsAi;
        public static bool DebugAiVsAi;

        [Tooltip("Tiempo máximo esperando a que paren las bolas")]
        public float maxShotSeconds = 30f;

        [Header("Partida")]
        public GameMode mode = GameMode.Campaign;
        public LevelDefinition level;
        /// <summary>Desafío en juego (modo Desafíos).</summary>
        public ChallengeDefinition challenge;
        public Material confettiMaterial;
        [TextArea] public string welcomeMessage = "¡Bienvenido a El Bar! Te toca sacar.";
        [Tooltip("Mecánicas raras del nivel")]
        public LevelModifier[] modifiers = new LevelModifier[0];

        public State Current { get; private set; } = State.Starting;
        public GameRules Rules { get; private set; }
        public int ShotsPlayed { get; private set; }
        /// <summary>Faltas de cada jugador (para las estrellas).</summary>
        public int[] Fouls { get; } = new int[2];

        public event Action<int> TurnStarted;
        public event Action<ShotReport> ShotResolved;
        public event Action<int> MatchEnded;

        private bool ballInHand;
        private bool[] isAI = { false, true };

        public bool IsAI(int p) => aiVsAi || DebugAiVsAi || isAI[p];
        public bool Practice => mode == GameMode.Practice;

        private void Start()
        {
            Time.timeScale = 1f;
            switch (mode)
            {
                case GameMode.Practice:
                    Rules = new FreePlayRules();
                    isAI = new[] { false, false };
                    break;
                case GameMode.Challenge when challenge != null:
                    Rules = new ChallengeRules(challenge);
                    isAI = new[] { false, false };
                    break;
                default:
                    Rules = new EightBallRules(0);
                    isAI = new[] { false, true };
                    break;
            }
            PinballBumpers.HitsThisShot = 0;
            MoonPockets.PortalsThisShot = 0;
            if (Rules is ChallengeRules) balls.Arrange(challenge); else balls.Rack();
            strike.BeforeStrike += tracker.BeginShot;
            player.ShotFired += OnShotFired;
            view.EnterFreeView(TableViewRig.YawOf(-view.table.transform.forward), false);
            scoreboard.Refresh(Rules, welcomeMessage);
            StartCoroutine(Intro());
        }

        private IEnumerator Intro()
        {
            foreach (var m in modifiers)
                if (m != null && m.isActiveAndEnabled) m.OnMatchStart(this);
            bool longIntro = modifiers.Length > 0 || mode != GameMode.Campaign || (level != null && level.number > 1);
            if (longIntro) toast.Show(welcomeMessage, 5f);
            yield return new WaitForSeconds(longIntro ? 2.5f : 1.0f);
            BeginTurn();
        }

        private void OnDestroy()
        {
            if (strike != null && tracker != null) strike.BeforeStrike -= tracker.BeginShot;
            if (player != null) player.ShotFired -= OnShotFired;
            foreach (var m in modifiers) if (m != null) m.OnMatchEnd(this);
        }

        private void BeginTurn() => StartCoroutine(BeginTurnRoutine());

        private IEnumerator BeginTurnRoutine()
        {
            if (Rules.GameOver) { Current = State.GameOver; yield break; }
            int p = Rules.CurrentPlayer;
            foreach (var m in modifiers)
                if (m != null && m.isActiveAndEnabled) yield return m.BeforeTurn(this, p);
            TurnStarted?.Invoke(p);

            if (ballInHand)
            {
                ballInHand = false;
                if (IsAI(p))
                {
                    Current = State.AITurn;
                    WatchFromSide();
                    ai.PlaceCueBall(Rules.TargetBalls(p), () => StartAITurn(p));
                }
                else
                {
                    BeginPlacing(null);
                }
                yield break;
            }

            if (IsAI(p)) StartAITurn(p);
            else StartPlayerAim();
        }

        /// <summary>Bola en mano del jugador: colocar la blanca y, después, apuntar (B vuelve a colocarla).</summary>
        private void BeginPlacing(Vector3? start)
        {
            Current = State.PlacingCueBall;
            placer.Begin(AimAfterPlacing, start);
            toast.Show("Bola en mano: mueve la blanca con el joystick y pulsa el gatillo para colocarla");
        }

        private void AimAfterPlacing()
        {
            StartPlayerAim();
            Vector3 placedAt = balls.Cue.transform.position;
            player.onBack = () => BeginPlacing(placedAt);
            toast.Show("Blanca colocada. Apunta y mantén el gatillo para golpear · B: recolocar", 4f);
        }

        private void StartPlayerAim()
        {
            Current = State.PlayerAiming;
            player.BeginAiming(InitialYaw(Rules.CurrentPlayer));
            if (ShotsPlayed == 0 && mode == GameMode.Campaign && (level == null || level.number <= 1))
                toast.Show("Joystick derecho: apuntar · Mantén el gatillo: potencia · Suelta: golpear", 4.5f);
        }

        private void StartAITurn(int p)
        {
            Current = State.AITurn;
            if (!view.FreeView) WatchFromSide();
            ai.TakeTurn(Rules.TargetBalls(p), Rules.IsBreak, OnShotFired);
        }

        /// <summary>Lleva al jugador a la vista libre desde el lateral (para ver jugar al rival o una escena).</summary>
        public void WatchFromSide()
        {
            if (DebugAiVsAi || aiVsAi) return;
            view.EnterFreeView(TableViewRig.YawOf(-view.table.transform.forward));
        }

        /// <summary>Dirección inicial del taco: en el saque hacia el triángulo, si no hacia la bola propia más cercana.</summary>
        private float InitialYaw(int p)
        {
            Vector3 cue = balls.Cue.transform.position;
            if (Rules.IsBreak) return TableViewRig.YawOf(balls.table.FootSpot - cue);
            Ball best = null;
            float bestD = float.MaxValue;
            foreach (int n in Rules.TargetBalls(p))
            {
                var b = balls.Get(n);
                if (b == null || !b.InPlay) continue;
                float d = (b.transform.position - cue).sqrMagnitude;
                if (d < bestD) { bestD = d; best = b; }
            }
            Vector3 dir = best != null ? best.transform.position - cue : balls.table.Center - cue;
            return TableViewRig.YawOf(dir);
        }

        private void OnShotFired()
        {
            if (Current == State.BallsMoving) return;
            Current = State.BallsMoving;
            ShotsPlayed++;
            StartCoroutine(WaitForBallsThenEvaluate());
        }

        private IEnumerator WaitForBallsThenEvaluate()
        {
            int shooter = Rules.CurrentPlayer;
            yield return new WaitForSeconds(0.3f);
            float elapsed = 0, still = 0;
            while (true)
            {
                elapsed += Time.deltaTime;
                still = balls.AnyMoving() ? 0 : still + Time.deltaTime;
                if (still > 0.45f) break;
                if (elapsed > maxShotSeconds) { balls.ForceStopAll(); break; }
                yield return null;
            }

            var record = tracker.EndShot();
            record.bumperHits = PinballBumpers.HitsThisShot;
            record.portals = MoonPockets.PortalsThisShot;
            var outcome = Rules.Evaluate(record);
            foreach (int n in outcome.respot) balls.Respot(balls.Get(n));
            if (record.cueBallScratched) balls.Cue.Park();
            if (outcome.foul) Fouls[shooter]++;

            scoreboard.Refresh(Rules, outcome.message);
            toast.Show(outcome.message);
            var sfx = BillarAudio.Instance;
            if (sfx != null && !outcome.gameOver)
            {
                if (outcome.foul) { sfx.PlayFoul(); if (record.cueBallScratched) sfx.PlayOoh(); }
                else if (record.pocketed.Count >= 2) sfx.PlayApplause(0.45f);
            }
            ShotResolved?.Invoke(new ShotReport { shooter = shooter, record = record, outcome = outcome });

            if (outcome.gameOver)
            {
                Current = State.GameOver;
                MatchEnded?.Invoke(outcome.winner);
                bool celebrate = outcome.winner == 0;
                JukeboxMusic.Instance?.PlayResult(celebrate);
                if (celebrate) { Confetti.Burst(balls.table.Center, confettiMaterial); sfx?.PlayApplause(0.85f); }
                else sfx?.PlayOoh();
                yield return new WaitForSeconds(1.6f);
                FinishMatch(outcome);
                yield break;
            }

            ballInHand = outcome.ballInHand || record.cueBallScratched;
            yield return new WaitForSeconds(1.0f);
            foreach (var m in modifiers)
                if (m != null && m.isActiveAndEnabled) yield return m.AfterShot(this, record, outcome);
            BeginTurn();
        }

        /// <summary>Estrellas del jugador: ★ ganar · ★★ con ≤2 faltas · ★★★ sin faltas.</summary>
        public static int StarsFor(bool won, int fouls) => !won ? 0 : 1 + (fouls <= 2 ? 1 : 0) + (fouls == 0 ? 1 : 0);

        private void FinishMatch(ShotOutcome outcome)
        {
            if (Rules is ChallengeRules cr)
            {
                bool ok = outcome.winner == 0;
                bool better = ok && SaveSystem.RecordChallenge(challenge.id, cr.Stars);
                int idx = MatchSetup.Challenge;
                var list = MatchSetup.Challenges;
                bool more = list != null && idx + 1 < list.Length;
                pause.ShowChallengeOver(ok, outcome.message, cr.Stars, better,
                    more ? (System.Action)(() => MatchSetup.PlayChallenge(list, idx + 1)) : null,
                    more ? "Siguiente: " + list[idx + 1].title : "Siguiente desafío");
                return;
            }
            bool won = outcome.winner == 0;
            int stars = StarsFor(won, Fouls[0]);
            bool improved = false;
            if (mode == GameMode.Campaign && level != null) improved = SaveSystem.RecordLevel(level, stars);
            bool hasNext = mode == GameMode.Campaign && level != null && level.next != null && won;
            pause.ShowGameOver(Rules, outcome.message, stars, improved, hasNext ? level.next : null);
        }

        /// <summary>Práctica: vuelve a poner las 15 bolas en triángulo.</summary>
        public void ResetRack()
        {
            if (!Practice || Current == State.BallsMoving) return;
            if (Rules is FreePlayRules free) free.Reset();
            player.EndAiming();
            placer.Cancel();
            ballInHand = false;
            balls.Rack();
            scoreboard.Refresh(Rules, "Bolas recolocadas.");
            BeginTurn();
        }

        private void FixedUpdate()
        {
            // Desafíos con zona (túnel del molino...): anotar las bolas que la cruzan durante el tiro.
            if (challenge == null || !challenge.needZone || Current != State.BallsMoving || !tracker.Recording) return;
            foreach (var b in balls.InPlay())
                if (challenge.InZone(balls.table.WorldToLocal2D(b.transform.position))) tracker.Current.zoneBalls.Add(b.number);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            // Mientras no apunta el jugador, puede mirar la mesa desde donde quiera.
            if (Current == State.BallsMoving || Current == State.AITurn || Current == State.GameOver)
            {
                if (BillarInput.ButtonADown && !view.FreeView) view.EnterFreeViewFromCurrent();
                if (view.FreeView)
                {
                    Vector2 s = BillarInput.LeftStick.sqrMagnitude > BillarInput.RightStick.sqrMagnitude ? BillarInput.LeftStick : BillarInput.RightStick;
                    view.UpdateFreeView(s);
                }
            }
        }
    }
}
