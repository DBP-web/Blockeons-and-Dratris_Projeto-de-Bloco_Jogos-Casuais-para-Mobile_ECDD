using System.Collections.Generic;
using UnityEngine;
using BlockeonsDratris.Data;
using BlockeonsDratris.Blocks;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.Board
{
    public class BlockSpawner : MonoBehaviour
    {
        [Header("Prefabs")]
        public GameObject offensiveBlockPrefab;
        public GameObject supportBlockPrefab;
        public GameObject shieldBlockPrefab;

        [Header("Configuração (lida uma vez no início da run)")]
        public SOSpawnWeightConfig spawnConfig;
        public SOHeroData heroData;
        public GameModeType currentGameMode;

        [Header("Catálogo de itens (os mesmos SOShopItem da loja)")]
        [Tooltip("Arraste os 4 itens. Usado para achar as armas equipadas.")]
        public List<SOShopItem> shopCatalog;

        private SOGameModeConfig activeModeConfig;
        private bool spawnBoostActive = false;

        public void SetSpawnBoost(bool active)
        {
            spawnBoostActive = active;
        }

        /// <summary>
        /// Devolve o sprite do bloco ofensivo: o da arma equipada (se houver) ou o padrão.
        /// </summary>
        public Sprite GetOffensiveSprite(OffensiveBlockType type)
        {
            SOShopItem weapon = InventorySystem.GetEquippedWeapon(type, shopCatalog);
            if (weapon != null && weapon.blockSprite != null)
                return weapon.blockSprite;

            return spawnConfig.GetSpriteFor(type);
        }

        public bool ConvertToBoostType(OffensiveBlock block)
        {
            if (block == null || heroData == null) return false;

            OffensiveBlockType target = heroData.spawnBoostBlockType;
            if (block.offensiveType == target) return false;

            block.offensiveType = target;
            ApplySprite(block.gameObject, GetOffensiveSprite(target));
            return true;
        }

        public void Initialize(SOSpawnWeightConfig config, SOHeroData hero, GameModeType mode)
        {
            spawnConfig = config;
            heroData = hero;
            currentGameMode = mode;
            activeModeConfig = spawnConfig.GetConfigForMode(mode);
        }

        public GameObject SpawnRandomBlock(Transform parent)
        {
            float roll1 = Random.Range(0f, 100f);

            if (activeModeConfig == null)
            {
                Debug.Log("BlockSpawner: Initialize não foi chamado. Usando fallback.");
                Initialize(spawnConfig, heroData, currentGameMode);
            }

            if (roll1 <= spawnConfig.rareChance)
                return SpawnRareBlock(parent);
            else
                return SpawnCommonBlock(parent);
        }

        private GameObject SpawnRareBlock(Transform parent)
        {
            float roll2 = Random.Range(0f, 100f);
            SupportBlockType chosenType;

            if (roll2 <= spawnConfig.healChance)
                chosenType = SupportBlockType.Cura;
            else if (roll2 <= spawnConfig.healChance + spawnConfig.goldChance)
                chosenType = SupportBlockType.Ouro;
            else
                chosenType = SupportBlockType.Cristal;

            GameObject obj = Instantiate(supportBlockPrefab, parent);
            SupportBlock support = obj.GetComponent<SupportBlock>();
            support.supportType = chosenType;
            ApplySprite(obj, spawnConfig.GetSpriteFor(chosenType));
            return obj;
        }

        private GameObject SpawnCommonBlock(Transform parent)
        {
            float roll3 = Random.Range(0f, 100f);

            if (roll3 <= spawnConfig.offensiveChance)
            {
                return SpawnOffensiveBlock(parent);
            }
            else
            {
                GameObject shieldObj = Instantiate(shieldBlockPrefab, parent);
                ApplySprite(shieldObj, spawnConfig.shieldSprite);
                return shieldObj;
            }
        }

        private GameObject SpawnOffensiveBlock(Transform parent)
        {
            OffensiveBlockType chosenType = RollOffensiveType();

            GameObject obj = Instantiate(offensiveBlockPrefab, parent);
            OffensiveBlock offensive = obj.GetComponent<OffensiveBlock>();
            offensive.offensiveType = chosenType;
            ApplySprite(obj, GetOffensiveSprite(chosenType)); // arma equipada ou sprite padrão
            return obj;
        }

        private OffensiveBlockType RollOffensiveType()
        {
            float wStrong = activeModeConfig.strongWeight;
            float wNeutral = activeModeConfig.neutralWeight;
            float wWeak = activeModeConfig.weakWeight;

            if (spawnBoostActive && heroData != null)
            {
                float mult = 1f + heroData.spawnBoostPercent;

                if (heroData.strongBlock == heroData.spawnBoostBlockType) wStrong *= mult;
                else if (heroData.neutralBlock == heroData.spawnBoostBlockType) wNeutral *= mult;
                else if (heroData.weakBlock == heroData.spawnBoostBlockType) wWeak *= mult;
            }

            float total = wStrong + wNeutral + wWeak;
            float roll = Random.Range(0f, total);

            if (roll <= wStrong) return heroData.strongBlock;
            if (roll <= wStrong + wNeutral) return heroData.neutralBlock;
            return heroData.weakBlock;
        }

        private void ApplySprite(GameObject obj, Sprite sprite)
        {
            if (sprite == null) return;

            SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>();
            if (renderer != null)
                renderer.sprite = sprite;
            else
                Debug.Log($"BlockSpawner: SpriteRenderer não encontrado em {obj.name}.");
        }
    }
}