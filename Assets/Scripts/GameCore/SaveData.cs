using System;
using System.Collections.Generic;

namespace BlockeonsDratris.Core
{
    [Serializable]
    public class StageStarEntry
    {
        public string key;   // formato: "heroName_stageIndex" (ex: "Guerreira_0")
        public int stars;    // 0 a 3
    }

    [Serializable]
    public class SaveData
    {
        public int gold;
        public int crystals;
        public int highScore;

        public int highestUnlockedStageIndex = 0; // progresso no mapa
        public List<string> unlockedAchievementIds = new List<string>();

        public bool sfxEnabled = true;
        public bool musicEnabled = true;

        public List<string> ownedItemIds = new List<string>(); // itens da loja já comprados
        public string equippedSkinId = "";

        public string lastSelectedHeroId = "";

        // ---- Sistema de estrelas e tutorial ----
        public List<StageStarEntry> stageStars = new List<StageStarEntry>();

        // Missões já lidas (para a marca vermelha do botão de missão)
        public List<string> readMissionKeys = new List<string>();
    }
}