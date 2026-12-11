using System.Collections.Generic;
using UnityEngine;
using BlockeonsDratris.Data;
using BlockeonsDratris.Blocks;
using BlockeonsDratris.Board;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.Combat
{
    public struct CombatResult
    {
        public float totalDamageToEnemy;
        public float totalHealToHero;
        public int goldGained;
        public int crystalsGained;
        public int energyGained;
        public int shieldGained;
    }

    public class DamageCalculator : MonoBehaviour
    {
        public SOHeroData heroData;

        [Header("Configuração de Energia")]
        [Tooltip("Energia gerada por bloco em um grupo de match (qualquer tipo)")]
        public int energyPerBlock = 1;

        [Header("Armas (catálogo da loja)")]
        [Tooltip("Os mesmos SOShopItem da loja. Usado para achar a arma equipada.")]
        public List<SOShopItem> shopCatalog;

        public CombatResult CalculateStep(List<MatchGroup> matches, int chainIndex)
        {
            CombatResult result = new CombatResult();

            float chainMult = DamageTables.GetChainMultiplier(chainIndex);

            foreach (var group in matches)
            {
                float sizeMult = DamageTables.GetGroupSizeMultiplier(group.Size);

                if (group.blocks.Count == 0) continue;

                BlockBase sample = group.blocks[0];

                // Energia é gerada por qualquer bloco combinado, independente do tipo
                result.energyGained += energyPerBlock * group.Size;

                switch (sample)
                {
                    case OffensiveBlock offensive:
                        {
                            float affinityMult = DamageTables.GetAffinityMultiplier(offensive.offensiveType, heroData);
                            float baseDamage = heroData.baseDamage * group.Size;
                            float finalDamage = baseDamage * affinityMult * sizeMult * chainMult;

                            // Arma equipada: multiplica o dano final (ex: x3), sem alterar afinidade
                            SOShopItem weapon = InventorySystem.GetEquippedWeapon(offensive.offensiveType, shopCatalog);
                            float weaponMult = weapon != null ? weapon.damageMultiplier : 1f;
                            finalDamage *= weaponMult;

                            result.totalDamageToEnemy += finalDamage;

                            Debug.Log($"[Damage] {offensive.offensiveType} x{group.Size} | base {baseDamage} | " +
                                      $"afinidade {affinityMult} | tamanho {sizeMult} | chain {chainMult} | " +
                                      $"arma x{weaponMult} = {finalDamage}");
                            break;
                        }

                    case SupportBlock support:
                        {
                            ApplySupportEffect(support, group.Size, sizeMult, chainMult, ref result);
                            break;
                        }

                    case ShieldBlock defence:
                        {
                            ApplyShieldEffect(defence, group.Size, sizeMult, chainMult, ref result);
                            break;
                        }
                }
            }

            return result;
        }

        private void ApplySupportEffect(SupportBlock support, int groupSize, float sizeMult, float chainMult, ref CombatResult result)
        {
            switch (support.supportType)
            {
                case SupportBlockType.Cura:
                    float baseHeal = DamageTables.FixedHealPerBlock * groupSize;
                    result.totalHealToHero += baseHeal * sizeMult * chainMult;
                    break;

                case SupportBlockType.Ouro:
                    result.goldGained += Mathf.RoundToInt(groupSize * 10 * sizeMult);
                    break;

                case SupportBlockType.Cristal:
                    result.crystalsGained += Mathf.RoundToInt(groupSize * 5 * sizeMult);
                    break;
            }
        }

        private void ApplyShieldEffect(ShieldBlock shield, int groupSize, float sizeMult, float chainMult, ref CombatResult result)
        {
            switch (shield.shieldBlocktype)
            {
                case ShieldBlockType.Shield:
                    result.shieldGained += Mathf.RoundToInt(groupSize * DamageTables.ShieldPerBlock * sizeMult * sizeMult);
                    break;
            }
        }
    }
}