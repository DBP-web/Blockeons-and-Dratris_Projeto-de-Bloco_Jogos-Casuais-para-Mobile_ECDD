using BlockeonsDratris.Blocks;
using BlockeonsDratris.Board;
using BlockeonsDratris.Core;
using BlockeonsDratris.Data;
using System.Collections.Generic;
using UnityEngine;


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
        [SerializeField] private bool abilityActive = false;
        [SerializeField] private int abilityTurnsRemaining = 0;
        [SerializeField] private int blocksRemovedBuffer = 0; // blocos acumulados para conversão em energia
        public int currentHeroHP;
        public int currentEnemyHP;
        public int currentEnergy;
        public int currentShield = 0;
        public int movesSinceLastCounterAttack = 0;
        public int totalGoldGained = 0;
        public int totalCrystalsGained = 0;

        [Header("Configuração de Spawn")]
        public SOSpawnWeightConfig spawnConfig;
        public GameModeType currentMode;

        private bool battleEnded = false;

        public bool IsAbilityActive => abilityActive;
        public int AbilityTurnsRemaining => abilityTurnsRemaining;
        public int AbilityTotalTurns => heroData != null ? heroData.specialAbilityDurationTurns : 0;

        /// <summary>True enquanto o Arqueiro está com Target Shot ativo (o BlockSpawner lê isso na Etapa 3).</summary>
        public bool IsTargetShotActive =>
            abilityActive && heroData != null && heroData.specialAbilityType == SpecialAbilityType.TargetShot;

        /// <summary>True enquanto o Mago está com Bubble Folding ativo.</summary>
        public bool IsBubbleFoldingActive =>
            abilityActive && heroData != null && heroData.specialAbilityType == SpecialAbilityType.BubbleFolding;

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
        public event System.Action<int, int> OnCounterAttackCountdownChanged; // (Contador de movimentos do dos monstros)

        // Habilidades com duração (Mago e Arqueiro)
        public event System.Action<int, int> OnSpecialAbilityTurnsChanged; // (turnos restantes, turnos totais)
        public event System.Action OnSpecialAbilityEnded;

        void Awake()
        {
            if (damageCalculator == null)
                damageCalculator = GetComponent<DamageCalculator>();

            if (playerWallet != null)
                playerWallet.LoadFromSave();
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
            {
                boardManager.enabled = true;
                boardManager.ClearBoard();
            }

            currentHeroHP = heroData.maxHP;
            currentEnemyHP = enemyData.maxHP;
            currentEnergy = 0;
            currentShield = 0;
            movesSinceLastCounterAttack = 0;
            totalGoldGained = 0;
            totalCrystalsGained = 0;

            // Reseta qualquer habilidade com duração que tenha ficado ativa (ex: Retry)
            abilityActive = false;
            abilityTurnsRemaining = 0;
            blocksRemovedBuffer = 0;

            boardManager.spawner.Initialize(spawnConfig, hero, currentMode);
            boardManager.spawner.SetSpawnBoost(false); // garante reset no Retry
            boardManager.SetupBoard();

            OnBattleStarted?.Invoke();
            OnHeroHPChanged?.Invoke(currentHeroHP, heroData.maxHP);
            OnEnemyHPChanged?.Invoke(currentEnemyHP, enemyData.maxHP);
            OnEnergyChanged?.Invoke(currentEnergy, heroData.maxEnergy);
            OnShieldChanged?.Invoke(currentShield);
            NotifyCountdown();

            OnSpecialAbilityTurnsChanged?.Invoke(0, AbilityTotalTurns);

        }

        private TutorialTracker cachedTracker;

        private bool IsSpecialLocked()
        {
            if (cachedTracker == null)
                cachedTracker = FindAnyObjectByType<TutorialTracker>();

            return cachedTracker != null && cachedTracker.SpecialAbilityLockedNow;
        }

        private void HandleChainStep(List<MatchGroup> matches, int chainIndex)
        {
            if (battleEnded) return;

            CombatResult result = damageCalculator.CalculateStep(matches, chainIndex);

            // Com a habilidade ativa (Mago/Arqueiro), a energia deixa de ser 1 por bloco
            // e passa a ser 1 ponto a cada N blocos retirados (blocksPerEnergyPointWhileActive).
            int energyToAdd = result.energyGained;
            if (abilityActive && heroData.HasTimedAbility)
            {
                int blocksRemoved = CountBlocks(matches);
                energyToAdd = ConvertBlocksToEnergyWhileActive(blocksRemoved);
                result.energyGained = energyToAdd; // mantém o texto do ChainIndicator coerente
            }

            // Tutorial: nas fases com especial bloqueado, a energia não acumula.
            if (IsSpecialLocked())
                energyToAdd = 0;

            currentEnemyHP = Mathf.Max(0, currentEnemyHP - Mathf.RoundToInt(result.totalDamageToEnemy));
            currentHeroHP = Mathf.Min(heroData.maxHP, currentHeroHP + Mathf.RoundToInt(result.totalHealToHero));
            currentEnergy = Mathf.Min(heroData.maxEnergy, currentEnergy + energyToAdd);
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
        private int CountBlocks(List<MatchGroup> matches)
        {
            int total = 0;
            foreach (var group in matches)
                if (group != null) total += group.Size;
            return total;
        }

        /// <summary>
        /// Acumula os blocos retirados e devolve quantos pontos inteiros de energia foram formados.
        /// O resto fica guardado para os próximos matches.
        /// </summary>
        private int ConvertBlocksToEnergyWhileActive(int blocksRemoved)
        {
            int blocksPerPoint = Mathf.Max(1, heroData.blocksPerEnergyPointWhileActive);

            blocksRemovedBuffer += blocksRemoved;
            int points = blocksRemovedBuffer / blocksPerPoint;
            blocksRemovedBuffer %= blocksPerPoint;

            return points;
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

            // Uma jogada terminada = 1 turno consumido da habilidade ativa.
            // Vem DEPOIS do contra-ataque, então o último turno do Mago ainda protege.
            TickAbilityTurn();

            NotifyCountdown();
        }

        private void TickAbilityTurn()
        {
            if (!abilityActive || battleEnded) return;

            abilityTurnsRemaining--;
            OnSpecialAbilityTurnsChanged?.Invoke(abilityTurnsRemaining, AbilityTotalTurns);

            if (abilityTurnsRemaining <= 0)
                EndAbility();
        }

        private void EndAbility()
        {
            abilityActive = false;
            abilityTurnsRemaining = 0;
            blocksRemovedBuffer = 0; // descarta o resto de blocos ao terminar o efeito

            boardManager.spawner.SetSpawnBoost(false);

            OnSpecialAbilityTurnsChanged?.Invoke(0, AbilityTotalTurns);
            OnSpecialAbilityEnded?.Invoke();
        }

        private void NotifyCountdown()
        {
            int remaining = enemyData.movesPerCounterAttack - movesSinceLastCounterAttack;
            OnCounterAttackCountdownChanged?.Invoke(remaining, enemyData.movesPerCounterAttack);
        }

        private void ApplyEnemyCounterAttack()
        {
            if (battleEnded) return;

            int incomingDamage = enemyData.counterAttackDamage;

            // Bubble Folding (Mago): reduz o dano recebido (ex: multiplicador 0.25 = -75%)
            if (IsBubbleFoldingActive)
            {
                incomingDamage = Mathf.RoundToInt(incomingDamage * heroData.damageTakenMultiplierWhileActive);
                incomingDamage = Mathf.Max(1, incomingDamage); // nunca zera por arredondamento
            }

            int damageAfterShield = incomingDamage;

            if (currentShield > 0)
            {
                int absorbed = Mathf.Min(currentShield, incomingDamage);
                currentShield -= absorbed;
                damageAfterShield -= absorbed;

                OnShieldChanged?.Invoke(currentShield); // atualiza a UI do escudo imediatamente
            }

            currentHeroHP = Mathf.Max(0, currentHeroHP - damageAfterShield);
            OnEnemyCounterAttack?.Invoke(incomingDamage);
            OnHeroHPChanged?.Invoke(currentHeroHP, heroData.maxHP);

            CheckBattleEnd();
        }

        public bool TryUseSpecialAbility()
        {
            if (battleEnded) return false;
            if (abilityActive) return false; // não reativa enquanto o efeito está rodando
            if (IsSpecialLocked()) return false; // tutorial: especial ainda bloqueado
            if (currentEnergy < heroData.specialAbilityCost) return false;

            currentEnergy -= heroData.specialAbilityCost;
            OnEnergyChanged?.Invoke(currentEnergy, heroData.maxEnergy);
            OnSpecialAbilityUsed?.Invoke();

            if (heroData.HasTimedAbility)
            {
                // Mago / Arqueiro: ativa o efeito por N turnos
                abilityActive = true;
                abilityTurnsRemaining = heroData.specialAbilityDurationTurns;
                blocksRemovedBuffer = 0;
                OnSpecialAbilityTurnsChanged?.Invoke(abilityTurnsRemaining, AbilityTotalTurns);

                if (heroData.specialAbilityType == SpecialAbilityType.TargetShot)
                {
                    boardManager.spawner.SetSpawnBoost(true);
                    boardManager.ConvertWeakBlocksToBoostType(heroData.weakBlock);
                }

                return true;
            }

            // Guerreiro (Great Slice): dano direto ao inimigo
            int abilityDamage = heroData.specialAbilityDamage;
            currentEnemyHP = Mathf.Max(0, currentEnemyHP - abilityDamage);

            OnEnemyHPChanged?.Invoke(currentEnemyHP, enemyData.maxHP);
            OnSpecialAbilityDamageDealt?.Invoke(abilityDamage);

            CheckBattleEnd();

            return true;
        }

        private void CheckBattleEnd()
        {
            if (currentEnemyHP <= 0 && !battleEnded)
            {
                battleEnded = true;
                boardManager.enabled = false;
                ClearAbilityStateSilently();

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
                boardManager.enabled = false;
                ClearAbilityStateSilently();
                OnDefeat?.Invoke();
            }
        }

        /// <summary>
        /// Encerra o estado da habilidade com duração quando a batalha termina (vitória/derrota).
        /// Diferente de EndAbility, não faz parte do fluxo normal de turnos; apenas zera o estado
        /// e notifica a UI para esconder o indicador de turnos.
        /// </summary>
        private void ClearAbilityStateSilently()
        {
            if (!abilityActive) return;

            abilityActive = false;
            abilityTurnsRemaining = 0;
            blocksRemovedBuffer = 0;

            boardManager.spawner.SetSpawnBoost(false);

            OnSpecialAbilityTurnsChanged?.Invoke(0, AbilityTotalTurns);
            OnSpecialAbilityEnded?.Invoke();
        }
    }
}
