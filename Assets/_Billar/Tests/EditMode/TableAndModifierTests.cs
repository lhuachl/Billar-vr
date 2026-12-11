using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Billar.Tests
{
    /// <summary>Geometría de las 5 mesas, troneras lunares, práctica libre y guardado del progreso.</summary>
    public class TableAndModifierTests
    {
        private static readonly string[] Tables = { "MesaNormal", "MesaCircular", "MesaEstrella", "MesaMinigolf", "MesaCircuito" };

        /// <summary>Distancia (en planta) de un punto a la isla central del circuito: estadio de semilargo 0.7 y radio 0.15.</summary>
        private static float DistanceToIsland(Vector2 p) => TableGeometry.DistanceToSegment(p, new Vector2(-0.7f, 0), new Vector2(0.7f, 0)) - 0.15f;

        private static TableGeometry Load(string name, out GameObject go)
        {
            var def = AssetDatabase.LoadAssetAtPath<TableDefinition>($"Assets/_Billar/Data/Mesas/{name}.asset");
            Assert.IsNotNull(def, "Falta la definición " + name + " (ejecuta Billar → Construir todo)");
            go = new GameObject("MesaTest");
            var geo = go.AddComponent<TableGeometry>();
            geo.definition = def;
            return geo;
        }

        [Test]
        public void PointInPolygon_ConcaveStar()
        {
            // Estrella de 5 puntas: el centro y una punta dentro; el hueco entre puntas, fuera.
            var poly = new Vector2[10];
            for (int k = 0; k < 10; k++)
            {
                float a = Mathf.PI / 2 + k * Mathf.PI / 5;
                float r = k % 2 == 0 ? 1f : 0.4f;
                poly[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            Assert.IsTrue(TableGeometry.PointInPolygon(poly, Vector2.zero));
            Assert.IsTrue(TableGeometry.PointInPolygon(poly, new Vector2(0, 0.9f)));
            Assert.IsFalse(TableGeometry.PointInPolygon(poly, new Vector2(Mathf.Cos(Mathf.PI / 2 + Mathf.PI / 5), Mathf.Sin(Mathf.PI / 2 + Mathf.PI / 5)) * 0.8f));
            Assert.IsFalse(TableGeometry.PointInPolygon(poly, new Vector2(2, 0)));
        }

        [Test]
        public void EveryTable_PocketCentersAreCaptured_CenterIsNot()
        {
            foreach (var name in Tables)
            {
                var geo = Load(name, out var go);
                try
                {
                    for (int i = 0; i < geo.PocketCount; i++)
                        Assert.AreEqual(i, geo.PocketAt(geo.PocketWorld(i)), $"{name}: tronera {i}");
                    Assert.Greater(geo.PocketCount, 3, name);
                    Assert.AreEqual(-1, geo.PocketAt(geo.HeadSpot), name + ": punto de cabeza");
                    Assert.AreEqual(-1, geo.PocketAt(geo.FootSpot), name + ": punto de pie");
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void EveryTable_RackAndSpotsInsidePlayArea_AwayFromHazards()
        {
            foreach (var name in Tables)
            {
                var geo = Load(name, out var go);
                try
                {
                    var def = geo.definition;
                    Assert.IsTrue(geo.IsInsidePlayArea(def.headSpot), name + ": cabeza");
                    var rack = BallSet.RackLayout(def);
                    Assert.AreEqual(16, rack.Length, name + ": 15 bolas + la blanca");
                    foreach (var p in rack)
                    {
                        Assert.IsTrue(geo.IsInsidePlayArea(p), $"{name}: bola del triángulo fuera en {p}");
                        Assert.AreEqual(-1, geo.PocketAt(geo.LocalToBallWorld(p)), $"{name}: bola del triángulo en tronera {p}");
                        Assert.IsFalse(geo.InWater(geo.LocalToBallWorld(p)), $"{name}: bola del triángulo en el agua {p}");
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void Circuit_RackSpotsAndRaceLine_StayOnTheTrack()
        {
            var geo = Load("MesaCircuito", out var go);
            try
            {
                var def = geo.definition;
                float r = TableGeometry.BallRadius;
                Assert.Greater(DistanceToIsland(def.headSpot), r, "cabeza dentro de la isla");
                foreach (var p in BallSet.RackLayout(def))
                    Assert.Greater(DistanceToIsland(p), r, $"bola del triángulo sobre la isla en {p}");
                Assert.GreaterOrEqual(def.raceLine.Length, 3, "sin línea de carrera");
                foreach (var p in def.raceLine)
                {
                    Assert.IsTrue(geo.IsInsidePlayArea(p, 0.04f), $"línea de carrera fuera de la pista en {p}");
                    Assert.Greater(DistanceToIsland(p), 0.08f, $"línea de carrera pegada a la isla en {p}");
                }
                Assert.IsTrue(def.bumpers, "las pilas de neumáticos cuentan como topes");
                Assert.IsTrue(ModifierInfo.CompatibleWith(ModifierKind.RcCars, def));
                var normal = AssetDatabase.LoadAssetAtPath<TableDefinition>("Assets/_Billar/Data/Mesas/MesaNormal.asset");
                Assert.IsFalse(ModifierInfo.CompatibleWith(ModifierKind.RcCars, normal), "los coches necesitan una pista");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void InsideObstacle_DetectsObstacleColliders()
        {
            int layer = LayerMask.NameToLayer(BillarLayers.ObstacleName);
            Assume.That(layer >= 0, "falta la capa de obstáculos");
            var go = new GameObject("ObstaculoTest");
            try
            {
                go.layer = layer;
                go.transform.position = new Vector3(50f, 0f, 50f);
                go.AddComponent<BoxCollider>().size = new Vector3(0.2f, 0.1f, 0.2f);
                Physics.SyncTransforms();
                Assert.IsTrue(BallSet.InsideObstacle(new Vector3(50f, 0.03f, 50f)), "dentro del obstáculo");
                Assert.IsTrue(BallSet.InsideObstacle(new Vector3(50.12f, 0.03f, 50f)), "rozando el obstáculo");
                Assert.IsFalse(BallSet.InsideObstacle(new Vector3(50.5f, 0.03f, 50f)), "lejos del obstáculo");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EveryModifierKind_HasASpanishName_AndChaosPoolIsValid()
        {
            foreach (ModifierKind k in System.Enum.GetValues(typeof(ModifierKind)))
                Assert.IsFalse(string.IsNullOrEmpty(ModifierInfo.Name(k)), k.ToString());
            Assert.AreEqual("Derrape", ModifierInfo.Name(ModifierKind.Drift));
            Assert.AreEqual("Coches teledirigidos", ModifierInfo.Name(ModifierKind.RcCars));
            foreach (var k in ModifierFactory.ChaosPool)
            {
                Assert.AreNotEqual(ModifierKind.Chaos, k, "el caos no puede contenerse a sí mismo");
                Assert.AreNotEqual(ModifierKind.RcCars, k, "los coches no son una rareza al azar");
            }
        }

        [Test]
        public void PocketOutsideContour_GoesToNearestPocket()
        {
            var geo = Load("MesaCircular", out var go);
            try
            {
                var p = geo.definition.pockets[0];
                // Un punto justo fuera del borde, cerca de la tronera 0 (pero fuera de su radio).
                Vector2 outside = p.center + p.outward.normalized * (p.radius + 0.02f);
                Assert.AreEqual(0, geo.PocketAt(geo.LocalToBallWorld(outside)));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void MoonPockets_TwoAwake_RotateEveryPhase()
        {
            for (int phase = 0; phase < 10; phase++)
            {
                var a = MoonPockets.AwakeFor(5, phase, 2);
                int count = 0;
                foreach (bool b in a) if (b) count++;
                Assert.AreEqual(2, count, "fase " + phase);
                var next = MoonPockets.AwakeFor(5, phase + 1, 2);
                Assert.AreNotEqual(string.Join(",", a), string.Join(",", next), "las troneras cambian de una fase a otra");
            }
            var six = MoonPockets.AwakeFor(6, 0, 2);
            Assert.IsTrue(six[0] && six[3], "en 6 troneras, las despiertas quedan enfrentadas");
        }

        [Test]
        public void PocketFilter_ClosesPockets()
        {
            var geo = Load("MesaEstrella", out var go);
            try
            {
                Assert.IsTrue(geo.IsPocketOpen(2));
                geo.PocketOpenFilter = i => i == 0;
                Assert.IsTrue(geo.IsPocketOpen(0));
                Assert.IsFalse(geo.IsPocketOpen(2));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void FreePlay_PocketsRemoveBalls_ScratchGivesBallInHand()
        {
            var rules = new FreePlayRules();
            Assert.AreEqual(15, rules.Remaining);
            var r = new ShotRecord { firstContact = 3 };
            r.pocketed.Add(3);
            r.pocketed.Add(8);
            var o = rules.Evaluate(r);
            Assert.AreEqual(13, rules.Remaining);
            Assert.IsTrue(o.turnContinues);
            Assert.IsFalse(o.foul);
            var s = new ShotRecord { cueBallScratched = true };
            Assert.IsTrue(rules.Evaluate(s).ballInHand);
            rules.Reset();
            Assert.AreEqual(15, rules.Remaining);
        }

        [Test]
        public void Save_RecordLevel_UnlocksNext_KeepsBestStars_RoundTrip()
        {
            string path = Path.Combine(Path.GetTempPath(), "billar_test_" + System.Guid.NewGuid().ToString("N") + ".json");
            SaveSystem.PathOverride = path;
            SaveSystem.ResetForTests();
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.id = "nivel_test";
            level.number = 3;
            level.trophyName = "Trofeo";
            try
            {
                Assert.IsTrue(SaveSystem.RecordLevel(level, 2));
                Assert.IsFalse(SaveSystem.RecordLevel(level, 1), "peor resultado: no mejora");
                Assert.IsTrue(SaveSystem.RecordLevel(level, 3));
                SaveSystem.ResetForTests();
                SaveSystem.Load();
                var d = SaveSystem.Data;
                Assert.AreEqual(3, d.StarsOf(d.levels, "nivel_test"));
                Assert.AreEqual(4, d.unlockedLevel);
                Assert.Contains("nivel_test", d.trophies);
                Assert.IsTrue(d.campaignCompleted, "sin siguiente nivel = campaña completada");
            }
            finally
            {
                Object.DestroyImmediate(level);
                SaveSystem.PathOverride = null;
                SaveSystem.ResetForTests();
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void StarsFor_Rules()
        {
            Assert.AreEqual(0, TurnManager.StarsFor(false, 0));
            Assert.AreEqual(3, TurnManager.StarsFor(true, 0));
            Assert.AreEqual(2, TurnManager.StarsFor(true, 2));
            Assert.AreEqual(1, TurnManager.StarsFor(true, 3));
        }
    }

    /// <summary>Sonidos: todos grabados, todos los eventos cubiertos y todos documentados en FUENTES.md.</summary>
    public class SoundBankTests
    {
        private const string Bank = "Assets/_Billar/Data/SoundBank.asset";
        private const string Sfx = "Assets/_Billar/Audio/SFX";
        private const string Fuentes = "Assets/_Billar/Audio/FUENTES.md";

        [Test]
        public void EverySoundEventHasAClip()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(Bank);
            Assert.IsNotNull(bank, "Falta " + Bank + " (Billar → Construir escenas)");
            foreach (var f in typeof(SoundBank).GetFields())
            {
                var v = f.GetValue(bank);
                if (v is AudioClip[] clips) Assert.IsTrue(clips.Length > 0 && System.Array.TrueForAll(clips, c => c != null), "Evento sin sonido: " + f.Name);
                else if (f.FieldType == typeof(AudioClip)) Assert.IsTrue((AudioClip)v != null, "Evento sin sonido: " + f.Name);
            }
        }

        [Test]
        public void EverySfxFileIsDocumented()
        {
            string doc = File.ReadAllText(Fuentes);
            foreach (var path in Directory.GetFiles(Sfx, "*.wav", SearchOption.AllDirectories))
            {
                string rel = "SFX/" + path.Substring(Sfx.Length + 1).Replace("\\", "/");
                StringAssert.Contains(rel, doc, rel + " no aparece en FUENTES.md");
            }
        }
    }
}
