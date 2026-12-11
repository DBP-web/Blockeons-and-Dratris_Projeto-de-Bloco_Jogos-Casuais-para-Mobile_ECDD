using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    /// <summary>
    /// HUD de vigor no mapa: "3/5" + contagem regressiva do próximo ponto.
    /// Pode ficar desabilitado (cinza) em fases de tutorial, onde o vigor não é cobrado.
    /// </summary>
    public class VigorHudUI : MonoBehaviour
    {
        [Header("UI")]
        public TextMeshProUGUI vigorText;      // "3/5"
        public TextMeshProUGUI timerText;      // "08:42" (some quando cheio)
        public Image fillImage;                // opcional: barra/ícone preenchido

        [Header("Atalho de poção/popup")]
        public Button openPopupButton;      // ícone ou botão do HUD
        public NoVigorPopupUI popup;

        [Header("Modo desabilitado (tutorial)")]
        [Tooltip("Imagens e textos que ficam cinza quando o vigor está desabilitado")]
        public Graphic[] tintTargets;
        public Color disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        [Tooltip("Texto opcional mostrado no lugar do timer quando desabilitado")]
        public string disabledTimerLabel = "";

        private Coroutine tickRoutine;
        private bool isDisabledMode = false;
        private Color[] originalColors;

        void Awake()
        {
            if (tintTargets != null)
            {
                originalColors = new Color[tintTargets.Length];
                for (int i = 0; i < tintTargets.Length; i++)
                    if (tintTargets[i] != null)
                        originalColors[i] = tintTargets[i].color;
            }
            if (openPopupButton != null && popup != null)
                openPopupButton.onClick.AddListener(() => popup.Open());
        }

        void OnEnable()
        {
            VigorSystem.OnVigorChanged += Refresh;
            Refresh();
            tickRoutine = StartCoroutine(TickEverySecond());
        }

        void OnDisable()
        {
            VigorSystem.OnVigorChanged -= Refresh;
            if (tickRoutine != null) StopCoroutine(tickRoutine);
        }

        private IEnumerator TickEverySecond()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                Refresh();
                yield return wait;
            }
        }

        /// <summary>
        /// Liga/desliga o modo cinza. Chamado pelo StageMapUI ao trocar de fase.
        /// </summary>
        public void SetDisabledMode(bool disabled)
        {
            isDisabledMode = disabled;

            if (tintTargets != null && originalColors != null)
            {
                for (int i = 0; i < tintTargets.Length; i++)
                {
                    if (tintTargets[i] == null) continue;

                    if (disabled)
                    {
                        // Mantém o alpha original, troca só o RGB
                        Color c = disabledColor;
                        c.a = originalColors[i].a;
                        tintTargets[i].color = c;
                    }
                    else
                    {
                        tintTargets[i].color = originalColors[i];
                    }
                }
            }

            Refresh();
        }

        public void Refresh()
        {
            int current = VigorSystem.Current;
            int max = VigorSystem.MaxVigor;

            if (vigorText != null)
                vigorText.text = $"{current}/{max}";

            if (fillImage != null)
                fillImage.fillAmount = (float)current / max;

            if (timerText != null)
            {
                if (isDisabledMode)
                {
                    bool hasLabel = !string.IsNullOrEmpty(disabledTimerLabel);
                    timerText.gameObject.SetActive(hasLabel);
                    if (hasLabel) timerText.text = disabledTimerLabel;
                    return;
                }

                bool full = current >= max;
                timerText.gameObject.SetActive(!full);

                if (!full)
                {
                    int s = VigorSystem.SecondsToNextPoint;
                    timerText.text = $"{s / 60:00}:{s % 60:00}";
                }
            }
        }
    }
}