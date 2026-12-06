using UnityEngine;

namespace BlockeonsDratris.Data
{
    public enum AchievementConditionType
    {
        ChainLength,           // atingir X de chain numa única partida
        GoldInSingleMatch,     // acumular X de ouro numa partida
        CrystalsInSingleMatch  // acumular X de cristais numa partida
    }

    [CreateAssetMenu(fileName = "SOAchievementData", menuName = "BlockeonsDratris/Achievement Data")]
    public class SOAchievementData : ScriptableObject
    {
        public string id;
        public string title;                   // "Maldito da Corrente"
        [TextArea] public string description;  // "Fazer uma chain/combo de 10 elos"
        public Sprite icon;

        public AchievementConditionType conditionType;
        public int targetValue;

        [Header("Recompensa")]
        public int crystalReward = 50;
    }
}