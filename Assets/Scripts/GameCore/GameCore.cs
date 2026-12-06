using UnityEngine;
using BlockeonsDratris.Data;
using BlockeonsDratris.Combat;

namespace BlockeonsDratris.Core
{
    public class GameCore : MonoBehaviour
    {
        [Header("Referências de Cena")]
        public BattleManager battleManager;

        [Header("Fase em disputa")]
        public int currentStageIndex;
        public SOStageData currentStageData; // NOVO: dados completos da fase atual

        [Header("Seleção Atual (definida pelo menu/seleção de herói)")]
        public SOHeroData selectedHero;
        public SOEnemyData selectedEnemy;

        public static GameCore Instance { get; private set; }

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

        // stageData é opcional: a tela de seleção de personagem não tem fase ainda.
        public void SetSelection(SOHeroData hero, SOEnemyData enemy, int stageIndex = 0, SOStageData stageData = null)
        {
            selectedHero = hero;
            selectedEnemy = enemy;
            currentStageIndex = stageIndex;
            currentStageData = stageData;
        }

        public void RestartBattle()
        {
            if (selectedHero != null && selectedEnemy != null)
            {
                battleManager.StartBattle(selectedHero, selectedEnemy);
            }
        }
    }
}
