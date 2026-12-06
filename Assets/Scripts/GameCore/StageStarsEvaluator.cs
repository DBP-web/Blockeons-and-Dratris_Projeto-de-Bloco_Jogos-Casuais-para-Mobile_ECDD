using BlockeonsDratris.Data;

namespace BlockeonsDratris.Core
{
    /// <summary>
    /// Resumo do que aconteceu na batalha. Quem encerra a batalha preenche isto
    /// e entrega ao StageStarsEvaluator.
    /// </summary>
    public struct BattleOutcome
    {
        public bool victory;

        // Vida do herói ao final (0..1). Ex: 0.5f = 50%.
        public float heroHpPercent;

        // Coletou ao menos 1 ouro ou 1 cristal durante a partida?
        public bool collectedGoldOrCrystal;

        // Objetivo do tutorial desta fase foi cumprido?
        public bool tutorialObjectiveCompleted;

        // O tutorial desta fase já foi concluído antes (em replays)?
        public bool tutorialAlreadyCompleted;
    }

    public static class StageStarsEvaluator
    {
        public const float ThreeStarsHpThreshold = 0.5f;

        /// <summary>Retorna 0 a 3 estrelas.</summary>
        public static int Evaluate(SOStageData stage, BattleOutcome outcome)
        {
            if (stage == null) return 0;
            if (!outcome.victory) return 0;

            // Fase de tutorial na primeira conclusão: exige o objetivo.
            // Se o tutorial já foi concluído antes, a fase se comporta como comum.
            bool tutorialRules = stage.IsTutorial && !outcome.tutorialAlreadyCompleted;

            return tutorialRules
                ? EvaluateTutorial(outcome)
                : EvaluateStandard(outcome);
        }

        /// <summary>Tutorial: 3 estrelas só com vitória + objetivo. Senão 0.</summary>
        private static int EvaluateTutorial(BattleOutcome o)
        {
            return o.tutorialObjectiveCompleted ? 3 : 0;
        }

        /// <summary>Comum: 1 = vitória; 2 = + ouro/cristal; 3 = + terminar com >= 50% de HP.</summary>
        private static int EvaluateStandard(BattleOutcome o)
        {
            if (!o.collectedGoldOrCrystal) return 1;

            return o.heroHpPercent >= ThreeStarsHpThreshold ? 3 : 2;
        }

        /// <summary>
        /// A fase libera a próxima? Derrota nunca libera.
        /// Tutorial inédito só libera com o objetivo cumprido (3 estrelas).
        /// </summary>
        public static bool ShouldUnlockNextStage(SOStageData stage, BattleOutcome outcome)
        {
            return Evaluate(stage, outcome) > 0;
        }
    }
}
