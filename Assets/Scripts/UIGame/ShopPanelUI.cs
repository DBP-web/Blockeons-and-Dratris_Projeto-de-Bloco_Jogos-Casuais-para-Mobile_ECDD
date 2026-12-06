using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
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

        void Awake()
        {
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        void OnEnable()
        {
            PopulateShop();
        }

        private void PopulateShop()
        {
            foreach (Transform child in itemsContainer)
                Destroy(child.gameObject);

            foreach (var item in allItems)
            {
                var slotObj = Instantiate(itemSlotPrefab, itemsContainer);
                var slotUI = slotObj.GetComponent<ShopItemSlotUI>();
                slotUI.Setup(item, playerWallet, OnPurchaseCompleted);
            }
        }

        private void OnPurchaseCompleted()
        {
            PopulateShop(); // refresca estado (ex: marcar como "comprado")
        }
    }
}