using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    public class BackpackSlotUI : MonoBehaviour
    {
        [Header("UI")]
        public Image iconImage;
        public TextMeshProUGUI countText;       // "x3" (só poções)
        public Button actionButton;             // clicar no slot inteiro
        public GameObject equippedBadge;        // selo "E" (só armas equipadas)

        private SOShopItem data;
        private IList<SOShopItem> catalog;

        public void Setup(SOShopItem item, int count, IList<SOShopItem> fullCatalog)
        {
            data = item;
            catalog = fullCatalog;

            if (iconImage != null) iconImage.sprite = item.icon;

            if (countText != null)
            {
                bool showCount = item.IsStackable;
                countText.gameObject.SetActive(showCount);
                if (showCount) countText.text = $"x{count}";
            }

            if (equippedBadge != null)
                equippedBadge.SetActive(item.IsWeapon && InventorySystem.IsEquipped(item.itemId));

            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(OnClicked);
            }
        }

        private void OnClicked()
        {
            if (data == null) return;

            if (data.IsWeapon)
            {
                InventorySystem.ToggleEquip(data, catalog);
                return;
            }

            if (data.itemType != ShopItemType.VigorPotion) return;

            // Diagnóstico claro: separa "id errado" de "barra cheia"
            if (data.itemId != InventorySystem.VigorPotionId)
            {
                Debug.LogError($"[Backpack] O itemId do asset é '{data.itemId}', mas o sistema espera '{InventorySystem.VigorPotionId}'. " +
                               "Corrija o itemId no SOShopItem da poção de vigor.");
                return;
            }

            if (VigorSystem.IsFull)
            {
                Debug.Log("[Backpack] Vigor já está cheio.");
                return;
            }

            if (!InventorySystem.TryUseVigorPotion())
                Debug.LogWarning("[Backpack] Não foi possível usar a poção.");
        }
    }
}