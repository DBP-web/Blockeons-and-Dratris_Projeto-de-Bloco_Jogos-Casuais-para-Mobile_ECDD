using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    public class AchievementSlotUI : MonoBehaviour
    {
        public Image iconImage;
        public Image lockedOverlay; // escurece o brasão se bloqueado
        public Button clickButton;
        public GameObject claimedCheckmark;

        [Header("Popup de detalhe")]
        public GameObject detailPopup;
        public TextMeshProUGUI detailTitle;
        public TextMeshProUGUI detailDescription;

        [Header("Dependência")]
        public SOPlayerWallet playerWallet;

        private SOAchievementData data;

        public void Setup(SOAchievementData achievementData)
        {
            data = achievementData;
            iconImage.sprite = data.icon;
            Refresh();

            clickButton.onClick.RemoveAllListeners();
            clickButton.onClick.AddListener(OnClicked);
        }

        private void Refresh()
        {
            bool unlocked = AchievementManager.Instance.IsUnlocked(data.id);
            lockedOverlay.gameObject.SetActive(!unlocked);

            bool claimed = SaveSystem.Data.unlockedAchievementIds.Contains(data.id + "_claimed");
            claimedCheckmark.SetActive(claimed);
        }

        private void OnClicked()
        {
            bool unlocked = AchievementManager.Instance.IsUnlocked(data.id);

            if (!unlocked)
            {
                // Mostra popup com descrição de como desbloquear, sem recompensa
                ShowDetail();
                return;
            }

            bool claimedNow = AchievementManager.Instance.TryClaimReward(data, playerWallet);
            ShowDetail();
            Refresh();
        }

        private void ShowDetail()
        {
            detailTitle.text = data.title;
            detailDescription.text = data.description;
            detailPopup.SetActive(true);
        }
    }
}