using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    public class BackpackPanelUI : MonoBehaviour
    {
        [Header("Catálogo (os mesmos SOShopItem da loja)")]
        public List<SOShopItem> allItems;

        [Header("UI")]
        public Transform itemsContainer;      // o Content (ou ItemContainer) da grade
        public GameObject slotPrefab;         // prefab com BackpackSlotUI
        public Button closeButton;

        private readonly List<GameObject> spawned = new List<GameObject>();

        void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(() => MapWindowManager.Close(gameObject));
        }

        void OnEnable()
        {
            InventorySystem.OnInventoryChanged += Refresh;
            VigorSystem.OnVigorChanged += Refresh;
            Refresh();
            StartCoroutine(ReativarProximoFrame());
        }

        System.Collections.IEnumerator ReativarProximoFrame()
        {
            yield return null;
            if (itemsContainer != null) itemsContainer.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            InventorySystem.OnInventoryChanged -= Refresh;
            VigorSystem.OnVigorChanged -= Refresh;
            MapWindowManager.Close(gameObject);
        }

        public void Refresh()
        {
            if (itemsContainer == null || slotPrefab == null)
            {
                Debug.LogError("[Backpack] itemsContainer ou slotPrefab não atribuídos.", this);
                return;
            }

            // Garante que o container e seus pais até o painel estejam ativos
            Transform t = itemsContainer;
            while (t != null && t != transform)
            {
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                t = t.parent;
            }

            foreach (var go in spawned)
                if (go != null) Destroy(go);
            spawned.Clear();

            foreach (var item in allItems)
            {
                if (item == null) continue;

                int count = InventorySystem.GetCount(item.itemId);
                if (count <= 0) continue;

                var obj = Instantiate(slotPrefab, itemsContainer, false);
                obj.transform.localScale = Vector3.one;
                var slot = obj.GetComponent<BackpackSlotUI>();
                if (slot != null) slot.Setup(item, count, allItems);
                spawned.Add(obj);
            }
        }
    }
}