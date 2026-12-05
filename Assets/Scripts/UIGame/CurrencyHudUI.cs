using UnityEngine;
using TMPro;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.UI
{
    public class CurrencyHudUI : MonoBehaviour
    {
        public TextMeshProUGUI goldText;
        public TextMeshProUGUI crystalsText;

        public SOPlayerWallet playerWallet;

        void OnEnable()
        {
            playerWallet.OnGoldChanged += HandleGoldChanged;
            playerWallet.OnCrystalsChanged += HandleCrystalsChanged;

            // Atualiza imediatamente com o valor atual ao habilitar a cena
            HandleGoldChanged(playerWallet.Gold);
            HandleCrystalsChanged(playerWallet.Crystals);
        }

        void OnDisable()
        {
            playerWallet.OnGoldChanged -= HandleGoldChanged;
            playerWallet.OnCrystalsChanged -= HandleCrystalsChanged;
        }

        private void HandleGoldChanged(int value)
        {
            if (goldText != null) goldText.text = value.ToString();
        }

        private void HandleCrystalsChanged(int value)
        {
            if (crystalsText != null) crystalsText.text = value.ToString();
        }
    }
}