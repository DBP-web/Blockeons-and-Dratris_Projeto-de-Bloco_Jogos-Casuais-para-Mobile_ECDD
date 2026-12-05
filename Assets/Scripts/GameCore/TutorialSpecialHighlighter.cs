using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.Core
{
    /// <summary>
    /// Faz o botão de especial e a barra de SP brilharem enquanto o tutorial
    /// da fase 5 (usar habilidade especial) estiver pendente.
    /// Colocar no mesmo GameObject do TutorialTracker.
    /// </summary>
    public class TutorialSpecialHighlighter : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private TutorialTracker tutorialTracker;
        [SerializeField] private Graphic specialButtonGraphic; // Image do "Special Power Button"
        [SerializeField] private Graphic spBarFillGraphic;     // Image do "Fill" do HeroEnergyBar

        [Header("Brilho")]
        [SerializeField] private Color glowColor = new Color(1f, 0.92f, 0.4f, 1f);
        [SerializeField] private float pulseDuration = 0.6f;
        [SerializeField] private float buttonScaleBoost = 1.08f;

        private Color buttonOriginalColor;
        private Color barOriginalColor;
        private Vector3 buttonOriginalScale;
        private bool originalsCached;
        private bool glowing;

        private void Awake()
        {
            if (tutorialTracker == null)
                tutorialTracker = GetComponent<TutorialTracker>();
        }

        private void OnEnable()
        {
            if (tutorialTracker == null) return;
            tutorialTracker.OnTutorialStarted += HandleTutorialStarted;
            tutorialTracker.OnObjectiveCompleted += HandleObjectiveCompleted;
        }

        private void OnDisable()
        {
            if (tutorialTracker != null)
            {
                tutorialTracker.OnTutorialStarted -= HandleTutorialStarted;
                tutorialTracker.OnObjectiveCompleted -= HandleObjectiveCompleted;
            }
            StopGlow();
        }

        private void HandleTutorialStarted()
        {
            // Garante que um brilho anterior (Retry) seja limpo antes de recomeçar.
            StopGlow();

            if (tutorialTracker.CurrentStage != null &&
                tutorialTracker.CurrentStage.tutorialObjective == TutorialObjectiveType.UseSpecialAbility)
            {
                StartGlow();
            }
        }

        private void HandleObjectiveCompleted()
        {
            StopGlow();
        }

        private void CacheOriginals()
        {
            if (originalsCached) return;

            if (specialButtonGraphic != null)
            {
                buttonOriginalColor = specialButtonGraphic.color;
                buttonOriginalScale = specialButtonGraphic.transform.localScale;
            }
            if (spBarFillGraphic != null)
                barOriginalColor = spBarFillGraphic.color;

            originalsCached = true;
        }

        private void StartGlow()
        {
            if (glowing) return;
            CacheOriginals();
            glowing = true;

            if (specialButtonGraphic != null)
            {
                specialButtonGraphic.DOColor(glowColor, pulseDuration)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
                specialButtonGraphic.transform.DOScale(buttonOriginalScale * buttonScaleBoost, pulseDuration)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }

            if (spBarFillGraphic != null)
            {
                spBarFillGraphic.DOColor(glowColor, pulseDuration)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }
        }

        public void StopGlow()
        {
            if (!glowing) return;
            glowing = false;

            if (specialButtonGraphic != null)
            {
                specialButtonGraphic.DOKill();
                specialButtonGraphic.transform.DOKill();
                specialButtonGraphic.color = buttonOriginalColor;
                specialButtonGraphic.transform.localScale = buttonOriginalScale;
            }

            if (spBarFillGraphic != null)
            {
                spBarFillGraphic.DOKill();
                spBarFillGraphic.color = barOriginalColor;
            }
        }
    }
}