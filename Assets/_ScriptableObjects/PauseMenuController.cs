using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace BlockeonsDratris.UI
{
    // Controla o menu de pausa, o retorno ao menu principal
    // e a opção de silenciar ou reativar o áudio do jogo.
    public class PauseMenuController : MonoBehaviour
    {
        [Header("Interface")]

        // Referência ao painel que contém as opções de pausa.
        [SerializeField] private GameObject pausePanel;

        // Referência ao botão usado para silenciar e reativar o som.
        [SerializeField] private GameObject muteButton;

        [Header("Cena do menu principal")]

        // Nome da cena que será carregada ao sair da partida.
        [SerializeField] private string mainMenuSceneName = "Tittle_Screen";

        // Guarda se o áudio está silenciado.
        private bool isMuted;

        // Referência ao componente de texto dentro do botão de áudio.
        private TMP_Text muteButtonLabel;

        // Chave usada para armazenar a preferência de áudio do jogador.
        private const string MutePreferenceKey = "BlockeonsDratris_Muted";

        // Executado quando o objeto com este script é inicializado.
        private void Awake()
        {
            // Garante que o jogo comece com o tempo normal,
            // mesmo que outra cena tenha sido carregada enquanto pausada.
            Time.timeScale = 1f;

            // Recupera a preferência de áudio salva anteriormente.
            // O valor 0 significa som ativado por padrão.
            isMuted = PlayerPrefs.GetInt(MutePreferenceKey, 0) == 1;

            // Procura o componente de texto dentro do botão de áudio,
            // incluindo objetos filhos que estejam desativados.
            if (muteButton != null)
            {
                muteButtonLabel =
                    muteButton.GetComponentInChildren<TMP_Text>(true);
            }

            // Aplica o estado de áudio recuperado do armazenamento.
            ApplyMute();

            // Atualiza o texto do botão conforme o estado do áudio.
            UpdateMuteButtonLabel();

            // Esconde o painel de pausa ao iniciar a cena.
            if (pausePanel != null)
                pausePanel.SetActive(false);
        }

        // Abre o menu de pausa e congela o tempo do jogo.
        public void PauseGame()
        {
            // Verifica se o painel foi associado no Inspector da Unity.
            if (pausePanel == null)
            {
                Debug.LogError("PausePanel não foi atribuído.");
                return;
            }

            // Torna o painel de pausa visível.
            pausePanel.SetActive(true);

            // Interrompe o avanço do tempo do jogo.
            // Isso pausa a maioria das ações que dependem do tempo da Unity.
            Time.timeScale = 0f;
        }

        // Fecha o menu de pausa e retoma a partida.
        public void ResumeGame()
        {
            // Restaura a velocidade normal do tempo do jogo.
            Time.timeScale = 1f;

            // Esconde o painel de pausa.
            if (pausePanel != null)
                pausePanel.SetActive(false);
        }

        // Sai da partida atual e carrega a cena do menu principal.
        public void ReturnToMainMenu()
        {
            // Restaura o tempo antes de trocar de cena.
            Time.timeScale = 1f;

            // Carrega a cena cujo nome foi definido no Inspector.
            SceneManager.LoadScene(mainMenuSceneName);
        }

        // Alterna entre os estados de áudio ativado e silenciado.
        public void ToggleMute()
        {
            // Inverte o estado atual: ligado passa para desligado,
            // e desligado passa para ligado.
            isMuted = !isMuted;

            // Salva a preferência como 1 (silenciado) ou 0 (ativado).
            PlayerPrefs.SetInt(MutePreferenceKey, isMuted ? 1 : 0);

            // Grava a preferência para que permaneça salva
            // mesmo depois que o jogo for fechado.
            PlayerPrefs.Save();

            // Aplica o novo estado do áudio.
            ApplyMute();

            // Atualiza o texto exibido no botão.
            UpdateMuteButtonLabel();
        }

        // Aplica o estado de áudio selecionado pelo jogador.
        private void ApplyMute()
        {
            // Volume global igual a 0 silencia o áudio da Unity.
            // Volume igual a 1 restaura o volume global.
            AudioListener.volume = isMuted ? 0f : 1f;
        }

        // Altera o texto do botão para indicar a próxima ação possível.
        private void UpdateMuteButtonLabel()
        {
            // Verifica se o componente de texto foi encontrado.
            if (muteButtonLabel != null)
            {
                // Se o som estiver silenciado, oferece reativá-lo.
                // Caso contrário, oferece silenciar o áudio.
                muteButtonLabel.text =
                    isMuted ? "ATIVAR SOM" : "SILENCIAR SOM";
            }
        }
    }
}