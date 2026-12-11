using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    public class ShopItemSlotUI : MonoBehaviour
    {
        [Header("UI")]
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI priceText;
        public Button buyButton;
        public TextMeshProUGUI buyButtonLabel;   // opcional: texto do botão
        public GameObject ownedLabel;            // opcional: "SOLD OUT"
        public TextMeshProUGUI ownedCountText;   // opcional: "x3" para poções

        [Header("Ícone da moeda (troca conforme o preço)")]
        public Image currencyIconImage;          // a imagem da sacola/gota no prefab
        public Sprite goldIconSprite;            // sacola de ouro
        public Sprite crystalIconSprite;         // cristal

        private SOShopItem data;
        private SOPlayerWallet wallet;

        public void Setup(SOShopItem item, SOPlayerWallet playerWallet)
        {
            data = item;
            wallet = playerWallet;

            bool isGold = data.currency == ShopCurrencyType.Gold;

            if (iconImage != null) iconImage.sprite = data.icon;
            if (nameText != null) nameText.text = data.displayName;

            // "G" = Gold, "C" = Crystal
            if (priceText != null)
                priceText.text = $"{data.price} {(isGold ? "G" : "C")}";

            if (currencyIconImage != null)
            {
                Sprite s = isGold ? goldIconSprite : crystalIconSprite;
                if (s != null) currencyIconImage.sprite = s;
            }

            if (buyButton != null)
            {
                buyButton.onClick.RemoveAllListeners();
                buyButton.onClick.AddListener(TryBuy);
            }

            Refresh();
        }

        /// <summary>Atualiza apenas o estado visual, sem recriar o slot.</summary>
        public void Refresh()
        {
            if (data == null) return;

            bool canBuy = InventorySystem.CanBuy(data);

            if (buyButton != null) buyButton.gameObject.SetActive(canBuy);
            if (ownedLabel != null) ownedLabel.SetActive(!canBuy);

            if (buyButton != null && canBuy && wallet != null)
            {
                bool affordable = data.currency == ShopCurrencyType.Gold
                    ? wallet.Gold >= data.price
                    : wallet.Crystals >= data.price;

                buyButton.interactable = affordable;
            }

            if (ownedCountText != null)
            {
                int count = InventorySystem.GetCount(data.itemId);
                bool show = data.IsStackable && count > 0;
                ownedCountText.gameObject.SetActive(show);
                if (show) ownedCountText.text = $"x{count}";
            }
        }

        private void TryBuy()
        {
            if (data == null || !InventorySystem.CanBuy(data)) return;

            bool paid = data.currency == ShopCurrencyType.Gold
                ? wallet.TrySpendGold(data.price)
                : wallet.TrySpendCrystals(data.price);

            if (!paid)
            {
                Debug.Log("Not enough " + (data.currency == ShopCurrencyType.Gold ? "gold." : "crystals."));
                return;
            }

            InventorySystem.Add(data.itemId); // salva e dispara OnInventoryChanged
            Refresh();
        }
    }
}