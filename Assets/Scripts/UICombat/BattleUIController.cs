using UnityEngine;
using BlockeonsDratris.Combat;

namespace BlockeonsDratris.UI
{
    public class BattleUIController : MonoBehaviour
    {
        [Header("Dependência principal")]
        public BattleManager battleManager;

        [Header("Componentes de UI")]
        public HealthBarUI heroHealthBar;
        public HealthBarUI enemyHealthBar;
        public EnergyBarUI energyBar;
        public ShieldBarUI shieldBar;
        public ChainIndicatorUI chainIndicator;
        public BattleResultPanelUI resultPanel;

        [Header("Feedback de Contra-ataque")]
        public GameObject enemyAttackFeedbackPrefab;
        public Transform feedbackSpawnPoint;

        [Header("HUD adicional")]
        public TMPro.TextMeshProUGUI stageObjectiveText; // esse é o objetivo da partida, usar isso depois pra fazermos o tutorial.
        public TMPro.TextMeshProUGUI currentGoldText;
        public TMPro.TextMeshProUGUI currentCrystalsText;

        private void Start()
        {
            string objective = PlayerPrefs.GetString("CurrentStageObjective", "");
            if (!string.IsNullOrEmpty(objective))
                SetObjective(objective);
        }


        void OnEnable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted += HandleBattleStarted;
            battleManager.OnHeroHPChanged += HandleHeroHPChanged;
            battleManager.OnEnemyHPChanged += HandleEnemyHPChanged;
            battleManager.OnEnergyChanged += HandleEnergyChanged;
            battleManager.OnShieldChanged += HandleShieldChanged;
            battleManager.OnStepResolved += HandleStepResolved;
            battleManager.OnEnemyCounterAttack += HandleEnemyCounterAttack;
            battleManager.OnVictory += HandleVictory;
            battleManager.OnDefeat += HandleDefeat;
            battleManager.OnSpecialAbilityDamageDealt += HandleSpecialAbilityDamage;
            battleManager.OnStepResolved += HandleHudCurrency;
        }

        void OnDisable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted -= HandleBattleStarted;
            battleManager.OnHeroHPChanged -= HandleHeroHPChanged;
            battleManager.OnEnemyHPChanged -= HandleEnemyHPChanged;
            battleManager.OnEnergyChanged -= HandleEnergyChanged;
            battleManager.OnShieldChanged -= HandleShieldChanged;
            battleManager.OnStepResolved -= HandleStepResolved;
            battleManager.OnEnemyCounterAttack -= HandleEnemyCounterAttack;
            battleManager.OnVictory -= HandleVictory;
            battleManager.OnDefeat -= HandleDefeat;
            battleManager.OnSpecialAbilityDamageDealt -= HandleSpecialAbilityDamage;
            battleManager.OnStepResolved -= HandleHudCurrency;
        }

        private void HandleBattleStarted()
        {
            if (chainIndicator != null)
                chainIndicator.ShowChainStep(default, -1); // limpa indicador inicial
        }

        private void HandleHeroHPChanged(int current, int max)
        {
            if (heroHealthBar != null)
                heroHealthBar.SetHP(current, max);
        }

        private void HandleEnemyHPChanged(int current, int max)
        {
            if (enemyHealthBar != null)
                enemyHealthBar.SetHP(current, max);
        }

        private void HandleEnergyChanged(int current, int max)
        {
            if (energyBar != null)
                energyBar.SetEnergy(current, max);
        }

        private void HandleShieldChanged(int currentShield)
        {
            if (shieldBar != null)
                shieldBar.SetShield(currentShield);
        }

        private void HandleStepResolved(CombatResult result, int chainIndex)
        {
            if (chainIndicator != null)
                chainIndicator.ShowChainStep(result, chainIndex);
        }

        private void HandleEnemyCounterAttack(int damage)
        {
            if (enemyAttackFeedbackPrefab != null && feedbackSpawnPoint != null)
            {
                Instantiate(enemyAttackFeedbackPrefab, feedbackSpawnPoint.position, Quaternion.identity);
            }
        }

        private void HandleVictory(int goldGained, int crystalsGained)
        {
            if (resultPanel != null)
                resultPanel.ShowVictory(goldGained, crystalsGained);
        }

        private void HandleDefeat()
        {
            if (resultPanel != null)
                resultPanel.ShowDefeat();
        }

        private void HandleSpecialAbilityDamage(int damage)
        {
            if (chainIndicator != null)
            {
                chainIndicator.ShowSpecialAbilityResult(damage);
            }
        }
        private void HandleHudCurrency(BlockeonsDratris.Combat.CombatResult result, int chainIndex)
        {
            if (currentGoldText != null)
                currentGoldText.text = battleManager.totalGoldGained.ToString();

            if (currentCrystalsText != null)
                currentCrystalsText.text = battleManager.totalCrystalsGained.ToString();
        }

        public void SetObjective(string description)
        {
            if (stageObjectiveText != null)
                stageObjectiveText.text = description;
        }
    }
}
