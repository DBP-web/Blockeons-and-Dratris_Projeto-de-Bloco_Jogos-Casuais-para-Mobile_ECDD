using System;
using System.Collections.Generic;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.Core
{
    /// <summary>
    /// Inventário: poções empilháveis e armas de compra única (equipar/desequipar).
    /// Só um item equipado por tipo de bloco ofensivo (a lógica do tipo vem do SOShopItem).
    /// </summary>
    public static class InventorySystem
    {
        public const string VigorPotionId = "vigor_potion";

        public static event Action OnInventoryChanged;

        // ---------- Consulta ----------

        public static int GetCount(string itemId)
        {
            int n = 0;
            foreach (var id in SaveSystem.Data.inventoryItemIds)
                if (id == itemId) n++;
            return n;
        }

        public static bool Has(string itemId) => GetCount(itemId) > 0;

        public static bool IsEquipped(string itemId)
            => SaveSystem.Data.equippedItemIds.Contains(itemId);

        /// <summary>Armas são compra única; poções podem ser compradas várias vezes.</summary>
        public static bool CanBuy(SOShopItem item)
        {
            if (item == null) return false;
            return item.IsStackable || !Has(item.itemId);
        }

        // ---------- Alterações ----------

        public static void Add(string itemId)
        {
            SaveSystem.Data.inventoryItemIds.Add(itemId);
            SaveSystem.Save();
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Remove 1 unidade (usado ao consumir poção).</summary>
        public static bool RemoveOne(string itemId)
        {
            bool removed = SaveSystem.Data.inventoryItemIds.Remove(itemId);
            if (!removed) return false;

            SaveSystem.Save();
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>Usa uma poção de vigor: só consome se o vigor não estiver cheio.</summary>
        public static bool TryUseVigorPotion()
        {
            if (!Has(VigorPotionId)) return false;
            if (!VigorSystem.TryAdd(1)) return false; // barra cheia: não gasta a poção

            RemoveOne(VigorPotionId);
            return true;
        }

        /// <summary>
        /// Equipa ou desequipa uma arma. Ao equipar, desequipa outra arma do mesmo
        /// tipo ofensivo (proteção caso existam várias para o mesmo bloco no futuro).
        /// </summary>
        public static void ToggleEquip(SOShopItem item, IList<SOShopItem> catalog)
        {
            if (item == null || !item.IsWeapon || !Has(item.itemId)) return;

            var equipped = SaveSystem.Data.equippedItemIds;

            if (equipped.Contains(item.itemId))
            {
                equipped.Remove(item.itemId);
            }
            else
            {
                if (catalog != null)
                {
                    foreach (var other in catalog)
                    {
                        if (other != null && other != item && other.IsWeapon
                            && other.relatedBlockType == item.relatedBlockType)
                            equipped.Remove(other.itemId);
                    }
                }
                equipped.Add(item.itemId);
            }

            SaveSystem.Save();
            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Usado na etapa 5: devolve a arma equipada para um tipo ofensivo, ou null.
        /// </summary>
        public static SOShopItem GetEquippedWeapon(OffensiveBlockType type, IList<SOShopItem> catalog)
        {
            if (catalog == null) return null;

            foreach (var item in catalog)
            {
                if (item != null && item.IsWeapon
                    && item.relatedBlockType == type
                    && IsEquipped(item.itemId))
                    return item;
            }
            return null;
        }
    }
}