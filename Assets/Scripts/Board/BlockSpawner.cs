using UnityEngine;
using BlockeonsDratris.Data;
using BlockeonsDratris.Blocks;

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

        private SOGameModeConfig activeModeConfig;

        private bool spawnBoostActive = false;

        /// <summary>
        /// Liga/desliga o bônus de spawn da habilidade Target Shot.
        /// Chamado pelo BattleManager ao ativar e ao encerrar a habilidade.
        /// </summary>
        public void SetSpawnBoost(bool active)
        {
            spawnBoostActive = active;
        }

        /// <summary>
        /// Converte um bloco ofensivo existente para o tipo favorecido do Target Shot (troca tipo + sprite).
        /// Retorna true se houve conversão.
        /// </summary>
        public bool ConvertToBoostType(OffensiveBlock block)
        {
            if (block == null || heroData == null) return false;

            OffensiveBlockType target = heroData.spawnBoostBlockType;
            if (block.offensiveType == target) return false;

            block.offensiveType = target;
            ApplySprite(block.gameObject, spawnConfig.GetSpriteFor(target));
            return true;
        }


        public void Initialize(SOSpawnWeightConfig config, SOHeroData hero, GameModeType mode)
        {
            spawnConfig = config;
            heroData = hero;
            currentGameMode = mode;
            activeModeConfig = spawnConfig.GetConfigForMode(mode); // só aqui é setado
        }

        public GameObject SpawnRandomBlock(Transform parent)
        {
            // Sorteio 1: Raro vs Comum
            float roll1 = Random.Range(0f, 100f);

            if (activeModeConfig == null)
            {
                Debug.Log("BlockSpawner: Initialize não foi chamado. Usando fallback.");
                Initialize(spawnConfig, heroData, currentGameMode);
            }

            if (roll1 <= spawnConfig.rareChance)
            {
                return SpawnRareBlock(parent);
            }
            else
            {
                return SpawnCommonBlock(parent);
            }

        }

        private GameObject SpawnRareBlock(Transform parent)
        {
            float roll2 = Random.Range(0f, 100f);
            SupportBlockType chosenType;

            if (roll2 <= spawnConfig.healChance)
            {
                chosenType = SupportBlockType.Cura;
            }
            else if (roll2 <= spawnConfig.healChance + spawnConfig.goldChance)
            {
                chosenType = SupportBlockType.Ouro;
            }
            else
            {
                chosenType = SupportBlockType.Cristal;
            }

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
            ApplySprite(obj, spawnConfig.GetSpriteFor(chosenType));
            return obj;
        }

        /// <summary>
        /// Sorteia o tipo ofensivo usando os pesos do modo (forte/neutro/fraco).
        /// Com Target Shot ativo, o peso do bloco favorecido é multiplicado por (1 + spawnBoostPercent)
        /// e os três pesos são renormalizados (a soma total continua sendo respeitada no sorteio).
        /// </summary>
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
            {
                renderer.sprite = sprite;
            }
            else
            {
                Debug.Log($"BlockSpawner: SpriteRenderer não encontrado em {obj.name}.");
            }
        }
    }
}
