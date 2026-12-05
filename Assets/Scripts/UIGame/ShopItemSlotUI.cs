using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    public class ShopItemSlotUI : MonoBehaviour
    {
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI priceText;
        public Button buyButton;
        public GameObject ownedLabel;

        private SOShopItem data;
        private SOPlayerWallet wallet;
        private System.Action onPurchased;

        public void Setup(SOShopItem item, SOPlayerWallet playerWallet, System.Action onPurchaseCallback)
        {
            data = item;
            wallet = playerWallet;
            onPurchased = onPurchaseCallback;

            iconImage.sprite = data.icon;
            nameText.text = data.displayName;
            priceText.text = $"{data.price} {(data.currency == ShopCurrencyType.Gold ? "Ouro" : "Cristais")}";

            bool owned = SaveSystem.Data.ownedItemIds.Contains(data.itemId);
            ownedLabel.SetActive(owned);
            buyButton.gameObject.SetActive(!owned);

            buyButton.onClick.RemoveAllListeners();
            buyButton.onClick.AddListener(TryBuy);
        }

        private void TryBuy()
        {
            bool success = data.currency == ShopCurrencyType.Gold
                ? wallet.TrySpendGold(data.price)
                : wallet.TrySpendCrystals(data.price);

            if (!success)
            {
                Debug.Log("Saldo insuficiente.");
                return;
            }

            SaveSystem.Data.ownedItemIds.Add(data.itemId);
            SaveSystem.Save();

            onPurchased?.Invoke();
        }
    }
}