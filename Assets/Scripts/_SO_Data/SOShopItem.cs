using UnityEngine;

namespace BlockeonsDratris.Data
{
    public enum ShopCurrencyType { Gold, Crystals }
    public enum ShopItemType { Skin, BlockVisual }

    [CreateAssetMenu(fileName = "SOShopItem", menuName = "BlockeonsDratris/Shop Item")]
    public class SOShopItem : ScriptableObject
    {
        public string itemId;
        public string displayName;
        public Sprite icon;
        public ShopItemType itemType;

        public ShopCurrencyType currency;
        public int price;

        [Tooltip("Se for um bloco novo, referencia o tipo ofensivo que ele substitui/melhora")]
        public OffensiveBlockType relatedBlockType;
    }
}