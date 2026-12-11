using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    public class ShopPanelUI : MonoBehaviour
    {
        [Header("Catálogo")]
        public List<SOShopItem> allItems;

        [Header("UI")]
        public Transform itemsContainer;
        public GameObject itemSlotPrefab;
        public Button closeButton;

        [Header("Dependência")]
        public SOPlayerWallet playerWallet;

        private readonly List<ShopItemSlotUI> slots = new List<ShopItemSlotUI>();
        private bool built = false;

        void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(() => MapWindowManager.Close(gameObject));
        }

        void OnEnable()
        {
            if (!built) BuildShop();
            RefreshAll();
            InventorySystem.OnInventoryChanged += RefreshAll;
            if (playerWallet != null)
            {
                playerWallet.OnGoldChanged += HandleWalletChanged;
                playerWallet.OnCrystalsChanged += HandleWalletChanged;
            }
        }

        void OnDisable()
        {
            InventorySystem.OnInventoryChanged -= RefreshAll;
            if (playerWallet != null)
            {
                playerWallet.OnGoldChanged -= HandleWalletChanged;
                playerWallet.OnCrystalsChanged -= HandleWalletChanged;
            }
            MapWindowManager.Close(gameObject);
        }

        private void HandleWalletChanged(int _) => RefreshAll();

        // Cria os slots uma única vez
        private void BuildShop()
        {
            foreach (Transform child in itemsContainer)
                Destroy(child.gameObject);

            slots.Clear();

            foreach (var item in allItems)
            {
                if (item == null) continue;

                var slotObj = Instantiate(itemSlotPrefab, itemsContainer);
                var slotUI = slotObj.GetComponent<ShopItemSlotUI>();
                slotUI.Setup(item, playerWallet);
                slots.Add(slotUI);
            }

            built = true;
        }

        private void RefreshAll()
        {
            foreach (var slot in slots)
                if (slot != null) slot.Refresh();
        }
    }
}