using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Billar
{
    /// <summary>Progreso guardado en JSON (persistentDataPath/billar_progreso.json).</summary>
    [Serializable]
    public sealed class SaveData
    {
        [Serializable] public struct Entry { public string id; public int stars; }

        public int version = 1;
        /// <summary>Número del nivel más alto desbloqueado de la campaña (1 = solo el primero).</summary>
        public int unlockedLevel = 1;
        public List<Entry> levels = new List<Entry>();
        public List<Entry> challenges = new List<Entry>();
        public List<string> trophies = new List<string>();
        public bool campaignCompleted;

        public int StarsOf(List<Entry> list, string id)
        {
            foreach (var e in list) if (e.id == id) return e.stars;
            return 0;
        }

        /// <summary>Guarda las estrellas si mejoran las anteriores. Devuelve true si mejoró.</summary>
        public bool SetBest(List<Entry> list, string id, int stars)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].id != id) continue;
                if (stars <= list[i].stars) return false;
                list[i] = new Entry { id = id, stars = stars };
                return true;
            }
            list.Add(new Entry { id = id, stars = stars });
            return stars > 0;
        }

        public int TotalStars()
        {
            int s = 0;
            foreach (var e in levels) s += e.stars;
            foreach (var e in challenges) s += e.stars;
            return s;
        }
    }

    public static class SaveSystem
    {
        private static SaveData data;
        /// <summary>Ruta del fichero; los tests la cambian para no tocar la partida real.</summary>
        public static string PathOverride;

        public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "billar_progreso.json");

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            try
            {
                data = File.Exists(FilePath) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Billar] No se pudo leer el progreso, se empieza de cero: " + e.Message);
                data = new SaveData();
            }
            data ??= new SaveData();
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Billar] No se pudo guardar el progreso: " + e.Message);
            }
        }

        /// <summary>Apunta el resultado de un nivel de campaña. Devuelve true si mejoró las estrellas.</summary>
        public static bool RecordLevel(LevelDefinition level, int stars)
        {
            var d = Data;
            bool better = d.SetBest(d.levels, level.id, stars);
            if (stars > 0)
            {
                d.unlockedLevel = Mathf.Max(d.unlockedLevel, level.number + 1);
                if (!string.IsNullOrEmpty(level.trophyName) && !d.trophies.Contains(level.id)) d.trophies.Add(level.id);
                if (level.next == null) d.campaignCompleted = true;
            }
            Save();
            return better;
        }

        public static bool RecordChallenge(string id, int stars)
        {
            var d = Data;
            bool better = d.SetBest(d.challenges, id, stars);
            Save();
            return better;
        }

        public static void ResetForTests()
        {
            data = new SaveData();
        }
    }
}
