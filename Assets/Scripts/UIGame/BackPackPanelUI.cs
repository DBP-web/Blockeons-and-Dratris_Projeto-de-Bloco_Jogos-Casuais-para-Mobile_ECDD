using UnityEngine;
using TMPro;
using UnityEngine.UI;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    public class BackpackPanelUI : MonoBehaviour
    {
        [Header("Lista de itens comprados para preencher com prefabs de slot)")]
        public Transform ownedItemsContainer;
        public GameObject ownedItemSlotPrefab;

        public Button closeButton;

        void Awake()
        {
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            foreach (Transform child in ownedItemsContainer)
                Destroy(child.gameObject);

            foreach (var itemId in BlockeonsDratris.Core.SaveSystem.Data.ownedItemIds)
            {
                var slot = Instantiate(ownedItemSlotPrefab, ownedItemsContainer);
                var label = slot.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = itemId;
            }
        }
    }
}