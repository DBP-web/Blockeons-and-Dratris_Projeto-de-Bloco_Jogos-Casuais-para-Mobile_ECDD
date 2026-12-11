using UnityEngine;

namespace BlockeonsDratris.Data
{
    public enum ShopCurrencyType { Gold, Crystals }

    public enum ShopItemType
    {
        VigorPotion, // consumível, empilhável
        WeaponBlock  // equipamento permanente, compra única
    }

    [CreateAssetMenu(fileName = "SOShopItem", menuName = "BlockeonsDratris/Shop Item")]
    public class SOShopItem : ScriptableObject
    {
        [Header("Identidade")]
        [Tooltip("Único e fixo. Ex: vigor_potion, might_sword, might_bow, might_battle_potion")]
        public string itemId;
        public string displayName;
        public Sprite icon;               // ícone na loja e na mochila
        public ShopItemType itemType;

        [Header("Preço")]
        public ShopCurrencyType currency;
        public int price;

        [Header("Somente WeaponBlock")]
        [Tooltip("Tipo de bloco ofensivo que este item substitui e melhora")]
        public OffensiveBlockType relatedBlockType;
        [Tooltip("Sprite que substitui o bloco original no tabuleiro")]
        public Sprite blockSprite;
        [Min(1f)]
        [Tooltip("Multiplicador aplicado ao dano final do bloco. 3 = triplo")]
        public float damageMultiplier = 3f;

        public bool IsStackable => itemType == ShopItemType.VigorPotion;
        public bool IsWeapon => itemType == ShopItemType.WeaponBlock;
    }
}