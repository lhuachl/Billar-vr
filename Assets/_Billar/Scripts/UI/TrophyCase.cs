using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Vitrina del bar del menú: enseña el trofeo de cada nivel de la campaña ganado (y la tiza de oro
    /// cuando todos los desafíos tienen al menos una estrella). Los que faltan se ven como siluetas oscuras.
    /// </summary>
    public sealed class TrophyCase : MonoBehaviour
    {
        public GameAssets assets;
        /// <summary>Un trofeo por nivel de la campaña, en orden; el último es el de los desafíos.</summary>
        public Renderer[] trophies = new Renderer[0];
        public Material locked;
        public TMP_Text label;

        private Material[][] original;

        private void Start() => Refresh();

        public void Refresh()
        {
            var data = SaveSystem.Data;
            if (original == null)
            {
                original = new Material[trophies.Length][];
                for (int i = 0; i < trophies.Length; i++) if (trophies[i] != null) original[i] = trophies[i].sharedMaterials;
            }
            int won = 0;
            for (int i = 0; i < trophies.Length; i++)
            {
                if (trophies[i] == null) continue;
                bool have;
                if (i < assets.campaign.Length) have = data.trophies.Contains(assets.campaign[i].id);
                else have = assets.challenges.Length > 0 && ChallengesDone(data) >= assets.challenges.Length;
                if (have) won++;
                if (have || locked == null) trophies[i].sharedMaterials = original[i];
                else
                {
                    var mats = new Material[original[i].Length];
                    for (int k = 0; k < mats.Length; k++) mats[k] = locked;
                    trophies[i].sharedMaterials = mats;
                }
            }
            if (label != null) label.text = "TROFEOS  " + won + " / " + trophies.Length;
        }

        private static int ChallengesDone(SaveData d)
        {
            int n = 0;
            foreach (var e in d.challenges) if (e.stars > 0) n++;
            return n;
        }
    }
}
