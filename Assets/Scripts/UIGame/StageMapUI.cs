using UnityEngine;
using System.Collections;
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
        public GameObject characterMarker; // o ícone do personagem "em cima" do marco atual

        [Header("Estrelas")]
        public GameObject starsRoot;       // o objeto "Stars" do nó
        public MapStarSlot[] stars = new MapStarSlot[3];
    }

    public class StageMapUI : MonoBehaviour
    {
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

        [Header("Dependências")]
        public SOHeroData selectedHero; // vindo da tela de seleção de personagem
        public MapDragController mapDragController;

        [Header("Cena de Batalha")]
        public string battleSceneName = "Battle_Scene";

        private int selectedStageIndex = -1;

        void Awake()
        {
            missionButton.onClick.AddListener(OnMissionButtonClicked);
            combatButton.onClick.AddListener(OnCombatClicked);
            backpackButton.onClick.AddListener(() => backpackPanel.SetActive(true));
            shopButton.onClick.AddListener(() => shopPanel.SetActive(true));

            combatButton.interactable = false;

            if (missionAlert != null)
                missionAlert.SetActive(false);
        }

        void Start()
        {
            selectedHero = GameCore.Instance.selectedHero;

            int unlockedIndex = SaveSystem.Data.highestUnlockedStageIndex;

            for (int i = 0; i < stageNodes.Length; i++)
            {
                var node = stageNodes[i];
                bool unlocked = node.stageData.stageIndex <= unlockedIndex;

                node.lockedIcon.SetActive(!unlocked);
                node.nodeButton.interactable = unlocked;

                node.characterMarker.SetActive(false);

                RefreshNodeStars(node, unlocked);

                int capturedIndex = i;
                node.nodeButton.onClick.RemoveAllListeners();
                node.nodeButton.onClick.AddListener(() => OnStageNodeClicked(capturedIndex));
            }

            // Seleciona automaticamente o primeiro estágio desbloqueado mais avançado
            SelectStage(FindHighestUnlockedNodeIndex());
            StartCoroutine(CenterMapOnInitialStage());
        }

        private void RefreshNodeStars(StageNodeUI node, bool unlocked)
        {
            if (node.starsRoot == null) return;

            string heroName = selectedHero != null ? selectedHero.heroName : "";
            int earned = unlocked
                ? SaveSystem.GetStars(heroName, node.stageData.stageIndex)
                : 0;

            node.starsRoot.SetActive(unlocked);

            if (node.stars == null) return;

            for (int s = 0; s < node.stars.Length; s++)
            {
                var slot = node.stars[s];
                if (slot == null || slot.starShow == null) continue;
                slot.starShow.SetActive(s < earned);
            }
        }

        private int FindHighestUnlockedNodeIndex()
        {
            int best = 0;
            int bestStageIndex = -1;

            for (int i = 0; i < stageNodes.Length; i++)
            {
                if (stageNodes[i].nodeButton.interactable && stageNodes[i].stageData.stageIndex > bestStageIndex)
                {
                    bestStageIndex = stageNodes[i].stageData.stageIndex;
                    best = i;
                }
            }

            return best;
        }

        private void OnStageNodeClicked(int nodeIndex)
        {
            if (!stageNodes[nodeIndex].nodeButton.interactable) return;
            SelectStage(nodeIndex);
        }

        private void SelectStage(int nodeIndex)
        {
            selectedStageIndex = nodeIndex;

            // Move o marcador do personagem para o nó selecionado
            foreach (var node in stageNodes)
                node.characterMarker.SetActive(false);

            stageNodes[nodeIndex].characterMarker.SetActive(true);

            // Atualiza o botão de missão com a descrição da fase em questão
            var stage = stageNodes[nodeIndex].stageData;
            missionDescriptionText.text = stage.missionDescription;

            // Trocar de fase fecha o painel para não mostrar descrição de outra fase
            if (missionPanel != null)
                missionPanel.SetActive(false);

            combatButton.interactable = true;

            RefreshMissionAlert();
        }

        // ---------- Missão / indicador ----------

        private void OnMissionButtonClicked()
        {
            bool willOpen = !missionPanel.activeSelf;
            missionPanel.SetActive(willOpen);

            // Só marca como lida ao ABRIR, e apenas se o jogador está na fase mais nova
            if (willOpen && IsOnNewestStage())
            {
                string heroName = selectedHero != null ? selectedHero.heroName : "";
                int stageIndex = stageNodes[selectedStageIndex].stageData.stageIndex;

                if (!SaveSystem.IsMissionRead(heroName, stageIndex))
                    SaveSystem.MarkMissionRead(heroName, stageIndex);
            }

            RefreshMissionAlert();
        }

        // O jogador está na fase mais avançada desbloqueada?
        private bool IsOnNewestStage()
        {
            if (selectedStageIndex < 0) return false;
            return selectedStageIndex == FindHighestUnlockedNodeIndex();
        }

        // O alerta depende da fase mais nova, não da selecionada:
        // voltar para uma fase anterior NÃO remove o alerta da fase nova.
        private void RefreshMissionAlert()
        {
            if (missionAlert == null) return;

            string heroName = selectedHero != null ? selectedHero.heroName : "";
            int newestNode = FindHighestUnlockedNodeIndex();
            int newestStageIndex = stageNodes[newestNode].stageData.stageIndex;

            bool unread = !SaveSystem.IsMissionRead(heroName, newestStageIndex);
            missionAlert.SetActive(unread);
        }

        private void OnCombatClicked()
        {
            if (selectedStageIndex < 0) return;

            var stage = stageNodes[selectedStageIndex].stageData;
            GameCore.Instance.SetSelection(selectedHero, stage.enemyData, stage.stageIndex, stage);

            PlayerPrefs.SetString("CurrentStageObjective", stage.missionDescription);
            PlayerPrefs.Save();

            SceneManager.LoadScene(battleSceneName);
        }

        private IEnumerator CenterMapOnInitialStage()
        {
            // Espera o Canvas posicionar os elementos antes de calcular o centro.
            yield return null;
            Canvas.ForceUpdateCanvases();

            if (mapDragController == null)
                mapDragController = FindAnyObjectByType<MapDragController>();

            if (mapDragController == null || selectedStageIndex < 0)
            {
                Debug.LogWarning("[StageMapUI] MapDragController ou fase selecionada não encontrado.", this);
                yield break;
            }

            var selectedNode = stageNodes[selectedStageIndex];

            RectTransform target = null;

            if (selectedNode.characterMarker != null)
                target = selectedNode.characterMarker.GetComponent<RectTransform>();

            if (target == null && selectedNode.nodeButton != null)
                target = selectedNode.nodeButton.GetComponent<RectTransform>();

            mapDragController.CenterOnTarget(target);
        }

    }
}