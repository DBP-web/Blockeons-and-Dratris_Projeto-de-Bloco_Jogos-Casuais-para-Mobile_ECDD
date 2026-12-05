using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.SceneManagement;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    [System.Serializable]
    public class CharacterSelectEntry
    {
        public SOHeroData heroData;
        public RectTransform portraitObject;
        public RectTransform infoCard;
        public Button loreButton;

        [Header("Texto de Lore")]
        [TextArea] public string loreDescription;
    }

    public class CharacterSelectUI : MonoBehaviour
    {
        [Header("Personagens (ordem: Guerreiro, Mago, Arqueiro)")]
        public CharacterSelectEntry[] characters;

        [Header("Container dos retratos")]
        public RectTransform portraitRow;

        [Header("Moldura de Seleção")]
        public RectTransform selectionFrame;
        public float frameMoveDuration = 0.25f;

        [Header("Navegação entre personagens")]
        public Button leftArrowButton;
        public Button rightArrowButton;
        public Button confirmButton;

        [Header("Flip da Janela de Info")]
        public float flipDuration = 0.35f;

        [Header("Popup de Lore")]
        public GameObject lorePopup;
        public TextMeshProUGUI loreTitle;
        public TextMeshProUGUI loreText;
        public Button closeLoreButton;

        [Header("Dependências")]
        public SOEnemyData firstStageEnemy;

        [Header("Cena de destino ao confirmar")]
        public string nextSceneName = "Map_Scene";

        private int currentIndex = 0;
        private bool isTransitioning = false;

        private void Awake()
        {
            leftArrowButton.onClick.AddListener(() => ChangeSelection(-1));
            rightArrowButton.onClick.AddListener(() => ChangeSelection(1));
            confirmButton.onClick.AddListener(OnConfirmClicked);
            closeLoreButton.onClick.AddListener(() => lorePopup.SetActive(false));

            for (int i = 0; i < characters.Length; i++)
            {
                int characterIndex = i;

                if (characters[i].loreButton != null)
                {
                    characters[i].loreButton.onClick.AddListener(
                        () => OpenLorePopup(characterIndex)
                    );
                }
            }

            lorePopup.SetActive(false);
        }

        private IEnumerator Start()
        {
            // Restaura a última seleção salva, se existir.
            string lastHeroId = SaveSystem.Data.lastSelectedHeroId;

            if (!string.IsNullOrEmpty(lastHeroId))
            {
                int savedIndex = System.Array.FindIndex(
                    characters,
                    character => character.heroData.heroName == lastHeroId
                );

                if (savedIndex >= 0)
                    currentIndex = savedIndex;
            }

            for (int i = 0; i < characters.Length; i++)
            {
                characters[i].infoCard.gameObject.SetActive(i == currentIndex);
            }

            // Aguarda o layout terminar de posicionar os retratos.
            yield return new WaitForEndOfFrame();

            Canvas.ForceUpdateCanvases();

            if (portraitRow != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(portraitRow);

            Canvas.ForceUpdateCanvases();

            SnapFrameToCurrent();
        }

        private void ChangeSelection(int direction)
        {
            if (isTransitioning)
                return;

            int newIndex = currentIndex + direction;

            if (newIndex < 0 || newIndex >= characters.Length)
                return;

            isTransitioning = true;

            PlayCardFlip(
                characters[currentIndex].infoCard,
                characters[newIndex].infoCard
            );

            currentIndex = newIndex;
            MoveFrameToCurrent();
        }

        private void MoveFrameToCurrent()
        {
            Vector3 targetPosition = characters[currentIndex].portraitObject.position;

            selectionFrame.DOMove(targetPosition, frameMoveDuration)
                .SetEase(Ease.OutQuad)
                .OnComplete(() => isTransitioning = false);
        }

        private void SnapFrameToCurrent()
        {
            selectionFrame.position = characters[currentIndex].portraitObject.position;
        }

        private void PlayCardFlip(RectTransform oldCard, RectTransform newCard)
        {
            Sequence sequence = DOTween.Sequence();

            sequence.Append(
                oldCard.DOScaleX(0f, flipDuration * 0.5f)
                    .SetEase(Ease.InQuad)
            );

            sequence.AppendCallback(() =>
            {
                oldCard.gameObject.SetActive(false);
                newCard.gameObject.SetActive(true);

                newCard.localScale = new Vector3(
                    0f,
                    newCard.localScale.y,
                    newCard.localScale.z
                );
            });

            sequence.Append(
                newCard.DOScaleX(1f, flipDuration * 0.5f)
                    .SetEase(Ease.OutQuad)
            );
        }

        private void OpenLorePopup(int characterIndex)
        {
            CharacterSelectEntry entry = characters[characterIndex];

            loreTitle.text = entry.heroData.heroName;
            loreText.text = entry.loreDescription;

            lorePopup.SetActive(true);
        }

        private void OnConfirmClicked()
        {
            var chosenHero = characters[currentIndex].heroData;

            SaveSystem.Data.lastSelectedHeroId = chosenHero.heroName;
            SaveSystem.Save();

            GameCore.Instance.SetSelection(chosenHero, firstStageEnemy);

            SceneManager.LoadScene(nextSceneName);
        }
    }
}