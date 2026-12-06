using UnityEngine;
using BlockeonsDratris.Core;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.UI
{
    public class AchievementsPanelUI : MonoBehaviour
    {
        public Transform gridContainer;
        public GameObject slotPrefab;

        void OnEnable()
        {
            foreach (Transform child in gridContainer)
                Destroy(child.gameObject);

            foreach (var ach in AchievementManager.Instance.allAchievements)
            {
                var slotObj = Instantiate(slotPrefab, gridContainer);
                slotObj.GetComponent<AchievementSlotUI>().Setup(ach);
            }
        }
    }
}