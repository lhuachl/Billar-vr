using System.Collections.Generic;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Rareza «Paño helado»: el paño casi no frena (las bolas patinan de banda a banda) y se ve escarchado.
    /// </summary>
    public sealed class IcyFelt : LevelModifier
    {
        public override string DisplayName => "Paño helado";

        [Range(0.05f, 1f)] public float decelFactor = 0.3f;
        public Color frost = new Color(0.78f, 0.9f, 1f);
        [Range(0, 1)] public float frostAmount = 0.6f;

        private TableGeometry table;
        private readonly List<(Material mat, Color color, float smooth)> felts = new List<(Material, Color, float)>();
        private bool active;

        public void Init(TableGeometry geometry) => table = geometry;

        public override void OnMatchStart(TurnManager turns)
        {
            if (active || table == null) return;
            active = true;
            table.RollDecel = table.definition.rollDecel * decelFactor;
            if (felts.Count == 0) FindFelt();
            foreach (var f in felts)
            {
                f.mat.SetColor("_BaseColor", Color.Lerp(f.color, frost, frostAmount));
                if (f.mat.HasProperty("_Smoothness")) f.mat.SetFloat("_Smoothness", 0.75f);
            }
            BillarAudio.Instance?.PlayIce(table.Center);
        }

        public override void OnMatchEnd(TurnManager turns)
        {
            if (!active) return;
            active = false;
            if (table != null) table.RollDecel = table.definition.rollDecel;
            foreach (var f in felts)
            {
                if (f.mat == null) continue;
                f.mat.SetColor("_BaseColor", f.color);
                if (f.mat.HasProperty("_Smoothness")) f.mat.SetFloat("_Smoothness", f.smooth);
            }
        }

        private void FindFelt()
        {
            foreach (var r in table.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && IsFelt(mats[i].name)) any = true;
                if (!any) continue;
                // Copias propias para no tocar el material del asset.
                var inst = r.materials;
                for (int i = 0; i < inst.Length; i++)
                {
                    if (!IsFelt(mats[i] != null ? mats[i].name : "")) continue;
                    var m = inst[i];
                    felts.Add((m, m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white,
                               m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.2f));
                }
            }
        }

        private static bool IsFelt(string name) => name.StartsWith("Pano_") || name.Contains("Felt");
    }
}
