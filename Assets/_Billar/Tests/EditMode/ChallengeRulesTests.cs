using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Billar.Tests
{
    /// <summary>Reglas de los desafíos y que las bolas de cada desafío construido caben en su mesa.</summary>
    public class ChallengeRulesTests
    {
        private static ChallengeDefinition Def(params int[] targets)
        {
            var c = ScriptableObject.CreateInstance<ChallengeDefinition>();
            c.targets = targets;
            var spots = new ChallengeDefinition.BallSpot[targets.Length + 1];
            for (int i = 0; i < targets.Length; i++) spots[i] = new ChallengeDefinition.BallSpot(targets[i], 0, 0);
            spots[targets.Length] = new ChallengeDefinition.BallSpot(8, 0.5f, 0);
            c.balls = spots;
            return c;
        }

        private static ShotRecord Shot(int first, params int[] pocketed)
        {
            var r = new ShotRecord { firstContact = first };
            foreach (int n in pocketed) { r.pocketed.Add(n); r.pocketOf[n] = 0; }
            return r;
        }

        [Test]
        public void WinFirstShotGivesThreeStars()
        {
            var rules = new ChallengeRules(Def(1));
            var o = rules.Evaluate(Shot(1, 1));
            Assert.IsTrue(o.gameOver);
            Assert.AreEqual(0, o.winner);
            Assert.AreEqual(3, rules.Stars);
        }

        [Test]
        public void StarsDropWithExtraShotsAndRunOut()
        {
            var c = Def(1); c.par = 1;
            var rules = new ChallengeRules(c);
            Assert.IsFalse(rules.Evaluate(Shot(1)).gameOver);
            var o = rules.Evaluate(Shot(1, 1));
            Assert.AreEqual(0, o.winner);
            Assert.AreEqual(2, rules.Stars);

            var lose = new ChallengeRules(Def(1));
            lose.Evaluate(Shot(1)); lose.Evaluate(Shot(1));
            var last = lose.Evaluate(Shot(1));
            Assert.IsTrue(last.gameOver);
            Assert.AreEqual(1, last.winner);
        }

        [Test]
        public void ScratchEightAndWrongPocketFail()
        {
            var scratch = Shot(1, 1); scratch.cueBallScratched = true;
            Assert.AreEqual(1, new ChallengeRules(Def(1)).Evaluate(scratch).winner);
            Assert.AreEqual(1, new ChallengeRules(Def(1)).Evaluate(Shot(1, 8)).winner);
            var c = Def(1); c.pocket = 3;
            Assert.AreEqual(1, new ChallengeRules(c).Evaluate(Shot(1, 1)).winner);
        }

        [Test]
        public void OrderFirstContactCushionsBumpersPortalZone()
        {
            var ord = Def(9, 10); ord.inOrder = true;
            Assert.AreEqual(1, new ChallengeRules(ord).Evaluate(Shot(10, 10)).winner);

            var fc = Def(8); fc.firstContact = 2;
            Assert.AreEqual(1, new ChallengeRules(fc).Evaluate(Shot(8, 8)).winner);

            var cus = Def(5); cus.minCushions = 1;
            var bank = Shot(5, 5); bank.cushionsOf[5] = 1;
            Assert.AreEqual(1, new ChallengeRules(cus).Evaluate(Shot(5, 5)).winner);
            Assert.AreEqual(0, new ChallengeRules(cus).Evaluate(bank).winner);

            var bump = Def(6); bump.minBumpers = 2;
            var hit = Shot(6, 6); hit.bumperHits = 2;
            Assert.AreEqual(0, new ChallengeRules(bump).Evaluate(hit).winner);

            var portal = Def(14); portal.needPortal = true; portal.par = 2;
            var rp = new ChallengeRules(portal);
            var s1 = Shot(14); s1.portals = 1;
            Assert.IsFalse(rp.Evaluate(s1).gameOver);
            Assert.AreEqual(0, rp.Evaluate(Shot(14, 14)).winner);

            var zone = Def(9); zone.needZone = true;
            Assert.AreEqual(1, new ChallengeRules(zone).Evaluate(Shot(9, 9)).winner);
            var through = Shot(9, 9); through.zoneBalls.Add(0);
            Assert.AreEqual(0, new ChallengeRules(zone).Evaluate(through).winner);
        }

        [Test]
        public void BuiltChallengesFitTheirTables()
        {
            var guids = AssetDatabase.FindAssets("t:ChallengeDefinition", new[] { "Assets/_Billar/Data/Desafios" });
            Assert.GreaterOrEqual(guids.Length, 14, "Faltan desafíos (ejecuta Billar → Construir todo)");
            var go = new GameObject("MesaTest");
            var geo = go.AddComponent<TableGeometry>();
            try
            {
                foreach (var g in guids)
                {
                    var c = AssetDatabase.LoadAssetAtPath<ChallengeDefinition>(AssetDatabase.GUIDToAssetPath(g));
                    geo.definition = c.table;
                    var all = new System.Collections.Generic.List<Vector2> { c.cue };
                    foreach (var b in c.balls) all.Add(b.pos);
                    for (int i = 0; i < all.Count; i++)
                    {
                        Assert.IsTrue(geo.IsInsidePlayArea(all[i], 0.005f), $"{c.id}: bola {i} fuera del paño {all[i]}");
                        Assert.Less(geo.PocketAt(geo.LocalToBallWorld(all[i])), 0, $"{c.id}: bola {i} encima de una tronera");
                        Assert.IsFalse(geo.InWater(geo.LocalToBallWorld(all[i])), $"{c.id}: bola {i} en el agua");
                        for (int j = 0; j < i; j++)
                            Assert.Greater(Vector2.Distance(all[i], all[j]), TableGeometry.BallRadius * 2.05f, $"{c.id}: bolas {i} y {j} solapadas");
                    }
                    foreach (int t in c.targets)
                        Assert.IsTrue(System.Array.Exists(c.balls, b => b.number == t), $"{c.id}: el objetivo {t} no está en la mesa");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
