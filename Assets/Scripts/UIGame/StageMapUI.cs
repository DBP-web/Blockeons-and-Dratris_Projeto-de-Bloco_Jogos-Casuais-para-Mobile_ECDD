using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using BlockeonsDratris.Data;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    [System.Serializable]
    public class MapStarSlot
    {
        public GameObject starShow;   // Stars_X_Show (o filho aceso)
    }

    [System.Serializable]
    public class StageNodeUI
    {
        public SOStageData stageData;
        public Button nodeButton;
        public GameObject lockedIcon;
        public GameObject characterMarker; // ícone do personagem "em cima" do marco atual

        [Header("Estrelas")]
        public GameObject starsRoot;       // objeto "Stars" do nó
        public MapStarSlot[] stars = new MapStarSlot[3];
    }

    public class StageMapUI : MonoBehaviour
    {
        private const string LastSelectedKey = "Map_LastSelectedStageIndex";
        private const string LastBattleKey = "Map_LastBattleStageIndex";

        [Header("Nós do Mapa (ordem sequencial)")]
        public StageNodeUI[] stageNodes;

        [Header("Painel de Missão")]
        public GameObject missionPanel;
        public TextMeshProUGUI missionDescriptionText;
        public Button missionButton;
        [Tooltip("Indicador vermelho filho do Mission_Button")]
        public GameObject missionAlert;

        [Header("Botões Globais")]
        public Button combatButton;
        public Button backpackButton;
        public Button shopButton;

        [Header("Painéis")]
        public GameObject backpackPanel;
        public GameObject shopPanel;
        public GameObject settingsPanel;   // painel de settings do mapa (opcional)
        public Button closeMissionButton;

        [Header("Vigor")]
        [Tooltip("HUD de vigor (fica cinza em fases de tutorial)")]
        public VigorHudUI vigorHud;
        [Tooltip("Popup mostrado ao tentar lutar sem vigor")]
        public NoVigorPopupUI noVigorPopup;

        [Header("Mapa (centralização)")]
        [Tooltip("Controlador de arrastar do mapa (usado para centralizar na fase)")]
        public MapDragController mapDrag;
        [Tooltip("Pino que fica sobre a fase selecionada. Deve ser filho do mapa.")]
        public RectTransform pinRect;

        [Header("Cena de Batalha")]
        public string battleSceneName = "Battle_Scene";

        private int selectedStageIndex = -1;

        // ------------------------------------------------------------
        // CICLO DE VIDA
        // ------------------------------------------------------------

        void Awake()
        {
            MapWindowManager.Reset(); // limpa estado de uma visita anterior ao mapa

            if (missionButton != null) missionButton.onClick.AddListener(OnMissionButtonClicked);
            if (closeMissionButton != null) closeMissionButton.onClick.AddListener(CloseMissionPanel);
            if (combatButton != null) combatButton.onClick.AddListener(OnCombatClicked);
            if (backpackButton != null) backpackButton.onClick.AddListener(() => MapWindowManager.TryOpen(backpackPanel));
            if (shopButton != null) shopButton.onClick.AddListener(() => MapWindowManager.TryOpen(shopPanel));

            for (int i = 0; i < stageNodes.Length; i++)
            {
                int index = i;
                if (stageNodes[i].nodeButton != null)
                    stageNodes[i].nodeButton.onClick.AddListener(() => OnNodeClicked(index));
            }

            if (missionPanel != null) missionPanel.SetActive(false);
            if (backpackPanel != null) backpackPanel.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        IEnumerator Start()
        {
            RefreshAllNodes();

            int startIndex = GetStartStageIndex();
            SelectStage(startIndex);

            // Espera o layout do Canvas terminar para centralizar com medidas corretas
            yield return null;
            Canvas.ForceUpdateCanvases();
            FocusOnSelected();
        }

        // ------------------------------------------------------------
        // ESTADO DO MAPA
        // ------------------------------------------------------------

        private SOHeroData CurrentHero
        {
            get { return GameCore.Instance != null ? GameCore.Instance.selectedHero : null; }
        }

        private string HeroName
        {
            get { return CurrentHero != null ? CurrentHero.heroName : ""; }
        }

        private int GetStars(SOStageData data)
        {
            if (data == null) return 0;
            return SaveSystem.GetStars(HeroName, data.stageIndex);
        }

        private bool IsCompleted(SOStageData data)
        {
            return GetStars(data) > 0;
        }

        private bool IsStageUnlocked(int index)
        {
            var data = stageNodes[index].stageData;
            if (data == null) return false;
            return data.stageIndex <= SaveSystem.Data.highestUnlockedStageIndex;
        }

        private void RefreshAllNodes()
        {
            int currentIndex = GetCurrentStageIndex();

            for (int i = 0; i < stageNodes.Length; i++)
            {
                var node = stageNodes[i];
                if (node.stageData == null) continue;

                bool unlocked = IsStageUnlocked(i);

                if (node.lockedIcon != null) node.lockedIcon.SetActive(!unlocked);
                if (node.nodeButton != null) node.nodeButton.interactable = unlocked;
                if (node.characterMarker != null) node.characterMarker.SetActive(i == currentIndex);

                RefreshStars(node);
            }
        }

        private void RefreshStars(StageNodeUI node)
        {
            if (node.starsRoot == null) return;

            int earned = GetStars(node.stageData);
            node.starsRoot.SetActive(earned > 0);

            for (int s = 0; s < node.stars.Length; s++)
            {
                if (node.stars[s] == null || node.stars[s].starShow == null) continue;
                node.stars[s].starShow.SetActive(s < earned);
            }
        }

        /// <summary>Primeira fase desbloqueada ainda sem estrelas; se tudo foi vencido, a última.</summary>
        private int GetCurrentStageIndex()
        {
            for (int i = 0; i < stageNodes.Length; i++)
            {
                var data = stageNodes[i].stageData;
                if (data == null) continue;
                if (!IsStageUnlocked(i)) break;
                if (!IsCompleted(data)) return i;
            }

            for (int i = stageNodes.Length - 1; i >= 0; i--)
                if (stageNodes[i].stageData != null && IsStageUnlocked(i))
                    return i;

            return 0;
        }

        /// <summary>
        /// Decide em qual fase o mapa abre:
        /// - Sem seleção salva: fase atual do progresso.
        /// - Seleção salva inválida/bloqueada: fase atual do progresso.
        /// - Se você acabou de vencer a fase em que entrou em batalha e o progresso
        ///   avançou para uma fase nova, abre na nova.
        /// - Caso contrário, abre na última fase selecionada.
        /// </summary>
        private int GetStartStageIndex()
        {
            int current = GetCurrentStageIndex();

            if (!PlayerPrefs.HasKey(LastSelectedKey))
                return current;

            int savedArrayIndex = FindArrayIndexByStageIndex(PlayerPrefs.GetInt(LastSelectedKey));
            if (savedArrayIndex < 0 || !IsStageUnlocked(savedArrayIndex))
                return current;

            var savedData = stageNodes[savedArrayIndex].stageData;
            var currentData = stageNodes[current].stageData;

            bool progressedPastSaved =
                savedData != null && currentData != null &&
                currentData.stageIndex > savedData.stageIndex &&
                IsCompleted(savedData) &&
                PlayerPrefs.GetInt(LastBattleKey, -1) == savedData.stageIndex;

            return progressedPastSaved ? current : savedArrayIndex;
        }

        private int FindArrayIndexByStageIndex(int stageIndex)
        {
            for (int i = 0; i < stageNodes.Length; i++)
            {
                var data = stageNodes[i].stageData;
                if (data != null && data.stageIndex == stageIndex) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------
        // CENTRALIZAÇÃO E PINO
        // ------------------------------------------------------------

        private RectTransform GetSelectedNodeRect()
        {
            if (selectedStageIndex < 0 || selectedStageIndex >= stageNodes.Length) return null;
            var btn = stageNodes[selectedStageIndex].nodeButton;
            return btn != null ? btn.GetComponent<RectTransform>() : null;
        }

        private void MovePinToSelected()
        {
            if (pinRect == null) return;
            var target = GetSelectedNodeRect();
            if (target == null) return;

            pinRect.position = target.position;
        }

        private void FocusOnSelected()
        {
            var target = GetSelectedNodeRect();
            if (target == null) return;

            MovePinToSelected();

            if (mapDrag != null)
            {
                mapDrag.FocusOn(target);
                // Reaplica o pino depois que o mapa se moveu
                MovePinToSelected();
            }
        }
        // ------------------------------------------------------------
        // SELEÇÃO DE FASE
        // ------------------------------------------------------------

        private void OnNodeClicked(int index)
        {
            if (MapWindowManager.IsAnyOpen) return;
            if (!IsStageUnlocked(index)) return;
            SelectStage(index);
            MovePinToSelected();
        }

        private void SelectStage(int index)
        {
            if (index < 0 || index >= stageNodes.Length) return;

            selectedStageIndex = index;
            var data = stageNodes[index].stageData;

            for (int i = 0; i < stageNodes.Length; i++)
                if (stageNodes[i].characterMarker != null)
                    stageNodes[i].characterMarker.SetActive(i == index);

            // Persiste a última fase selecionada
            if (data != null)
            {
                PlayerPrefs.SetInt(LastSelectedKey, data.stageIndex);
                PlayerPrefs.Save();
            }

            RefreshMissionAlert();
            RefreshVigorHud();
        }

        // ------------------------------------------------------------
        // MISSÃO
        // ------------------------------------------------------------

        private SOStageData SelectedStageData
        {
            get
            {
                if (selectedStageIndex < 0 || selectedStageIndex >= stageNodes.Length) return null;
                return stageNodes[selectedStageIndex].stageData;
            }
        }

        private void RefreshMissionAlert()
        {
            if (missionAlert == null) return;

            var data = SelectedStageData;
            bool show = data != null && !SaveSystem.IsMissionRead(HeroName, data.stageIndex);
            missionAlert.SetActive(show);
        }

        private void OnMissionButtonClicked()
        {
            // Se a missão já está aberta, o botão da HUD fecha
            if (missionPanel != null && missionPanel.activeSelf)
            {
                CloseMissionPanel();
                return;
            }

            var data = SelectedStageData;
            if (data == null) return;

            if (!MapWindowManager.TryOpen(missionPanel)) return;

            if (missionDescriptionText != null)
                missionDescriptionText.text = data.missionDescription;

            SaveSystem.MarkMissionRead(HeroName, data.stageIndex);
            RefreshMissionAlert();
        }

        public void CloseMissionPanel()
        {
            MapWindowManager.Close(missionPanel);
        }

        // ------------------------------------------------------------
        // VIGOR
        // ------------------------------------------------------------

        private bool IsFreeTutorial(SOStageData data)
        {
            if (data == null) return false;
            return data.IsTutorial && !IsCompleted(data);
        }

        private void RefreshVigorHud()
        {
            if (vigorHud == null) return;
            vigorHud.SetDisabledMode(IsFreeTutorial(SelectedStageData));
        }

        // ------------------------------------------------------------
        // COMBATE
        // ------------------------------------------------------------

        private void OnCombatClicked()
        {
            if (MapWindowManager.IsAnyOpen) return;

            var data = SelectedStageData;
            if (data == null) return;
            if (GameCore.Instance == null || GameCore.Instance.selectedHero == null)
            {
                Debug.LogError("[StageMapUI] GameCore ou herói selecionado ausente. Comece pela CharacterSelect_Scene.");
                return;
            }

            // Tutoriais inéditos são grátis; batalhas comuns custam 1 vigor
            if (!IsFreeTutorial(data))
            {
                if (!VigorSystem.TryConsume())
                {
                    if (noVigorPopup != null) noVigorPopup.Open();
                    return;
                }
            }

            StartBattle(data);
        }

        private void StartBattle(SOStageData data)
        {
            // Registra a fase em que entramos em batalha (usada para avançar o mapa após vitória)
            PlayerPrefs.SetInt(LastBattleKey, data.stageIndex);
            PlayerPrefs.SetInt(LastSelectedKey, data.stageIndex);

            // Objetivo exibido na Battle_Scene (lido como string pelo BattleUIController e SettingsPanelUI)
            PlayerPrefs.SetString("CurrentStageObjective", data.missionDescription);
            PlayerPrefs.Save();

            GameCore.Instance.SetSelection(
                GameCore.Instance.selectedHero,
                data.enemyData,
                data.stageIndex,
                data
            );

            SceneManager.LoadScene(battleSceneName);
        }
    }
}