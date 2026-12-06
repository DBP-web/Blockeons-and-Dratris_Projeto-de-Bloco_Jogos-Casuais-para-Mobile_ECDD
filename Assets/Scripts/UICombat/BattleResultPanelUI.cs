using BlockeonsDratris.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlockeonsDratris.UI
{
    [System.Serializable]
    public class StarSlot
    {
        public GameObject starOff;
        public GameObject starOn;
    }

    public class BattleResultPanelUI : MonoBehaviour
    {
        [Header("Painéis")]
        public GameObject victoryPanel;
        public GameObject defeatPanel;

        [Header("Textos de Recompensa (Vitória)")]
        public TextMeshProUGUI goldGainedText;
        public TextMeshProUGUI crystalsGainedText;

        [Header("Estrelas (Vitória)")]
        [Tooltip("Star_01, Star_02, Star_03 (cada uma com seu OFF e ON)")]
        public StarSlot[] stars;

        [Header("Tutorial não concluído")]
        public GameObject tutorialFailedRoot;       // objeto do texto (desativado por padrão)
        public TextMeshProUGUI tutorialFailedText;
        [TextArea]
        public string tutorialFailedMessage =
            "You won, but didn't complete the mission. Try again to earn stars and advance!";

        [Header("High Score")]
        public TMPro.TextMeshProUGUI highScoreText; // Obs: ainda falta fazer isso no jogo, testar depois.
        public GameObject newRecordLabel;           // Obs: ainda falta fazer isso no jogo, testar depois.

        [Header("Botões")]
        public Button retryButton;
        public Button continueButton; // OBS: No jogo está Next

        [Header("Cena de destino do botão Continue")]
        public string mapSceneName = "Map_Scene"; // Aqui ele retorna para o mapa após as batalhas.

        [Header("Dependências")]
        public GameCore gameCore; // precisa disso para garantir a contagem do index das fases e pra reiniciar a batalha
        [Tooltip("Se vazio, é procurado automaticamente na cena (fica no BattleManager).")]
        public StageRewardHandler stageRewardHandler;

        // Quando true, o botão Continue age como Retry (tutorial vencido sem objetivo)
        private bool continueActsAsRetry = false;

        void Awake()
        {
            HideAll();

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryClicked);
            }
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (stageRewardHandler == null)
                stageRewardHandler = FindAnyObjectByType<StageRewardHandler>();
        }

        void OnEnable()
        {
            if (stageRewardHandler != null)
                stageRewardHandler.OnStageResult += ShowStars;
        }

        void OnDisable()
        {
            if (stageRewardHandler != null)
                stageRewardHandler.OnStageResult -= ShowStars;
        }

        // Recebe os ganhos e exibe na UI
        public void ShowVictory(int goldGained, int crystalsGained)
        {
            HideAll();

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }

            if (goldGainedText != null)
            {
                goldGainedText.text = $"+{goldGained}";
            }
            if (crystalsGainedText != null)
            {
                crystalsGainedText.text = $"+{crystalsGained}";
            }

            // Se o StageRewardHandler já disparou o evento antes deste método,
            // reaplica o último resultado para não perder as estrelas.
            if (stageRewardHandler != null && stageRewardHandler.LastResult.victory)
                ShowStars(stageRewardHandler.LastResult);

            // Comparação com o recorde salvo (OBS: falta fazer essa parte no jogo, testar depois,
            // mas o jogo nao tem pontos, ver depois se é necessario ou não).

            /* int previousHighScore = BlockeonsDratris.Core.SaveSystem.Data.highScore;
            bool isNewRecord = goldGained > previousHighScore;
 
            if (highScoreText != null)
            {
                highScoreText.text = $"Recorde: {Mathf.Max(previousHighScore, goldGained)}";
            }
            if (newRecordLabel != null)
            {
                newRecordLabel.SetActive(isNewRecord);
            }
            */
        }

        public void ShowDefeat() // mostra so o painel de derrota mesmo e o botão pra tentar novamente "retry".
        {
            HideAll();
            continueActsAsRetry = false;

            if (defeatPanel != null)
            {
                defeatPanel.SetActive(true);
            }
        }

        /// <summary>Preenche as estrelas e a mensagem de tutorial. Chamado pelo OnStageResult.</summary>
        public void ShowStars(StageResult result)
        {
            if (!result.victory) return; // derrota não mostra estrelas

            for (int i = 0; i < stars.Length; i++)
            {
                bool on = i < result.stars;

                if (stars[i].starOn != null) stars[i].starOn.SetActive(on);
                if (stars[i].starOff != null) stars[i].starOff.SetActive(!on);
            }

            continueActsAsRetry = result.tutorialFailed;

            if (tutorialFailedRoot != null)
                tutorialFailedRoot.SetActive(result.tutorialFailed);

            if (tutorialFailedText != null && result.tutorialFailed)
                tutorialFailedText.text = tutorialFailedMessage;
        }

        private void HideAll() // serve pra desativar os dois paineis do resultado da batalha (vitoria ou derrota)
        {
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(false);
            }
            if (defeatPanel != null)
            {
                defeatPanel.SetActive(false);
            }
            if (tutorialFailedRoot != null)
            {
                tutorialFailedRoot.SetActive(false);
            }
        }


        //---------------------------------------- ADS --------------------------------------

        // Os ADS poderiam entrar aqui, pois sao os metodos dos botoes de tentar novamente,
        // quando perde a partida (Retry) ou quando ganha a partida vai para a proxima Next (Continue).

        private void OnRetryClicked()
        {

            var core = gameCore != null ? gameCore : GameCore.Instance;

            if (core == null)
            {
                Debug.LogError("[Retry] Nenhum GameCore encontrado.", this);
                return;
            }

            void Reiniciar()
            {
                Debug.Log("[Retry] Chamando RestartBattle.", core);
                core.RestartBattle();
            }

            HideAll();

            var ads = AdsManager.Instance;
            if (ads == null)
            {
                Reiniciar();
                return;
            }

            ads.MostrarIntersticial(Reiniciar);

        }

        private void OnContinueClicked()
        {
            // Tutorial vencido sem cumprir o objetivo: em vez de voltar ao mapa, reinicia
            // a batalha (passa pelo mesmo fluxo de ads do Retry).
            if (continueActsAsRetry)
            {
                OnRetryClicked();
                return;
            }

            // Depois que clica no botão, poderia ter algo que levasse
            // para a tela do ADS. Se o jogador nao quiser ver o video, segue a linha de comando abaixo (volta pro mapa), mas se o jogador quiser
            // ver o video ele pode ser direcionado pra onde vai ter o video e depois ganhar uma recompensa. 

            // OBS: pra game play não ficar com muitas interrupções de anuncio, isso poderia ocorrer a cada 3 batalhas (com ou sem derrota).
            // Recompena: pode ser cristais, pois saom mais dificeis de conseguir no jogo. 
            AdsManager.Instance.MostrarIntersticial(() =>
            {
                SceneManager.LoadScene(mapSceneName);
            });

        }
    }
}