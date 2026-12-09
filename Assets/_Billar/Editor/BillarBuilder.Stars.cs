using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace Billar.EditorTools
{
    public static partial class BillarBuilder
    {
        private const string StarSpriteDir = "Assets/TextMesh Pro/Resources/Sprite Assets";
        private const string IconSheet = Root + "/Art/UI/Sprites/iconos.png";

        /// <summary>
        /// Iconos de texto (estrella llena, estrella vacía y las dos flechas de los valores ajustables) como
        /// TMP_SpriteAsset por defecto, sacados de Art/UI/Sprites/iconos.png. Se escriben con <see cref="UiGlyphs"/>
        /// (&lt;sprite name=...&gt;); ★ y ☆ siguen funcionando porque son los códigos de las dos estrellas.
        /// </summary>
        private static void BuildStarSprites()
        {
            EnsureFolder(StarSpriteDir);
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(IconSheet);
            if (sheet == null) { Debug.LogError("[Billar] Falta " + IconSheet); return; }
            int cell = sheet.height;

            string path = StarSpriteDir + "/Estrellas.asset";
            AssetDatabase.DeleteAsset(path);
            var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            asset.name = "Estrellas";
            asset.spriteSheet = sheet;
            // Sin versión, UpdateLookupTables intentaría «actualizar» el asset desde el formato antiguo y vaciaría las tablas.
            typeof(TMP_SpriteAsset).GetField("m_Version", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(asset, "1.1.0");
            uint[] codes = { 0x2605, 0x2606, 0xE000, 0xE001 };   // ★ ☆ y dos de uso privado para las flechas
            string[] names = { "estrella", "estrella_vacia", "flecha_izq", "flecha_der" };
            for (int i = 0; i < names.Length; i++)
            {
                var glyph = new TMP_SpriteGlyph((uint)i, new GlyphMetrics(cell, cell, 0, cell * 0.82f, cell * 1.05f),
                    new GlyphRect(i * cell, 0, cell, cell), 1f, 0);
                asset.spriteGlyphTable.Add(glyph);
                asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(codes[i], glyph) { name = names[i], scale = 1f });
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
    }
}
