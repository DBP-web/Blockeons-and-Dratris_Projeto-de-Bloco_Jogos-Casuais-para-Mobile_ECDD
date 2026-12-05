using UnityEngine;

namespace BlockeonsDratris.Data
{
    public enum TutorialObjectiveType
    {
        None,               // fase comum (sem tutorial)
        StrongMatches,      // Fase 1: X matches do bloco forte do herói
        ShieldPoints,       // Fase 2: chegar a X pontos de escudo
        HealMatches,        // Fase 3: X matches de coração
        GoldAndCrystal,     // Fase 4: 1 match de ouro + 1 match de cristal
        UseSpecialAbility   // Fase 5: encher o SP e usar a habilidade especial
    }

    [CreateAssetMenu(fileName = "SOStageData", menuName = "BlockeonsDratris/Stage Data")]
    public class SOStageData : ScriptableObject
    {
        [Header("Identificação")]
        public string stageId;
        public int stageIndex; // ordem sequencial no mapa, 0-based

        [Header("Dados de Combate")]
        public SOEnemyData enemyData;
        public GameModeType gameMode = GameModeType.Normal;

        [Header("Descrição exibida no botão de Missão")]
        [TextArea] public string missionDescription;

        [Header("Tutorial (deixe None em fases comuns)")]
        public TutorialObjectiveType tutorialObjective = TutorialObjectiveType.None;
        [Tooltip("Meta numérica: Fase 1 = 5 matches, Fase 2 = 10 de escudo, Fase 3 = 3 curas. Fases 4 e 5 ignoram.")]
        public int tutorialTargetValue = 0;
        [Tooltip("Habilidade especial bloqueada (barra de SP não enche)? Marque nas fases 1 a 4.")]
        public bool specialAbilityLocked = false;

        [Header("Visual no mapa")]
        public Vector2 mapPosition; // posição do marco no mapa (opcional, se não usar layout manual)

        public bool IsTutorial => tutorialObjective != TutorialObjectiveType.None;
    }
}