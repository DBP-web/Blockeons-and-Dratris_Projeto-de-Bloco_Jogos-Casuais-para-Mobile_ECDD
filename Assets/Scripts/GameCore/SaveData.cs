using System;
using System.Collections.Generic;

namespace BlockeonsDratris.Core
{
    [Serializable]
    public class StageStarEntry
    {
        public string key;   // formato: "stage_<index>"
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

        // LEGADO: mantido apenas para não quebrar saves antigos. Não usar nos sistemas novos.
        public List<string> ownedItemIds = new List<string>();
        public string equippedSkinId = "";

        public string lastSelectedHeroId = "";

        // ---- Sistema de estrelas e tutorial ----
        public List<StageStarEntry> stageStars = new List<StageStarEntry>();

        // Missões já lidas (para a marca vermelha do botão de missão)
        public List<string> readMissionKeys = new List<string>();

        // ---- Loja / Mochila / Vigor (NOVO) ----

        // Um id por unidade possuída (poções repetem; armas aparecem uma vez).
        public List<string> inventoryItemIds = new List<string>();

        // Ids das armas atualmente equipadas (no máximo uma por tipo ofensivo).
        public List<string> equippedItemIds = new List<string>();

        // Vigor atual (0 a 5). Save novo começa cheio.
        public int vigor = 5;

        // Ticks UTC do início da contagem do próximo ponto de vigor.
        // 0 = ainda não inicializado.
        public long lastVigorTimestamp = 0;
    }
}