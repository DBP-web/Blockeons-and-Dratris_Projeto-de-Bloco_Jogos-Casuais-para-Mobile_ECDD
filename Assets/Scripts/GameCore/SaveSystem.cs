using System.IO;
using UnityEngine;

namespace BlockeonsDratris.Core
{
    public static class SaveSystem
    {
        private static readonly string FilePath = Path.Combine(Application.persistentDataPath, "savegame.json");

        private static SaveData _cache;

        public static SaveData Data
        {
            get
            {
                if (_cache == null) Load();
                return _cache;
            }
        }

        public static void Load()
        {
            if (File.Exists(FilePath))
            {
                try
                {
                    string json = File.ReadAllText(FilePath);
                    _cache = JsonUtility.FromJson<SaveData>(json);
                    if (_cache == null) _cache = new SaveData();
                }
                catch
                {
                    Debug.LogWarning("SaveSystem: falha ao ler save. Criando novo.");
                    _cache = new SaveData();
                }
            }
            else
            {
                _cache = new SaveData();
            }
        }

        public static void Save()
        {
            if (_cache == null) return;
            string json = JsonUtility.ToJson(_cache, true);
            File.WriteAllText(FilePath, json);
        }

        public static void ResetAll()
        {
            _cache = new SaveData();
            Save();
        }

        // ---------------- ESTRELAS ----------------
        // MODO COMPARTILHADO: enquanto não existem slots de save, as estrelas
        // valem para TODOS os heróis. O parâmetro heroName é mantido nas
        // assinaturas para não quebrar quem chama, mas é ignorado na chave.
        // Quando criar os slots, volte a usar heroName aqui (ou um SaveData por slot).

        private static string StarKey(string heroName, int stageIndex)
        {
            return "stage_" + stageIndex;
        }

        public static int GetStars(string heroName, int stageIndex)
        {
            string key = StarKey(heroName, stageIndex);
            foreach (var entry in Data.stageStars)
            {
                if (entry.key == key) return entry.stars;
            }
            return 0;
        }

        /// <summary>Só grava se for MAIOR que o valor salvo (mantém sempre o melhor resultado).</summary>
        public static void SetStarsIfBetter(string heroName, int stageIndex, int stars)
        {
            string key = StarKey(heroName, stageIndex);

            foreach (var entry in Data.stageStars)
            {
                if (entry.key != key) continue;

                if (stars > entry.stars)
                {
                    entry.stars = stars;
                    Save();
                }
                return;
            }

            Data.stageStars.Add(new StageStarEntry { key = key, stars = stars });
            Save();
        }

        // ---------------- MISSÃO LIDA ----------------
        // Também compartilhada entre heróis (mesmo motivo acima).

        private static string MissionKey(string heroName, int stageIndex)
        {
            return "mission_" + stageIndex;
        }

        public static bool IsMissionRead(string heroName, int stageIndex)
        {
            return Data.readMissionKeys.Contains(MissionKey(heroName, stageIndex));
        }

        public static void MarkMissionRead(string heroName, int stageIndex)
        {
            string key = MissionKey(heroName, stageIndex);
            if (Data.readMissionKeys.Contains(key)) return;

            Data.readMissionKeys.Add(key);
            Save();
        }
    }
}