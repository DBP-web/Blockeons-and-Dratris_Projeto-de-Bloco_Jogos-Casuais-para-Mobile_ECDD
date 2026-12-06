using UnityEngine;
using BlockeonsDratris.Combat;

namespace BlockeonsDratris.Core
{
    public class BattleSceneInitializer : MonoBehaviour
    {
        public BattleManager battleManager;

        void Start()
        {
            var core = GameCore.Instance;

            if (core == null || core.selectedHero == null || core.selectedEnemy == null)
            {
                Debug.LogError("BattleSceneInitializer: GameCore ou dados de seleção ausentes.", this);
                return;
            }

            if (battleManager == null)
            {
                Debug.LogError("BattleSceneInitializer: atribua o BattleManager no Inspector.", this);
                return;
            }

            core.battleManager = battleManager;
            battleManager.StartBattle(core.selectedHero, core.selectedEnemy);

            AchievementManager.Instance?.BindBattle(battleManager, battleManager.boardManager);
        }
    }
}
