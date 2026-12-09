using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace Billar.EditorTools
{
    public static partial class BillarBuilder
    {
        private const string StarSpriteDir = "Assets/TextMesh Pro/Resources/Sprite Assets";

        /// <summary>
        /// La fuente LiberationSans no tiene ★ ni ☆: se genera un TMP_SpriteAsset con las dos estrellas
        /// (dibujadas por código) y se pone como sprite asset por defecto. TMP lo usa para los caracteres
        /// que no encuentra en la fuente, así que basta con escribir ★/☆ en cualquier texto.
        /// </summary>
        private static void BuildStarSprites()
        {
            EnsureFolder(StarSpriteDir);
            const int cell = 64;
            string texPath = StarSpriteDir + "/Estrellas.png";
            var tex = new Texture2D(cell * 2, cell, TextureFormat.RGBA32, false);
            var gold = new Color(1f, 0.84f, 0.35f);
            for (int y = 0; y < cell; y++)
            for (int x = 0; x < cell * 2; x++)
            {
                bool filled = x < cell;
                float cov = 0;
                // Supermuestreo 4x4 para suavizar los bordes.
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                {
                    var p = new Vector2((x % cell + (sx + 0.5f) / 4f) / cell * 2 - 1, (y + (sy + 0.5f) / 4f) / cell * 2 - 1);
                    bool outer = InStar(p, 0.95f);
                    bool inside = filled ? outer : outer && !InStar(p, 0.62f);
                    if (inside) cov += 1f / 16f;
                }
                tex.SetPixel(x, y, new Color(gold.r, gold.g, gold.b, cov));
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string path = StarSpriteDir + "/Estrellas.asset";
            AssetDatabase.DeleteAsset(path);
            var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            asset.name = "Estrellas";
            asset.spriteSheet = sheet;
            // Sin versión, UpdateLookupTables intentaría «actualizar» el asset desde el formato antiguo y vaciaría las tablas.
            typeof(TMP_SpriteAsset).GetField("m_Version", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(asset, "1.1.0");
            var glyphs = asset.spriteGlyphTable;
            var chars = asset.spriteCharacterTable;
            uint[] codes = { 0x2605, 0x2606 };   // ★ ☆
            string[] names = { "estrella", "estrella_vacia" };
            for (int i = 0; i < 2; i++)
            {
                var glyph = new TMP_SpriteGlyph((uint)i, new GlyphMetrics(cell, cell, 0, cell * 0.82f, cell * 1.05f),
                    new GlyphRect(i * cell, 0, cell, cell), 1f, 0);
                glyphs.Add(glyph);
                var ch = new TMP_SpriteCharacter(codes[i], glyph) { name = names[i], scale = 1f };
                chars.Add(ch);
            }
            var mat = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "Estrellas Material" };
            mat.SetTexture("_MainTex", sheet);
            asset.material = mat;
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(mat, asset);
            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset);

            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                so.FindProperty("m_defaultSpriteAsset").objectReferenceValue = asset;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>¿Está p (en [-1,1]²) dentro de una estrella de 5 puntas de radio r?</summary>
        private static bool InStar(Vector2 p, float r)
        {
            var poly = new List<Vector2>();
            for (int k = 0; k < 10; k++)
            {
                float a = Mathf.PI / 2 + k * Mathf.PI / 5;
                float rr = k % 2 == 0 ? r : r * 0.42f;
                poly.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr + new Vector2(0, -0.04f));
            }
            return TableGeometry.PointInPolygon(poly.ToArray(), p);
        }
    }
}
