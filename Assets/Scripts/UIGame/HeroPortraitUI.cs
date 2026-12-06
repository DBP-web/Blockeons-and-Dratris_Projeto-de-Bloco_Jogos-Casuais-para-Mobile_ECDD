using UnityEngine;
using UnityEngine.UI;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    /// <summary>
    /// Exibe o retrato do herói escolhido na tela de seleção de personagens.
    /// Colocar no objeto Portrait_Hero (que possui o componente Image).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class HeroPortraitUI : MonoBehaviour
    {
        [SerializeField] private Image portraitImage;

        private void Awake()
        {
            if (portraitImage == null)
                portraitImage = GetComponent<Image>();
        }

        private void Start()
        {
            ApplyPortrait();
        }

        public void ApplyPortrait()
        {
            var core = GameCore.Instance;

            if (core == null || core.selectedHero == null)
            {
                Debug.LogWarning("[HeroPortrait] GameCore ou selectedHero ausente.", this);
                return;
            }

            if (core.selectedHero.portrait == null)
            {
                Debug.LogWarning($"[HeroPortrait] O herói '{core.selectedHero.heroName}' não tem sprite 'portrait' atribuído.", this);
                return;
            }

            portraitImage.sprite = core.selectedHero.portrait;
            portraitImage.preserveAspect = true;
        }
    }
}