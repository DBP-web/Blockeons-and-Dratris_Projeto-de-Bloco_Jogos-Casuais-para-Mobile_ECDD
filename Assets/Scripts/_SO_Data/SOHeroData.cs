using UnityEngine;

namespace BlockeonsDratris.Data
{
    public enum SpecialAbilityType
    {
        GreatSlice,   // Guerreiro: golpe direto no inimigo
        BubbleFolding,  // Mago: reduz o dano recebido pelo herói por N turnos
        TargetShot      // Arqueiro: aumenta o spawn de blocos de flecha por N turnos
    }

    [CreateAssetMenu(fileName = "SOHeroData", menuName = "BlockeonsDratris/Hero Data")]
    public class SOHeroData : ScriptableObject
    {
        [Header("Identidade")]
        public string heroName;
        public HeroClassType classType;
        public Sprite portrait;

        [Header("Status Base")]
        public int maxHP = 100;
        public int maxShield = 100;
        public int baseDamage = 10;
        public int strength;
        public int intelligence;
        public int dexterity;

        [Header("Energia (para habilidades especiais via Tap/Hold)")]
        public int maxEnergy = 50;
        [Tooltip("Custo de energia para ativar a habilidade especial do herói")]
        public int specialAbilityCost = 50;
        [Tooltip("Dano base da habilidade especial (usado apenas por Great Slice)")]
        public int specialAbilityDamage = 500;

        [Header("Habilidade Especial - Identidade")]
        public SpecialAbilityType specialAbilityType = SpecialAbilityType.GreatSlice;
        public string specialAbilityName = "Great Slice";
        [Tooltip("Sprite exibido no botão de habilidade especial na tela de batalha")]
        public Sprite specialAbilityIcon;

        [Header("Habilidade Especial - Efeitos com duração")]
        [Tooltip("Duração do efeito em turnos (cada jogada válida do jogador = 1 turno). " +
                 "Mago: 15 | Arqueiro: 10 | Guerreiro: 0")]
        public int specialAbilityDurationTurns = 0;

        [Tooltip("BubbleFolding: fração do dano que o herói recebe enquanto ativo. " +
                 "0.25 = reduz 75% do dano do inimigo")]
        [Range(0f, 1f)] public float damageTakenMultiplierWhileActive = 0.25f;

        [Tooltip("TargetShot: aumento relativo na chance do bloco favorecido. 0.75 = +75%")]
        [Min(0f)] public float spawnBoostPercent = 0.75f;

        [Tooltip("TargetShot: tipo de bloco ofensivo favorecido")]
        public OffensiveBlockType spawnBoostBlockType = OffensiveBlockType.Flecha;

        [Header("Habilidade Especial - Energia durante o efeito")]
        [Tooltip("Enquanto a habilidade especial estiver ativa, o herói ganha 1 ponto de energia " +
                "a cada N blocos retirados. Mago e Arqueiro: 5")]
        [Min(1)] public int blocksPerEnergyPointWhileActive = 5;

        [Header("Afinidade Ofensiva (Forte/Neutro/Fraco)")]
        public OffensiveBlockType strongBlock;
        public OffensiveBlockType neutralBlock;
        public OffensiveBlockType weakBlock;

        public AffinityLevel GetAffinity(OffensiveBlockType blockType)
        {
            if (blockType == strongBlock) return AffinityLevel.Forte;
            if (blockType == neutralBlock) return AffinityLevel.Neutro;
            return AffinityLevel.Fraco;
        }

        /// <summary>True para habilidades que ficam ativas por vários turnos (Mago e Arqueiro).</summary>
        public bool HasTimedAbility =>
            specialAbilityType == SpecialAbilityType.BubbleFolding ||
            specialAbilityType == SpecialAbilityType.TargetShot;
    }
}