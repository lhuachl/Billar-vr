using NUnit.Framework;

namespace Billar.Tests
{
    public class EightBallRulesTests
    {
        private static ShotRecord Shot(int first, bool cushion = true, int[] pocketed = null, bool scratch = false, int[] off = null)
        {
            var r = new ShotRecord { firstContact = first, cushionAfterContact = cushion, cueBallScratched = scratch };
            if (pocketed != null) r.pocketed.AddRange(pocketed);
            if (off != null) r.offTable.AddRange(off);
            return r;
        }

        /// <summary>Saque sin meter nada y el humano mete la 3: humano = lisas.</summary>
        private static EightBallRules HumanSolids()
        {
            var rules = new EightBallRules(0);
            rules.Evaluate(Shot(1));                      // saque del humano, nada entra → turno IA
            rules.Evaluate(Shot(9));                      // IA no mete → turno humano
            rules.Evaluate(Shot(3, pocketed: new[] { 3 })); // humano mete la 3 → lisas
            return rules;
        }

        [Test]
        public void Break_NoPocket_PassesTurn_TableStaysOpen()
        {
            var rules = new EightBallRules(0);
            var o = rules.Evaluate(Shot(1, cushion: false));
            Assert.IsFalse(o.foul, "Un saque sin banda no es falta");
            Assert.IsFalse(o.turnContinues);
            Assert.AreEqual(1, rules.CurrentPlayer);
            Assert.IsTrue(rules.TableOpen);
            Assert.IsFalse(rules.IsBreak);
        }

        [Test]
        public void Break_Pocketing_KeepsTurn_ButTableStaysOpen()
        {
            var rules = new EightBallRules(0);
            var o = rules.Evaluate(Shot(1, pocketed: new[] { 4 }));
            Assert.IsTrue(o.turnContinues);
            Assert.IsTrue(rules.TableOpen);
            Assert.AreEqual(0, rules.CurrentPlayer);
            Assert.IsFalse(rules.IsOnTable(4));
        }

        [Test]
        public void Break_EightPocketed_IsRespotted()
        {
            var rules = new EightBallRules(0);
            var o = rules.Evaluate(Shot(1, pocketed: new[] { 8 }));
            Assert.IsFalse(o.gameOver);
            Assert.Contains(8, o.respot);
            Assert.IsTrue(rules.IsOnTable(8));
        }

        [Test]
        public void OpenTable_FirstLegalPocket_AssignsGroups()
        {
            var rules = HumanSolids();
            Assert.AreEqual(BallGroup.Solids, rules.GroupOf(0));
            Assert.AreEqual(BallGroup.Stripes, rules.GroupOf(1));
            Assert.AreEqual(0, rules.CurrentPlayer, "Mete bola → sigue tirando");
            Assert.AreEqual(6, rules.RemainingInGroup(0));
        }

        [Test]
        public void Foul_Scratch_GivesBallInHand()
        {
            var rules = HumanSolids();
            var o = rules.Evaluate(Shot(2, pocketed: new[] { 2 }, scratch: true));
            Assert.IsTrue(o.foul);
            Assert.IsTrue(o.ballInHand);
            Assert.IsFalse(o.turnContinues);
            Assert.AreEqual(1, rules.CurrentPlayer);
        }

        [Test]
        public void Foul_NoContact()
        {
            var rules = HumanSolids();
            var o = rules.Evaluate(Shot(-1, cushion: false));
            Assert.IsTrue(o.foul);
            Assert.AreEqual(1, rules.CurrentPlayer);
        }

        [Test]
        public void Foul_WrongBallFirst()
        {
            var rules = HumanSolids();
            var o = rules.Evaluate(Shot(12, pocketed: new[] { 2 }));
            Assert.IsTrue(o.foul);
            Assert.IsTrue(o.ballInHand);
        }

        [Test]
        public void Foul_NoCushionAfterContact()
        {
            var rules = HumanSolids();
            var o = rules.Evaluate(Shot(2, cushion: false));
            Assert.IsTrue(o.foul);
        }

        [Test]
        public void Foul_OpenTable_EightFirst()
        {
            var rules = new EightBallRules(0);
            rules.Evaluate(Shot(1));
            var o = rules.Evaluate(Shot(8));
            Assert.IsTrue(o.foul);
        }

        [Test]
        public void PocketingOnlyOpponentBall_EndsTurn_NoFoul()
        {
            var rules = HumanSolids();
            var o = rules.Evaluate(Shot(2, pocketed: new[] { 10 }));
            Assert.IsFalse(o.foul);
            Assert.IsFalse(o.turnContinues);
            Assert.IsFalse(rules.IsOnTable(10));
        }

        [Test]
        public void EightEarly_Loses()
        {
            var rules = HumanSolids();
            var o = rules.Evaluate(Shot(2, pocketed: new[] { 8 }));
            Assert.IsTrue(o.gameOver);
            Assert.AreEqual(1, o.winner);
        }

        [Test]
        public void LastGroupBallAndEightSameShot_Loses()
        {
            var rules = HumanSolids();
            rules.Evaluate(Shot(1, pocketed: new[] { 1, 2, 4, 5, 6 }));
            var o = rules.Evaluate(Shot(7, pocketed: new[] { 7, 8 }));
            Assert.IsTrue(o.gameOver);
            Assert.AreEqual(1, o.winner);
        }

        [Test]
        public void EightAfterClearing_Wins()
        {
            var rules = HumanSolids();
            rules.Evaluate(Shot(1, pocketed: new[] { 1, 2, 4, 5, 6, 7 }));
            Assert.IsTrue(rules.GroupCleared(0));
            CollectionAssert.AreEqual(new[] { 8 }, rules.TargetBalls(0));
            var o = rules.Evaluate(Shot(8, pocketed: new[] { 8 }));
            Assert.IsTrue(o.gameOver);
            Assert.AreEqual(0, o.winner);
        }

        [Test]
        public void EightWithScratch_Loses()
        {
            var rules = HumanSolids();
            rules.Evaluate(Shot(1, pocketed: new[] { 1, 2, 4, 5, 6, 7 }));
            var o = rules.Evaluate(Shot(8, pocketed: new[] { 8 }, scratch: true));
            Assert.IsTrue(o.gameOver);
            Assert.AreEqual(1, o.winner);
        }

        [Test]
        public void AfterClearing_HittingOwnColorFirst_IsFoul()
        {
            var rules = HumanSolids();
            rules.Evaluate(Shot(1, pocketed: new[] { 1, 2, 4, 5, 6, 7 }));
            var o = rules.Evaluate(Shot(11));
            Assert.IsTrue(o.foul);
        }

        [Test]
        public void JumpedBall_IsRespotted()
        {
            var rules = HumanSolids();
            var o = rules.Evaluate(Shot(2, off: new[] { 5 }));
            Assert.Contains(5, o.respot);
            Assert.IsTrue(rules.IsOnTable(5));
        }
    }
}
