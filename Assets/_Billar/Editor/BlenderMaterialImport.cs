using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Billar.EditorTools
{
    /// <summary>
    /// Ajustes al importar los FBX exportados desde Blender (Assets/_Billar/Art):
    /// el exportador FBX no transmite el valor "Metallic" del Principled BSDF, así que los materiales
    /// cuyo nombre indica metal (Laton, Metal, Cadena, Clavo, Hebilla) se marcan como metálicos aquí.
    /// Los que llevan «Neon» en el nombre (rótulos, tiras de luz, farolillos) brillan con su propio color.
    /// </summary>
    public sealed class BlenderMaterialImport : AssetPostprocessor
    {
        private static readonly string[] MetalTokens = { "Laton", "Metal", "Cadena", "Clavo", "Hebilla" };
        private const float NeonIntensity = 2.4f;

        // Después del preprocesador de URP, que crea el material Lit a partir de la descripción.
        public override int GetPostprocessOrder() => 100;

        private void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] animations)
        {
            if (!assetPath.StartsWith("Assets/_Billar/Art/")) return;
            if (description.materialName.Contains("Neon") && material.HasProperty("_EmissionColor"))
            {
                Color c = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
                material.SetColor("_EmissionColor", c * NeonIntensity);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (!material.HasProperty("_Metallic")) return;
            foreach (var token in MetalTokens)
            {
                if (!description.materialName.Contains(token)) continue;
                material.SetFloat("_Metallic", 0.9f);
                material.SetFloat("_Smoothness", Mathf.Max(material.GetFloat("_Smoothness"), 0.65f));
                return;
            }
        }
    }
}
