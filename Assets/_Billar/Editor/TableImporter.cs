using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Billar.EditorTools
{
    /// <summary>
    /// Crea los assets <see cref="TableDefinition"/> de las 5 mesas: la normal desde sus medidas
    /// y las alternativas desde Modelos3D/Mesas/&lt;Mesa&gt;/&lt;Mesa&gt;_geometria.json (generados en Blender).
    /// </summary>
    public static class TableImporter
    {
        public const string DataDir = "Assets/_Billar/Data/Mesas";
        public const string Normal = "MesaNormal", Circular = "MesaCircular", Estrella = "MesaEstrella", Minigolf = "MesaMinigolf",
            Circuito = "MesaCircuito";

        private static string ModelsDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Modelos3D", "Mesas"));

        public static Dictionary<string, TableDefinition> ImportAll()
        {
            BillarBuilder.EnsureFolder(DataDir);
            var d = new Dictionary<string, TableDefinition>
            {
                [Normal] = BuildNormal(),
                // Circular: el tope central está en el centro, así que el saque va en diagonal para no chocar con él.
                [Circular] = FromJson(Circular, "Club inglés", "Assets/_Billar/Art/MesasAlternativas/MesaCircular.fbx",
                    head: new Vector2(-0.35f, -0.25f), foot: new Vector2(0f, 0.25f), rackDir: Vector2.up),
                [Estrella] = FromJson(Estrella, "Estrella mística", "Assets/_Billar/Art/MesasAlternativas/MesaEstrella.fbx",
                    head: new Vector2(0f, -0.55f), foot: new Vector2(0f, 0.05f), rackDir: Vector2.up),
                // Minigolf: el tee (cabecera) en -X; el saque pasa por el túnel del molino hacia el triángulo en +X.
                [Minigolf] = FromJson(Minigolf, "Minigolf", "Assets/_Billar/Art/MesasAlternativas/MesaMinigolf.fbx",
                    head: new Vector2(-0.7f, 0f), foot: new Vector2(0.7f, 0f), rackDir: Vector2.right),
                // Circuito: saque por la recta del lado del jugador (-Z), con la isla central fuera de la línea de tiro.
                [Circuito] = FromJson(Circuito, "Circuito nocturno", "Assets/_Billar/Art/MesasAlternativas/MesaCircuito.fbx",
                    head: new Vector2(-0.6f, -0.45f), foot: new Vector2(0.3f, -0.45f), rackDir: Vector2.right),
            };
            AssetDatabase.SaveAssets();
            return d;
        }

        private static TableDefinition Asset(string name)
        {
            string path = $"{DataDir}/{name}.asset";
            var def = AssetDatabase.LoadAssetAtPath<TableDefinition>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<TableDefinition>();
                AssetDatabase.CreateAsset(def, path);
            }
            return def;
        }

        /// <summary>Mesa normal (medidas tomadas con raycasts sobre MesaBillar.fbx).</summary>
        private static TableDefinition BuildNormal()
        {
            var def = Asset(Normal);
            def.displayName = "Mesa clásica";
            def.model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Billar/Art/PoolTable/MesaBillar.fbx");
            def.feltHeight = 0.785f;
            def.shape = TableDefinition.Shape.Rectangle;
            def.halfLength = 1.1175f;
            def.halfWidth = 0.5588f;
            def.contour = new Vector2[0];
            var centers = new[]
            {
                new Vector2(-1.116f, -0.558f), new Vector2(0f, -0.602f), new Vector2(1.118f, -0.558f),
                new Vector2(-1.116f, 0.558f), new Vector2(0f, 0.602f), new Vector2(1.118f, 0.558f),
            };
            def.pockets = centers.Select((c, i) => new TableDefinition.Pocket { center = c, radius = c.x == 0 ? 0.064f : 0.072f }).ToArray();
            def.headSpot = new Vector2(-def.halfLength * 0.5f, 0);
            def.footSpot = new Vector2(def.halfLength * 0.5f, 0);
            def.rackDirection = Vector2.right;
            def.water = new TableDefinition.Ellipse[0];
            def.sand = new TableDefinition.Ellipse[0];
            def.raceLine = new Vector2[0];
            ComputePocketDirections(def);
            EditorUtility.SetDirty(def);
            return def;
        }

        private static TableDefinition FromJson(string name, string displayName, string fbx, Vector2 head, Vector2 foot, Vector2 rackDir)
        {
            string file = Path.Combine(ModelsDir, name, name + "_geometria.json");
            var root = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(file));
            var def = Asset(name);
            def.displayName = displayName;
            def.model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            def.feltHeight = F(root["alturaPano"]);

            var zona = (Dictionary<string, object>)root["zonaJuego"];
            string forma = (string)zona["forma"];
            def.contour = new Vector2[0];
            if (forma == "circulo") { def.shape = TableDefinition.Shape.Circle; def.radius = F(zona["radio"]); }
            else if (forma == "rectangulo") { def.shape = TableDefinition.Shape.Rectangle; def.halfLength = F(zona["semiLargo"]); def.halfWidth = F(zona["semiAncho"]); }
            else { def.shape = TableDefinition.Shape.Polygon; def.contour = ((List<object>)zona["contorno_unity"]).Select(V).ToArray(); }

            def.pockets = ((List<object>)root["troneras"]).Cast<Dictionary<string, object>>()
                .Select(t => new TableDefinition.Pocket { center = V(t["unity"]), radius = F(t["radio"]) }).ToArray();

            def.water = new TableDefinition.Ellipse[0];
            def.sand = new TableDefinition.Ellipse[0];
            if (root.TryGetValue("zonasEstampadas", out var z) && z is Dictionary<string, object> zonas)
            {
                if (zonas.TryGetValue("agua", out var agua)) def.water = Ellipses(agua).ToArray();
                if (zonas.TryGetValue("arena", out var arena)) def.sand = Ellipses(arena).ToArray();
            }
            // Bucle por el centro de la pista (coches teledirigidos); solo lo tienen las mesas con circuito.
            def.raceLine = root.TryGetValue("lineaCarrera_unity", out var linea) ? ((List<object>)linea).Select(V).ToArray() : new Vector2[0];
            def.headSpot = head;
            def.footSpot = foot;
            def.rackDirection = rackDir.normalized;
            ComputePocketDirections(def);
            EditorUtility.SetDirty(def);
            return def;
        }

        /// <summary>Elipses de una lista que puede venir anidada en grupos (los búnkeres son uniones de elipses).</summary>
        private static IEnumerable<TableDefinition.Ellipse> Ellipses(object node)
        {
            if (node is List<object> list)
            {
                foreach (var item in list)
                    foreach (var e in Ellipses(item)) yield return e;
            }
            else if (node is Dictionary<string, object> d)
            {
                yield return new TableDefinition.Ellipse { center = V(d["centro_unity"]), semiAxes = V(d["semiejes"]) };
            }
        }

        /// <summary>
        /// Dirección "hacia fuera" de cada tronera (media de las normales de los lados más cercanos) y ángulo de
        /// entrada aceptable: la mitad del ángulo interior en esa tronera + 7°, como máximo 58° (troneras laterales).
        /// </summary>
        public static void ComputePocketDirections(TableDefinition def)
        {
            var poly = TableGeometry.BuildContour(def);
            for (int k = 0; k < def.pockets.Length; k++)
            {
                var p = def.pockets[k];
                var edges = new List<(float d, Vector2 n)>();
                for (int i = 0; i < poly.Length; i++)
                {
                    Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                    Vector2 e = (b - a).normalized;
                    edges.Add((TableGeometry.DistanceToSegment(p.center, a, b), new Vector2(e.y, -e.x)));
                }
                float min = edges.Min(e => e.d);
                var near = edges.Where(e => e.d <= min + 0.03f).ToList();
                Vector2 outward = Vector2.zero;
                foreach (var e in near) outward += e.n;
                if (outward.sqrMagnitude < 1e-6f) outward = p.center.normalized;
                p.outward = outward.normalized;
                // Ángulo interior: 180° menos el ángulo entre las normales extremas de los lados cercanos.
                float spread = 0;
                foreach (var a in near) foreach (var b in near) spread = Mathf.Max(spread, Vector2.Angle(a.n, b.n));
                float interior = 180f - spread;
                p.entryLimit = Mathf.Min(interior * 0.5f + 7f, 58f);
                def.pockets[k] = p;
            }
        }

        private static float F(object o) => (float)(double)o;
        private static Vector2 V(object o) { var l = (List<object>)o; return new Vector2(F(l[0]), F(l[1])); }
    }
}
