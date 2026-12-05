using System.Collections.Generic;
using UnityEngine;
using BlockeonsDratris.Blocks;
using BlockeonsDratris.Board;
using BlockeonsDratris.Combat;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.Core
{
    /// <summary>
    /// Acompanha o progresso do objetivo de tutorial e as estatísticas de estrelas
    /// durante UMA batalha. Zera em OnBattleStarted (inclui o Retry).
    /// Colocar na cena de batalha (ex: no mesmo objeto do StageRewardHandler).
    /// </summary>
    public class TutorialTracker : MonoBehaviour
    {
        [SerializeField] private BattleManager battleManager;
        [SerializeField] private BoardManager boardManager;

        // ---------- Estado público (somente leitura) ----------
        public SOStageData CurrentStage { get; private set; }
        public int StrongMatchCount { get; private set; }
        public int HealMatchCount { get; private set; }
        public int MaxShieldReached { get; private set; }
        public bool GoldMatched { get; private set; }
        public bool CrystalMatched { get; private set; }
        public bool SpecialAbilityUsed { get; private set; }
        public bool CollectedGoldOrCrystal => GoldMatched || CrystalMatched;

        /// <summary>True se esta fase é tutorial e ainda NÃO foi concluída antes.</summary>
        public bool TutorialActive { get; private set; }

        /// <summary>Objetivo cumprido nesta batalha (para fases de tutorial).</summary>
        public bool ObjectiveCompleted { get; private set; }

        /// <summary> True quando a habilidade especial está bloqueada nesta batalha:
        /// fase marcada com specialAbilityLocked e tutorial ainda não concluído.</summary>
        public bool SpecialAbilityLockedNow =>
            CurrentStage != null
            && CurrentStage.specialAbilityLocked
            && TutorialActive;


        // ---------- Eventos para a UI/feedback (etapas futuras) ----------
        public event System.Action OnTutorialStarted;
        public event System.Action OnObjectiveCompleted;
        public event System.Action<float> OnProgressChanged; // 0..1

        void Awake()
        {
            if (battleManager == null)
                battleManager = FindAnyObjectByType<BattleManager>();

            if (boardManager == null && battleManager != null)
                boardManager = battleManager.boardManager;
        }

        void OnEnable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted += HandleBattleStarted;
            battleManager.OnStepResolved += HandleStepResolved;
            battleManager.OnShieldChanged += HandleShieldChanged;
            battleManager.OnSpecialAbilityUsed += HandleSpecialAbilityUsed;
            battleManager.OnVictory += HandleVictory;

            if (boardManager != null)
                boardManager.OnChainStep += HandleChainStep;
        }

        void OnDisable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted -= HandleBattleStarted;
            battleManager.OnStepResolved -= HandleStepResolved;
            battleManager.OnShieldChanged -= HandleShieldChanged;
            battleManager.OnSpecialAbilityUsed -= HandleSpecialAbilityUsed;
            battleManager.OnVictory -= HandleVictory;

            if (boardManager != null)
                boardManager.OnChainStep -= HandleChainStep;
        }

        // ---------- Ciclo da batalha ----------

        private void HandleBattleStarted()
        {
            StrongMatchCount = 0;
            HealMatchCount = 0;
            MaxShieldReached = 0;
            GoldMatched = false;
            CrystalMatched = false;
            SpecialAbilityUsed = false;
            ObjectiveCompleted = false;

            CurrentStage = FindCurrentStage();

            TutorialActive = CurrentStage != null
                             && CurrentStage.IsTutorial
                             && !IsTutorialAlreadyCompleted(CurrentStage);

            if (TutorialActive)
            {
                OnTutorialStarted?.Invoke();
                OnProgressChanged?.Invoke(0f);
            }
        }

        /// <summary>
        /// Chamado a cada elo da chain. As matches em si vêm do BoardManager,
        /// então escuto OnChainStep indiretamente: o BattleManager não repassa os grupos
        /// em OnStepResolved, por isso o Tracker também assina o BoardManager.
        /// </summary>
        private void HandleStepResolved(CombatResult result, int chainIndex)
        {
            // Ouro/cristal vêm do CombatResult (goldGained/crystalsGained > 0 = houve match).
            if (result.goldGained > 0) GoldMatched = true;
            if (result.crystalsGained > 0) CrystalMatched = true;

            EvaluateObjective();
        }

        private void HandleChainStep(List<MatchGroup> matches, int chainIndex)
        {
            if (matches == null || battleManager == null || battleManager.heroData == null) return;

            foreach (var group in matches)
            {
                if (group == null || group.blocks == null || group.blocks.Count == 0) continue;

                BlockBase sample = group.blocks[0];

                switch (sample)
                {
                    case OffensiveBlock offensive:
                        if (offensive.offensiveType == battleManager.heroData.strongBlock)
                            StrongMatchCount++;
                        break;

                    case SupportBlock support:
                        if (support.supportType == SupportBlockType.Cura)
                            HealMatchCount++;
                        break;
                }
            }
            // A avaliação do objetivo acontece em HandleStepResolved, logo depois
            // (BattleManager assina OnChainStep primeiro e dispara OnStepResolved).
        }

        private void HandleShieldChanged(int currentShield)
        {
            if (currentShield > MaxShieldReached)
                MaxShieldReached = currentShield;

            EvaluateObjective();
        }

        private void HandleSpecialAbilityUsed()
        {
            SpecialAbilityUsed = true;
            EvaluateObjective();
        }

        private void HandleVictory(int gold, int crystals)
        {
            EvaluateObjective();
        }

        // ---------- Objetivo ----------

        private void EvaluateObjective()
        {
            if (!TutorialActive || ObjectiveCompleted || CurrentStage == null) return;

            bool done = false;
            float progress = 0f;
            int target = Mathf.Max(1, CurrentStage.tutorialTargetValue);

            switch (CurrentStage.tutorialObjective)
            {
                case TutorialObjectiveType.StrongMatches:
                    done = StrongMatchCount >= target;
                    progress = Mathf.Clamp01((float)StrongMatchCount / target);
                    break;

                case TutorialObjectiveType.ShieldPoints:
                    done = MaxShieldReached >= target;
                    progress = Mathf.Clamp01((float)MaxShieldReached / target);
                    break;

                case TutorialObjectiveType.HealMatches:
                    done = HealMatchCount >= target;
                    progress = Mathf.Clamp01((float)HealMatchCount / target);
                    break;

                case TutorialObjectiveType.GoldAndCrystal:
                    done = GoldMatched || CrystalMatched;
                    progress = (GoldMatched || CrystalMatched) ? 1f : 0f;
                    break;

                case TutorialObjectiveType.UseSpecialAbility:
                    // Fase 5: precisa usar o especial E vencer (vitória chega depois do uso)
                    done = SpecialAbilityUsed;
                    progress = SpecialAbilityUsed ? 1f : 0f;
                    break;
            }

            OnProgressChanged?.Invoke(progress);

            if (done)
            {
                ObjectiveCompleted = true;
                OnObjectiveCompleted?.Invoke();
            }
        }

        // ---------- Auxiliares ----------

        private SOStageData FindCurrentStage()
        {
            var core = GameCore.Instance;
            if (core == null) return null;
            return core.currentStageData;
        }

        /// <summary>Tutorial concluído = a fase já tem pelo menos 1 estrela salva para este herói.</summary>
        private bool IsTutorialAlreadyCompleted(SOStageData stage)
        {
            var hero = GameCore.Instance != null ? GameCore.Instance.selectedHero : null;
            if (hero == null) return false;
            return SaveSystem.GetStars(hero.heroName, stage.stageIndex) > 0;
        }

        /// <summary>Monta o resumo que o StageStarsEvaluator precisa.</summary>
        public BattleOutcome BuildOutcome(bool victory)
        {
            float hpPercent = 0f;
            if (battleManager != null && battleManager.heroData != null && battleManager.heroData.maxHP > 0)
                hpPercent = (float)battleManager.currentHeroHP / battleManager.heroData.maxHP;

            return new BattleOutcome
            {
                victory = victory,
                heroHpPercent = hpPercent,
                collectedGoldOrCrystal = CollectedGoldOrCrystal,
                tutorialObjectiveCompleted = ObjectiveCompleted,
                tutorialAlreadyCompleted = !TutorialActive && CurrentStage != null && CurrentStage.IsTutorial
            };
        }
    }
}