using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Combat;

namespace BlockeonsDratris.UI
{
    public class BattlePortraitsUI : MonoBehaviour
    {
        [Header("Dependência")]
        public BattleManager battleManager;

        [Header("Retratos (componentes Image da cena)")]
        public Image heroPortraitImage;
        public Image enemyPortraitImage;

        [Header("Contador de contra-ataque")]
        public TMP_Text counterText;
        public Color normalColor = Color.white;
        public Color dangerColor = Color.red; // quando falta 1 jogada

        void OnEnable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted += HandleBattleStarted;
            battleManager.OnCounterAttackCountdownChanged += HandleCountdownChanged;
        }

        void OnDisable()
        {
            if (battleManager == null) return;

            battleManager.OnBattleStarted -= HandleBattleStarted;
            battleManager.OnCounterAttackCountdownChanged -= HandleCountdownChanged;
        }

        private void HandleBattleStarted()
        {
            if (heroPortraitImage != null && battleManager.heroData != null)
            {
                heroPortraitImage.sprite = battleManager.heroData.portrait;
                heroPortraitImage.preserveAspect = true;
            }

            if (enemyPortraitImage != null && battleManager.enemyData != null)
            {
                enemyPortraitImage.sprite = battleManager.enemyData.portrait;
                enemyPortraitImage.preserveAspect = true;
            }
        }

        private void HandleCountdownChanged(int remaining, int perCounter)
        {
            if (counterText == null) return;

            counterText.text = remaining.ToString();
            counterText.color = remaining <= 1 ? dangerColor : normalColor;
        }
    }
}