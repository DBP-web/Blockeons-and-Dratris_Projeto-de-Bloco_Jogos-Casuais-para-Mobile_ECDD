using System.Collections.Generic;
using UnityEngine;
using BlockeonsDratris.Data;
using BlockeonsDratris.Board;
using BlockeonsDratris.Blocks;

namespace BlockeonsDratris.Combat
{
    [RequireComponent(typeof(DamageCalculator))]
    public class BattleManager : MonoBehaviour
    {
        [Header("Dados da Batalha")]
        public SOHeroData heroData;
        public SOEnemyData enemyData;

        [Header("Referências")]
        public BoardManager boardManager;
        public DamageCalculator damageCalculator;

        [Header("Persistência de Recompensas")]
        public SOPlayerWallet playerWallet;

        [Header("Estado Runtime (somente leitura)")]
        public int currentHeroHP;
        public int currentEnemyHP;
        public int currentEnergy;
        public int currentShield = 0;
        public int movesSinceLastCounterAttack = 0;
        public int totalGoldGained = 0;
        public int totalCrystalsGained = 0;

        [Header("Pontuação")]
        public int currentScore = 0;

        // Chave usada para salvar o recorde no dispositivo.
        private const string HighScoreKey = "BlockeonsDratris_HighScore";

        // Permite consultar o recorde salvo.
        public int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);

        [Header("Configuração de Spawn")]
        public SOSpawnWeightConfig spawnConfig;
        public GameModeType currentMode;

        private bool battleEnded = false;

        // Eventos para a UI
        public event System.Action OnBattleStarted;
        public event System.Action<int, int> OnHeroHPChanged;
        public event System.Action<int, int> OnEnemyHPChanged;
        public event System.Action<int, int> OnEnergyChanged;
        public event System.Action<CombatResult, int> OnStepResolved;
        public event System.Action<int> OnEnemyCounterAttack;
        public event System.Action<int, int> OnVictory; // (totalGold, totalCrystals)
        public event System.Action OnDefeat;
        public event System.Action OnSpecialAbilityUsed; // uso da habilidade especial
        public event System.Action<int> OnSpecialAbilityDamageDealt; // uso da habilidade especial
        public event System.Action<int> OnShieldChanged; // para o escudo

        void Awake()
        {
            if (damageCalculator == null)
                damageCalculator = GetComponent<DamageCalculator>();
        }

        void OnEnable()
        {
            if (boardManager != null)
            {
                boardManager.OnChainStep += HandleChainStep;
                boardManager.OnBoardStable += HandleBoardStable;
            }
        }

        void OnDisable()
        {
            if (boardManager != null)
            {
                boardManager.OnChainStep -= HandleChainStep;
                boardManager.OnBoardStable -= HandleBoardStable;
            }
        }

        public void StartBattle(SOHeroData hero, SOEnemyData enemy)
        {
            heroData = hero;
            enemyData = enemy;
            damageCalculator.heroData = hero;

            battleEnded = false;
            if (boardManager != null)
                boardManager.enabled = true;

            currentHeroHP = heroData.maxHP;
            currentEnemyHP = enemyData.maxHP;
            currentEnergy = 0;
            currentShield = 0;
            movesSinceLastCounterAttack = 0;
            totalGoldGained = 0;
            totalCrystalsGained = 0;
            currentScore = 0;

            boardManager.spawner.Initialize(spawnConfig, hero, currentMode);
            boardManager.SetupBoard();

            OnBattleStarted?.Invoke();
            OnHeroHPChanged?.Invoke(currentHeroHP, heroData.maxHP);
            OnEnemyHPChanged?.Invoke(currentEnemyHP, enemyData.maxHP);
            OnEnergyChanged?.Invoke(currentEnergy, heroData.maxEnergy);
            OnShieldChanged?.Invoke(currentShield);
        }

        private void HandleChainStep(List<MatchGroup> matches, int chainIndex)
        {
            if (battleEnded) return;
            // Soma os blocos eliminados nesta combinação.
            int matchedBlocks = 0;

            foreach (var group in matches)
            {
                matchedBlocks += group.Size;
            }

            // Cada bloco vale 10 pontos.
            // Combinações em cadeia recebem um multiplicador maior.
            currentScore += matchedBlocks * 10 * Mathf.Max(1, chainIndex);

            CombatResult result = damageCalculator.CalculateStep(matches, chainIndex);

            currentEnemyHP = Mathf.Max(0, currentEnemyHP - Mathf.RoundToInt(result.totalDamageToEnemy));
            currentHeroHP = Mathf.Min(heroData.maxHP, currentHeroHP + Mathf.RoundToInt(result.totalHealToHero));
            currentEnergy = Mathf.Min(heroData.maxEnergy, currentEnergy + result.energyGained);
            currentShield = Mathf.Min(heroData.maxShield, currentShield + result.shieldGained);

            totalGoldGained += result.goldGained;
            totalCrystalsGained += result.crystalsGained;

            OnStepResolved?.Invoke(result, chainIndex);
            OnEnemyHPChanged?.Invoke(currentEnemyHP, enemyData.maxHP);
            OnHeroHPChanged?.Invoke(currentHeroHP, heroData.maxHP);
            OnEnergyChanged?.Invoke(currentEnergy, heroData.maxEnergy);
            OnShieldChanged?.Invoke(currentShield);

            CheckBattleEnd();
        }

        private void HandleBoardStable()
        {
            if (battleEnded) return;

            movesSinceLastCounterAttack++;

            if (movesSinceLastCounterAttack >= enemyData.movesPerCounterAttack)
            {
                movesSinceLastCounterAttack = 0;
                ApplyEnemyCounterAttack();
            }
        }

        private void ApplyEnemyCounterAttack()
        {
            if (battleEnded) return;

            int incomingDamage = enemyData.counterAttackDamage;
            int damageAfterShield = incomingDamage;

            if (currentShield > 0)
            {
                int absorbed = Mathf.Min(currentShield, incomingDamage);
                currentShield -= absorbed;
                damageAfterShield -= absorbed;

                OnShieldChanged?.Invoke(currentShield); // atualiza a UI do escudo imediatamente
            }

            currentHeroHP = Mathf.Max(0, currentHeroHP - damageAfterShield);
            OnEnemyCounterAttack?.Invoke(incomingDamage); // mantém o valor cheio do golpe para feedback visual do ataque
            OnHeroHPChanged?.Invoke(currentHeroHP, heroData.maxHP);

            CheckBattleEnd();
        }

        public bool TryUseSpecialAbility()
        {
            if (battleEnded) return false;
            if (currentEnergy < heroData.specialAbilityCost) return false;

            currentEnergy -= heroData.specialAbilityCost;
            OnEnergyChanged?.Invoke(currentEnergy, heroData.maxEnergy);
            OnSpecialAbilityUsed?.Invoke();

            // Aplica o dano da habilidade especial diretamente ao inimigo
            int abilityDamage = heroData.specialAbilityDamage;
            currentEnemyHP = Mathf.Max(0, currentEnemyHP - abilityDamage);

            OnEnemyHPChanged?.Invoke(currentEnemyHP, enemyData.maxHP);
            OnSpecialAbilityDamageDealt?.Invoke(abilityDamage); // NOVO: para popup/feedback visual do golpe especial

            CheckBattleEnd();

            return true;
        }

        private void CheckBattleEnd()
        {
            if (currentEnemyHP <= 0 && !battleEnded)
            {
                battleEnded = true;

                SaveHighScore();

                boardManager.enabled = false;

                if (playerWallet != null)
                {
                    playerWallet.AddGold(totalGoldGained);
                    playerWallet.AddCrystals(totalCrystalsGained);
                }

                OnVictory?.Invoke(totalGoldGained, totalCrystalsGained);
            }
            else if (currentHeroHP <= 0 && !battleEnded)
            {
                battleEnded = true;

                SaveHighScore();

                boardManager.enabled = false;

                // Notifica a interface de que o jogador perdeu.
                OnDefeat?.Invoke();
            }

        }
        // Salva a pontuação somente quando ela supera o recorde anterior.
        private void SaveHighScore()
        {
            if (currentScore > HighScore)
            {
                // Registra o novo recorde no armazenamento local.
                PlayerPrefs.SetInt(HighScoreKey, currentScore);

                // Garante que a alteração seja gravada.
                PlayerPrefs.Save();

                Debug.Log("Novo recorde salvo: " + currentScore);
            }
        }
    }
}