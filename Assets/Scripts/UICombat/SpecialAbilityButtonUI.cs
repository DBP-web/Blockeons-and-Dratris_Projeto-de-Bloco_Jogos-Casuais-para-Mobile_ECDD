using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Combat;

namespace BlockeonsDratris.UI
{
    /// <summary>
    /// Controla o botão de habilidade especial:
    /// ícone (vem do SOHeroData), clique, cooldown em pizza (energia) e contador de turnos.
    /// Colocar no objeto "Special Power Button".
    /// </summary>
    public class SpecialAbilityButtonUI : MonoBehaviour
    {
        [Header("Dependência")]
        public BattleManager battleManager;

        [Header("Referências UI")]
        public Button button;
        public Image iconImage;                 // a Image do próprio botão
        public Image cooldownOverlay;           // Image escura, Type = Filled, Radial 360
        public TextMeshProUGUI turnsText;       // contador numérico sobre o ícone

        [Header("Aparência")]
        [Range(0f, 1f)] public float overlayAlpha = 0.65f;

        private int currentEnergy;
        private int maxEnergy;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (iconImage == null) iconImage = GetComponent<Image>();

            button.onClick.AddListener(OnClicked);

            if (cooldownOverlay != null)
            {
                cooldownOverlay.type = Image.Type.Filled;
                cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
                cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
                cooldownOverlay.fillClockwise = false;
                cooldownOverlay.raycastTarget = false; // não bloqueia o clique do botão

                Color c = cooldownOverlay.color;
                c.a = overlayAlpha;
                cooldownOverlay.color = c;
            }

            if (turnsText != null) turnsText.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted += HandleBattleStarted;
            battleManager.OnEnergyChanged += HandleEnergyChanged;
            battleManager.OnSpecialAbilityTurnsChanged += HandleTurnsChanged;
            battleManager.OnSpecialAbilityEnded += HandleAbilityEnded;
        }

        void OnDisable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted -= HandleBattleStarted;
            battleManager.OnEnergyChanged -= HandleEnergyChanged;
            battleManager.OnSpecialAbilityTurnsChanged -= HandleTurnsChanged;
            battleManager.OnSpecialAbilityEnded -= HandleAbilityEnded;
        }

        private void HandleBattleStarted()
        {
            // O herói já está definido neste ponto: aplica o ícone dele
            if (battleManager.heroData != null && battleManager.heroData.specialAbilityIcon != null)
                iconImage.sprite = battleManager.heroData.specialAbilityIcon;

            if (turnsText != null) turnsText.gameObject.SetActive(false);
            Refresh();
        }

        private void HandleEnergyChanged(int current, int max)
        {
            currentEnergy = current;
            maxEnergy = max;
            Refresh();
        }

        private void HandleTurnsChanged(int remaining, int total)
        {
            if (turnsText == null) return;

            bool active = battleManager.IsAbilityActive && remaining > 0;
            turnsText.gameObject.SetActive(active);
            if (active) turnsText.text = remaining.ToString();

            Refresh();
        }

        private void HandleAbilityEnded()
        {
            if (turnsText != null) turnsText.gameObject.SetActive(false);
            Refresh();
        }

        /// <summary>
        /// Regras de estado:
        /// - Efeito ativo: botão travado, overlay vazio, mostra turnos.
        /// - Energia insuficiente: overlay preenche proporcional ao que falta (pizza).
        /// - Energia suficiente: overlay zerado, botão clicável.
        /// </summary>
        private void Refresh()
        {
            if (battleManager == null || battleManager.heroData == null) return;

            int cost = Mathf.Max(1, battleManager.heroData.specialAbilityCost);
            bool abilityActive = battleManager.IsAbilityActive;
            bool hasEnergy = currentEnergy >= cost;

            button.interactable = hasEnergy && !abilityActive;

            if (cooldownOverlay != null)
            {
                float fill;
                if (abilityActive)
                    fill = 0f;
                else
                    fill = 1f - Mathf.Clamp01((float)currentEnergy / cost);

                cooldownOverlay.fillAmount = fill;
                cooldownOverlay.gameObject.SetActive(fill > 0f);
            }
        }

        private void OnClicked()
        {
            if (battleManager == null) return;
            battleManager.TryUseSpecialAbility();
        }
    }
}