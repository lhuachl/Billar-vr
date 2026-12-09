using UnityEditor;
using UnityEngine;

namespace Billar.EditorTools
{
    public static partial class BillarBuilder
    {
        private const float CushionThickness = 0.08f;
        private const float CushionHeight = 0.05f;
        private const float CushionSegment = 0.06f;

        /// <summary>
        /// Prefab de una mesa: modelo de Blender + TableGeometry + colisiones generadas desde su contorno:
        /// paño, bandas (cortadas en la boca de cada tronera), paredes exteriores, obstáculos y aspas del molino.
        /// </summary>
        private static void BuildTablePrefab(TableDefinition def)
        {
            var root = new GameObject(def.name);
            var geo = root.AddComponent<TableGeometry>();
            geo.definition = def;

            var model = Model(def.model, "Modelo", root.transform);
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;

            var cols = new GameObject("Colisiones").transform;
            cols.SetParent(root.transform, false);
            var felt = Phys("Felt");
            var rail = Phys("Rail");
            var poly = TableGeometry.BuildContour(def);
            Vector2 mn = new Vector2(float.MaxValue, float.MaxValue), mx = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in poly) { mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p); }
            Vector2 c = (mn + mx) * 0.5f, size = mx - mn;
            float fy = def.feltHeight;

            Box("Pano", cols, new Vector3(c.x, fy - 0.05f, c.y), new Vector3(size.x + 0.6f, 0.1f, size.y + 0.6f), felt);

            // Bandas: tramos cortos a lo largo de cada lado; se omiten los que pasan por la boca de una tronera.
            int segments = 0;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                float len = (b - a).magnitude;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / CushionSegment));
                Vector2 dir = (b - a) / len;
                Vector2 outward = new Vector2(dir.y, -dir.x);   // contorno antihorario → normal hacia fuera
                for (int k = 0; k < n; k++)
                {
                    Vector2 p = a + dir * (len * k / n), q = a + dir * (len * (k + 1) / n);
                    if (NearPocketMouth(def, p, q)) continue;
                    Vector2 mid = (p + q) * 0.5f + outward * (CushionThickness * 0.5f);
                    var seg = Box("Banda", cols, new Vector3(mid.x, fy + CushionHeight * 0.5f, mid.y),
                        new Vector3(CushionThickness, CushionHeight, (q - p).magnitude + 0.004f), rail);
                    seg.transform.localRotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
                    seg.AddComponent<Cushion>();
                    segments++;
                }
            }

            // Paredes exteriores invisibles: ninguna bola sale volando de la mesa.
            float wy = fy + 0.1f, m = 0.25f;
            Box("Pared", cols, new Vector3(c.x, wy, mx.y + m), new Vector3(size.x + 2 * m + 0.1f, 0.2f, 0.05f), rail);
            Box("Pared", cols, new Vector3(c.x, wy, mn.y - m), new Vector3(size.x + 2 * m + 0.1f, 0.2f, 0.05f), rail);
            Box("Pared", cols, new Vector3(mx.x + m, wy, c.y), new Vector3(0.05f, 0.2f, size.y + 2 * m + 0.1f), rail);
            Box("Pared", cols, new Vector3(mn.x - m, wy, c.y), new Vector3(0.05f, 0.2f, size.y + 2 * m + 0.1f), rail);

            // Obstáculos del propio modelo (topes, molino, faro, troncos, rocas): su malla como colisión.
            int obstacleLayer = LayerMask.NameToLayer(BillarLayers.ObstacleName);
            int obstacles = 0;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.gameObject.name;
                if (n.StartsWith("Obstaculo_"))
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    bool concave = n.Contains("Molino");   // el molino tiene un túnel: colisión cóncava (estática)
                    // PhysX solo admite cascos convexos de hasta 255 triángulos: las piezas muy detalladas
                    // (topes torneados) usan un prisma de 24 lados con su misma planta y altura.
                    mc.sharedMesh = !concave && (n.Contains("Tope") || mf.sharedMesh.triangles.Length / 3 > 255)
                        ? PrismFor(mf.sharedMesh, $"{def.name}_{n}")
                        : mf.sharedMesh;
                    mc.convex = !concave;
                    mc.sharedMaterial = rail;
                    mf.gameObject.AddComponent<Cushion>();
                    if (obstacleLayer >= 0) mf.gameObject.layer = obstacleLayer;
                    obstacles++;
                }
                else if (n == "Molino_Aspas")
                {
                    BuildWindmill(mf.gameObject, rail, obstacleLayer);
                    obstacles++;
                }
            }

            def.prefab = SavePrefab(root, $"{PrefabDir}/Mesas/{def.name}.prefab");
            def.bumpers = def.name == TableImporter.Circular || def.name == TableImporter.Circuito;   // topes / pilas de neumáticos
            EditorUtility.SetDirty(def);
            Debug.Log($"[Billar] Mesa {def.name}: {segments} tramos de banda, {def.pockets.Length} troneras, {obstacles} obstáculos.");
        }

        /// <summary>
        /// Prisma convexo de 24 lados con la planta (círculo inscrito en el bounding box) y la altura de una malla.
        /// Se guarda como asset para que el prefab lo referencie.
        /// </summary>
        private static Mesh PrismFor(Mesh source, string name)
        {
            const int segs = 24;
            var b = source.bounds;
            float r = Mathf.Max(b.extents.x, b.extents.z);
            float y0 = b.min.y, y1 = b.max.y;
            var verts = new Vector3[segs * 2];
            for (int i = 0; i < segs; i++)
            {
                float a = 2 * Mathf.PI * i / segs;
                var o = new Vector3(b.center.x + Mathf.Cos(a) * r, 0, b.center.z + Mathf.Sin(a) * r);
                verts[i] = new Vector3(o.x, y0, o.z);
                verts[i + segs] = new Vector3(o.x, y1, o.z);
            }
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % segs;
                tris.AddRange(new[] { i, i + segs, j, j, i + segs, j + segs });   // lateral
                if (i > 0 && i < segs - 1)
                {
                    tris.AddRange(new[] { 0, i + 1, i });                          // base
                    tris.AddRange(new[] { segs, segs + i, segs + i + 1 });         // tapa
                }
            }
            var mesh = new Mesh { name = name + "_Colision", vertices = verts, triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = $"{DataDir}/Mesas/Colisiones/{name}.asset";
            EnsureFolder($"{DataDir}/Mesas/Colisiones");
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>¿El tramo [p, q] de banda pasa por la boca de alguna tronera?</summary>
        private static bool NearPocketMouth(TableDefinition def, Vector2 p, Vector2 q)
        {
            foreach (var pocket in def.pockets)
                if (TableGeometry.DistanceToSegment(pocket.center, p, q) < pocket.radius) return true;
            return false;
        }

        /// <summary>
        /// Aspas del molino: cuerpo cinemático que gira sobre su X local, con una caja por aspa
        /// (4 aspas de 21 cm; en Blender salen del buje a lo largo de Z, que en Unity es +Y).
        /// </summary>
        private static void BuildWindmill(GameObject aspas, PhysicsMaterial mat, int layer)
        {
            aspas.isStatic = false;
            var rb = aspas.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            aspas.AddComponent<WindmillSpinner>();
            for (int k = 0; k < 4; k++)
            {
                var blade = new GameObject("ColisionAspa" + k);
                blade.transform.SetParent(aspas.transform, false);
                blade.transform.localRotation = Quaternion.Euler(90f * k, 0, 0);
                var bc = blade.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 0.115f, -0.02f);
                bc.size = new Vector3(0.02f, 0.21f, 0.06f);
                bc.sharedMaterial = mat;
                blade.AddComponent<Cushion>();
                if (layer >= 0) blade.layer = layer;
            }
            if (layer >= 0) aspas.layer = layer;
        }
    }
}
