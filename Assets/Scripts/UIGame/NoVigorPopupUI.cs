using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    /// <summary>
    /// Popup de "sem vigor": usar poção, assistir vídeo recompensado ou fechar.
    /// </summary>
    public class NoVigorPopupUI : MonoBehaviour
    {
        [Header("UI")]
        public GameObject popupRoot;
        public Button usePotionButton;
        public TextMeshProUGUI potionCountText;   // "x2"
        public Button watchAdButton;
        public Button closeButton;
        public TextMeshProUGUI timerText;         // tempo até o próximo ponto

        [Header("Anúncio recompensado")]
        [Tooltip("Placement configurado no painel LevelPlay (deixe vazio para usar o padrão)")]
        public string rewardedPlacement = "";
        [Tooltip("Pontos de vigor dados pelo anúncio")]
        public int vigorPerAd = 1;

        void Awake()
        {
            if (usePotionButton != null) usePotionButton.onClick.AddListener(OnUsePotion);
            if (watchAdButton != null) watchAdButton.onClick.AddListener(OnWatchAd);
            if (closeButton != null) closeButton.onClick.AddListener(Close);

            if (popupRoot != null) popupRoot.SetActive(false);
        }

        void OnEnable()
        {
            VigorSystem.OnVigorChanged += OnVigorChanged;
            InventorySystem.OnInventoryChanged += RefreshPopup;
        }

        void OnDisable()
        {
            VigorSystem.OnVigorChanged -= OnVigorChanged;
            InventorySystem.OnInventoryChanged -= RefreshPopup;
        }

        void Update()
        {
            if (popupRoot == null || !popupRoot.activeSelf) return;

            if (timerText != null)
            {
                int s = VigorSystem.SecondsToNextPoint;
                timerText.text = $"{s / 60:00}:{s % 60:00}";
            }

            // O anúncio pode ficar pronto depois que o popup abriu
            if (watchAdButton != null)
                watchAdButton.interactable = IsAdReady();
        }

        /// <summary>Abre o popup. Retorna false se outra janela do mapa estiver aberta.</summary>
        public bool Open()
        {
            if (popupRoot == null) return false;
            if (!MapWindowManager.TryOpen(popupRoot)) return false;

            RefreshPopup();
            return true;
        }

        public void Close()
        {
            if (popupRoot != null) MapWindowManager.Close(popupRoot);
        }

        public bool IsOpen => popupRoot != null && popupRoot.activeSelf;

        private bool IsAdReady()
        {
            return AdsManager.Instance != null && AdsManager.Instance.RecompensadoPronto;
        }

        private void OnVigorChanged()
        {
            // Se o vigor voltou enquanto o popup estava aberto, fecha sozinho
            if (IsOpen && VigorSystem.HasVigor)
                Close();
        }

        private void RefreshPopup()
        {
            if (!IsOpen) return;

            int potions = InventorySystem.GetCount(InventorySystem.VigorPotionId);

            if (usePotionButton != null) usePotionButton.interactable = potions > 0;
            if (potionCountText != null) potionCountText.text = $"x{potions}";
            if (watchAdButton != null) watchAdButton.interactable = IsAdReady();
        }

        private void OnUsePotion()
        {
            if (InventorySystem.TryUseVigorPotion())
                Close();
        }

        private void OnWatchAd()
        {
            if (!IsAdReady())
            {
                Debug.Log("[NoVigorPopup] Anúncio recompensado ainda não está pronto.");
                return;
            }

            string placement = string.IsNullOrEmpty(rewardedPlacement) ? null : rewardedPlacement;

            // O callback só dispara quando o jogador realmente ganha o prêmio
            AdsManager.Instance.MostrarRecompensado(_ =>
            {
                VigorSystem.TryAdd(Mathf.Max(1, vigorPerAd));
                RefreshPopup();
            }, placement);
        }
    }
}