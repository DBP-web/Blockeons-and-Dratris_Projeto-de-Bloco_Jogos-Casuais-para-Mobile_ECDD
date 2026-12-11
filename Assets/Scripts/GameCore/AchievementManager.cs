using System.Collections.Generic;
using UnityEngine;
using BlockeonsDratris.Data;
using BlockeonsDratris.Combat;
using BlockeonsDratris.Board;

namespace BlockeonsDratris.Core
{
    public class AchievementManager : MonoBehaviour
    {
        public static AchievementManager Instance { get; private set; }

        [Header("Banco de Conquistas")]
        public List<SOAchievementData> allAchievements;

        [Header("Dependências (atribuídas na cena de batalha)")]
        public BattleManager battleManager;
        public BoardManager boardManager;

        // Progresso "desta partida" (zera a cada StartBattle)
        private int currentMatchGold;
        private int currentMatchCrystals;
        private int currentMatchMaxChain;

        public event System.Action<SOAchievementData> OnAchievementUnlocked;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable()
        {
            if (battleManager != null)
            {
                battleManager.OnBattleStarted += HandleBattleStarted;
                battleManager.OnStepResolved += HandleStepResolved;
            }

            if (boardManager != null)
            {
                boardManager.OnChainStep += HandleChainStep;
            }
        }

        void OnDisable()
        {
            if (battleManager != null)
            {
                battleManager.OnBattleStarted -= HandleBattleStarted;
                battleManager.OnStepResolved -= HandleStepResolved;
            }

            if (boardManager != null)
            {
                boardManager.OnChainStep -= HandleChainStep;
            }
        }

        // Chamado automaticamente quando o BattleManager é atribuído em runtime
        // (ex: ao carregar a cena de batalha, já que este manager é DontDestroyOnLoad)
        public void BindBattle(BattleManager bm, BoardManager bom)
        {
            if (battleManager != null) battleManager.OnBattleStarted -= HandleBattleStarted;
            if (battleManager != null) battleManager.OnStepResolved -= HandleStepResolved;
            if (boardManager != null) boardManager.OnChainStep -= HandleChainStep;

            battleManager = bm;
            boardManager = bom;

            battleManager.OnBattleStarted += HandleBattleStarted;
            battleManager.OnStepResolved += HandleStepResolved;
            boardManager.OnChainStep += HandleChainStep;
        }

        private void HandleBattleStarted()
        {
            currentMatchGold = 0;
            currentMatchCrystals = 0;
            currentMatchMaxChain = 0;
        }

        private void HandleStepResolved(CombatResult result, int chainIndex)
        {
            currentMatchGold += result.goldGained;
            currentMatchCrystals += result.crystalsGained;

            CheckCondition(AchievementConditionType.GoldInSingleMatch, currentMatchGold);
            CheckCondition(AchievementConditionType.CrystalsInSingleMatch, currentMatchCrystals);
        }

        private void HandleChainStep(List<MatchGroup> matches, int chainIndex)
        {
            if (chainIndex > currentMatchMaxChain)
            {
                currentMatchMaxChain = chainIndex;
                CheckCondition(AchievementConditionType.ChainLength, currentMatchMaxChain);
            }
        }

        private void CheckCondition(AchievementConditionType type, int currentValue)
        {
            foreach (var ach in allAchievements)
            {
                if (ach.conditionType != type) continue;
                if (IsUnlocked(ach.id)) continue;

                if (currentValue >= ach.targetValue)
                {
                    Unlock(ach);
                }
            }
        }

        private void Unlock(SOAchievementData ach)
        {
            SaveSystem.Data.unlockedAchievementIds.Add(ach.id);
            SaveSystem.Save();
            OnAchievementUnlocked?.Invoke(ach);
            OnRewardsChanged?.Invoke();
        }

        public bool IsUnlocked(string id)
        {
            return SaveSystem.Data.unlockedAchievementIds.Contains(id);
        }

        // Chamado quando o jogador clica no brasão já desbloqueado na tela de Conquistas
        public bool TryClaimReward(SOAchievementData ach, SOPlayerWallet wallet)
        {
            string claimedKey = ach.id + "_claimed";
            if (!IsUnlocked(ach.id)) return false;
            if (SaveSystem.Data.unlockedAchievementIds.Contains(claimedKey)) return false;

            wallet.AddCrystals(ach.crystalReward);
            SaveSystem.Data.unlockedAchievementIds.Add(claimedKey);
            SaveSystem.Save();
            OnRewardsChanged?.Invoke();
            return true;
        }

        public bool IsClaimed(string id)
        {
            return SaveSystem.Data.unlockedAchievementIds.Contains(id + "_claimed");
        }

        /// <summary>True se existe alguma conquista desbloqueada com recompensa ainda não coletada.</summary>
        public bool HasPendingReward()
        {
            foreach (var ach in allAchievements)
            {
                if (ach == null) continue;
                if (IsUnlocked(ach.id) && !IsClaimed(ach.id))
                    return true;
            }
            return false;
        }

        public event System.Action OnRewardsChanged;

    }
}