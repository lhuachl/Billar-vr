using System.Collections.Generic;
using System.Linq;

namespace Billar
{
    /// <summary>
    /// Bola 8 (reglas de bar simplificadas):
    /// - Saque: la mesa queda abierta aunque se meta bola; si se mete la 8 en el saque se vuelve a colocar.
    /// - Mesa abierta: el primer tiro legal que mete una bola asigna ese grupo al tirador.
    /// - Falta: blanca dentro o fuera, no tocar bola, tocar primero una bola que no es tuya,
    ///   o que tras el contacto ninguna bola toque banda y no se meta nada. Falta = bola en mano para el rival.
    /// - Ganas metiendo la 8 sin falta cuando ya no te quedan bolas de tu grupo. Pierdes si metes la 8 antes o con falta.
    /// </summary>
    public sealed class EightBallRules : GameRules
    {
        private readonly HashSet<int> onTable = new HashSet<int>();
        private readonly BallGroup[] groups = { BallGroup.None, BallGroup.None };

        public EightBallRules(int firstPlayer = 0, string[] playerNames = null)
        {
            if (playerNames != null) Names = playerNames;
            for (int i = 1; i <= 15; i++) onTable.Add(i);
            CurrentPlayer = firstPlayer;
            IsBreak = true;
        }

        public BallGroup GroupOf(int player) => groups[player];
        public bool TableOpen => groups[0] == BallGroup.None;
        public override bool IsOnTable(int ball) => onTable.Contains(ball);

        public static bool IsSolid(int n) => n >= 1 && n <= 7;
        public static bool IsStripe(int n) => n >= 9 && n <= 15;
        public static BallGroup GroupOfBall(int n) => IsSolid(n) ? BallGroup.Solids : IsStripe(n) ? BallGroup.Stripes : BallGroup.None;
        public static string GroupName(BallGroup g) => g == BallGroup.Solids ? "Lisas" : g == BallGroup.Stripes ? "Rayadas" : "Mesa abierta";

        public int RemainingInGroup(int player)
        {
            var g = groups[player];
            if (g == BallGroup.None) return -1;
            return onTable.Count(n => GroupOfBall(n) == g);
        }

        public bool GroupCleared(int player) => groups[player] != BallGroup.None && RemainingInGroup(player) == 0;

        public override List<int> TargetBalls(int player)
        {
            if (groups[player] == BallGroup.None) return onTable.Where(n => n != 8).ToList();
            if (GroupCleared(player)) return onTable.Contains(8) ? new List<int> { 8 } : new List<int>();
            return onTable.Where(n => GroupOfBall(n) == groups[player]).ToList();
        }

        public override string Describe(int player)
        {
            var g = groups[player];
            if (g == BallGroup.None) return "Mesa abierta";
            if (GroupCleared(player)) return GroupName(g) + " · ¡a por la 8!";
            int left = RemainingInGroup(player);
            return GroupName(g) + " · quedan " + left;
        }

        public override ShotOutcome Evaluate(ShotRecord r)
        {
            var o = new ShotOutcome();
            if (GameOver) { o.gameOver = true; o.winner = Winner; return o; }

            int shooter = CurrentPlayer;
            int opponent = 1 - shooter;
            bool wasBreak = IsBreak;
            bool wasOpen = TableOpen;
            bool shooterClearedBefore = GroupCleared(shooter);
            bool eightPocketed = r.pocketed.Contains(8);
            bool eightOffTable = r.offTable.Contains(8);

            // ---- Faltas ----
            string foul = null;
            if (r.cueBallScratched) foul = "Falta: la blanca se fue";
            else if (r.firstContact < 0) foul = "Falta: no tocaste ninguna bola";
            else if (!wasBreak)
            {
                if (wasOpen)
                {
                    if (r.firstContact == 8) foul = "Falta: con la mesa abierta no puedes tocar primero la 8";
                }
                else if (shooterClearedBefore)
                {
                    if (r.firstContact != 8) foul = "Falta: tenías que tocar primero la 8";
                }
                else if (GroupOfBall(r.firstContact) != groups[shooter])
                {
                    foul = "Falta: tocaste primero una bola del rival";
                }
                if (foul == null && r.pocketed.Count == 0 && !r.cushionAfterContact)
                    foul = "Falta: ninguna bola tocó banda";
            }
            o.foul = foul != null;
            o.foulReason = foul;

            // ---- Actualizar bolas en mesa ----
            foreach (int n in r.pocketed) onTable.Remove(n);
            foreach (int n in r.offTable)
            {
                if (n == 8 && !wasBreak) { onTable.Remove(8); continue; }
                o.respot.Add(n); // las bolas saltadas se vuelven a colocar
            }

            // ---- La 8 ----
            if (eightPocketed || (eightOffTable && !wasBreak))
            {
                if (wasBreak)
                {
                    onTable.Add(8);
                    if (!o.respot.Contains(8)) o.respot.Add(8);
                }
                else
                {
                    bool win = shooterClearedBefore && !o.foul && eightPocketed;
                    GameOver = true;
                    Winner = win ? shooter : opponent;
                    IsBreak = false;
                    o.gameOver = true;
                    o.winner = Winner;
                    string why = win ? "" : !eightPocketed ? "la 8 salió de la mesa"
                        : !shooterClearedBefore ? "la 8 entró antes de tiempo" : "la 8 entró con falta";
                    if (!VersusAI) o.message = win ? Names[shooter] + " mete la 8. ¡Gana " + Names[shooter] + "!" : Names[shooter] + " pierde: " + why + ". ¡Gana " + Names[opponent] + "!";
                    else if (win) o.message = shooter == 0 ? "¡Metiste la 8! ¡Ganaste!" : "El rival metió la 8. Perdiste.";
                    else o.message = shooter == 0 ? "Perdiste: " + why + "." : "¡Ganaste! Al rival: " + why + ".";
                    return o;
                }
            }

            // ---- Asignación de grupos ----
            var pocketedColor = r.pocketed.Where(n => n != 8).ToList();
            if (wasOpen && !wasBreak && !o.foul && pocketedColor.Count > 0)
            {
                var g = GroupOfBall(pocketedColor[0]);
                groups[shooter] = g;
                groups[opponent] = g == BallGroup.Solids ? BallGroup.Stripes : BallGroup.Solids;
                o.groupsAssigned = true;
            }

            // ---- ¿Sigue tirando? ----
            if (o.foul) o.turnContinues = false;
            else if (wasBreak || TableOpen) o.turnContinues = pocketedColor.Count > 0;
            else o.turnContinues = pocketedColor.Any(n => GroupOfBall(n) == groups[shooter]);

            IsBreak = false;
            if (!o.turnContinues) CurrentPlayer = opponent;
            o.ballInHand = o.foul;

            // ---- Mensaje ----
            if (o.foul) o.message = foul + ". Bola en mano para " + Para(opponent) + ".";
            else if (o.groupsAssigned) o.message = (VersusAI ? (shooter == 0 ? "Juegas con " : "El rival juega con ") : Names[shooter] + " juega con ") + GroupName(groups[shooter]).ToLower() + ".";
            else if (o.turnContinues) o.message = VersusAI ? (shooter == 0 ? "¡Bien! Sigue tirando." : "El rival sigue tirando.") : "¡Bien! " + Names[shooter] + " sigue.";
            else o.message = TurnOf(CurrentPlayer) + ".";
            return o;
        }
    }
}
