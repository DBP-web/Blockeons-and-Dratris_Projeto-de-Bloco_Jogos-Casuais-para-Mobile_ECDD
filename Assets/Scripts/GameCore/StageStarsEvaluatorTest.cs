using UnityEngine;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

public class StageStarsEvaluatorTest : MonoBehaviour
{
    public SOStageData tutorialStage; // ex: Vila1-1
    public SOStageData normalStage;   // ex: uma fase index 5+

    [ContextMenu("Rodar testes")]
    private void Run()
    {
        Debug.Log("Tutorial vitória + objetivo (esperado 3): " +
            StageStarsEvaluator.Evaluate(tutorialStage, new BattleOutcome
            { victory = true, tutorialObjectiveCompleted = true }));

        Debug.Log("Tutorial vitória sem objetivo (esperado 0): " +
            StageStarsEvaluator.Evaluate(tutorialStage, new BattleOutcome
            { victory = true, tutorialObjectiveCompleted = false }));

        Debug.Log("Tutorial já concluído, só vitória (esperado 1): " +
            StageStarsEvaluator.Evaluate(tutorialStage, new BattleOutcome
            { victory = true, tutorialAlreadyCompleted = true }));

        Debug.Log("Comum só vitória (esperado 1): " +
            StageStarsEvaluator.Evaluate(normalStage, new BattleOutcome
            { victory = true }));

        Debug.Log("Comum + ouro, HP 30% (esperado 2): " +
            StageStarsEvaluator.Evaluate(normalStage, new BattleOutcome
            { victory = true, collectedGoldOrCrystal = true, heroHpPercent = 0.3f }));

        Debug.Log("Comum + ouro, HP 80% (esperado 3): " +
            StageStarsEvaluator.Evaluate(normalStage, new BattleOutcome
            { victory = true, collectedGoldOrCrystal = true, heroHpPercent = 0.8f }));

        Debug.Log("Derrota (esperado 0): " +
            StageStarsEvaluator.Evaluate(normalStage, new BattleOutcome
            { victory = false, collectedGoldOrCrystal = true, heroHpPercent = 1f }));
    }
}