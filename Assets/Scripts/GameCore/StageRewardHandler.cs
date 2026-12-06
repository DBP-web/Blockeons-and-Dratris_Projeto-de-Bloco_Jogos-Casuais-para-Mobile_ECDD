using UnityEngine;
using BlockeonsDratris.Combat;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.Core
{
    /// <summary>
    /// Resultado consolidado da batalha para a UI (Etapa 6).
    /// </summary>
    public struct StageResult
    {
        public bool victory;
        public int stars;               // 0 a 3
        public bool unlockedNextStage;  // true se esta vitória liberou a próxima fase
        public bool wasTutorial;        // fase de tutorial na primeira conclusão
        public bool tutorialFailed;     // tutorial vencido, mas sem cumprir o objetivo
    }

    public class StageRewardHandler : MonoBehaviour
    {
        [SerializeField] private BattleManager battleManager;
        [SerializeField] private TutorialTracker tutorialTracker;

        /// <summary>Disparado depois de gravar estrelas e desbloqueio. A UI deve ouvir este evento.</summary>
        public event System.Action<StageResult> OnStageResult;

        /// <summary>Último resultado calculado (útil para quem abrir a UI depois).</summary>
        public StageResult LastResult { get; private set; }

        void Awake()
        {
            if (battleManager == null)
                battleManager = FindAnyObjectByType<BattleManager>();

            if (tutorialTracker == null)
                tutorialTracker = FindAnyObjectByType<TutorialTracker>();

            if (battleManager == null)
                Debug.LogError("StageRewardHandler: BattleManager não encontrado na cena!");

            if (tutorialTracker == null)
                Debug.LogWarning("StageRewardHandler: TutorialTracker não encontrado. " +
                                 "Estrelas serão calculadas sem dados de tutorial.");
        }

        void OnEnable()
        {
            if (battleManager == null) return;

            battleManager.OnVictory += HandleVictory;
            battleManager.OnDefeat += HandleDefeat;
        }

        void OnDisable()
        {
            if (battleManager == null) return;

            battleManager.OnVictory -= HandleVictory;
            battleManager.OnDefeat -= HandleDefeat;
        }

        private void HandleDefeat()
        {
            // Derrota: 0 estrelas, não libera nada, não altera o save.
            var result = new StageResult
            {
                victory = false,
                stars = 0,
                unlockedNextStage = false,
                wasTutorial = false,
                tutorialFailed = false
            };

            LastResult = result;
            OnStageResult?.Invoke(result);
        }

        private void HandleVictory(int goldGained, int crystalsGained)
        {
            var core = GameCore.Instance;
            SOStageData stage = core != null ? core.currentStageData : null;
            SOHeroData hero = core != null ? core.selectedHero : null;
            int currentStageIndex = core != null ? core.currentStageIndex : 0;

            // Recorde de ouro (mantido como antes)
            if (goldGained > SaveSystem.Data.highScore)
                SaveSystem.Data.highScore = goldGained;

            // Monta o resumo da batalha
            BattleOutcome outcome;
            if (tutorialTracker != null)
            {
                outcome = tutorialTracker.BuildOutcome(true);
            }
            else
            {
                // Sem tracker: usa só o que o BattleManager sabe
                float hp = 0f;
                if (battleManager.heroData != null && battleManager.heroData.maxHP > 0)
                    hp = (float)battleManager.currentHeroHP / battleManager.heroData.maxHP;

                outcome = new BattleOutcome
                {
                    victory = true,
                    heroHpPercent = hp,
                    collectedGoldOrCrystal = goldGained > 0 || crystalsGained > 0,
                    tutorialObjectiveCompleted = false,
                    tutorialAlreadyCompleted = false
                };
            }

            int stars = StageStarsEvaluator.Evaluate(stage, outcome);
            bool shouldUnlock = StageStarsEvaluator.ShouldUnlockNextStage(stage, outcome);

            bool wasTutorial = stage != null && stage.IsTutorial && !outcome.tutorialAlreadyCompleted;
            bool tutorialFailed = wasTutorial && !outcome.tutorialObjectiveCompleted;

            // Grava estrelas (só se melhorar o recorde daquela fase para este herói)
            if (hero != null && stars > 0)
                SaveSystem.SetStarsIfBetter(hero.heroName, currentStageIndex, stars);

            // Desbloqueio da próxima fase
            bool unlockedNow = false;
            int nextStageIndex = currentStageIndex + 1;

            if (shouldUnlock && nextStageIndex > SaveSystem.Data.highestUnlockedStageIndex)
            {
                SaveSystem.Data.highestUnlockedStageIndex = nextStageIndex;
                unlockedNow = true;
            }

            Debug.Log($"[StageReward] Fase {currentStageIndex} | estrelas: {stars} | " +
                      $"libera próxima: {shouldUnlock} | tutorial falhou: {tutorialFailed} | " +
                      $"HP: {outcome.heroHpPercent:P0} | ouro/cristal: {outcome.collectedGoldOrCrystal} | " +
                      $"desbloqueada até: {SaveSystem.Data.highestUnlockedStageIndex}");

            SaveSystem.Save();

            var result = new StageResult
            {
                victory = true,
                stars = stars,
                unlockedNextStage = unlockedNow,
                wasTutorial = wasTutorial,
                tutorialFailed = tutorialFailed
            };

            LastResult = result;
            OnStageResult?.Invoke(result);
        }
    }
}
