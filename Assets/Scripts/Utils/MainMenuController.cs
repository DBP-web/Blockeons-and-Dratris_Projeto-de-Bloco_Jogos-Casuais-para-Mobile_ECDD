using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace BlockeonsDratris.Core
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Cena de destino ao iniciar o jogo")]
        public string characterSelectSceneName = "CharacterSelect_Scene";

        [Header("UI")]
        public TextMeshProUGUI highScoreText;
        public GameObject settingsPanel;

        [Header("Dependência")]
        public BlockeonsDratris.Data.SOPlayerWallet playerWallet;

        void Start()
        {
            var save = SaveSystem.Data;

            if (playerWallet != null)
                playerWallet.LoadFromSave();

            if (highScoreText != null)
                highScoreText.text = $"Recorde: {save.highScore}";
        }
        public void OnStartGameClicked()
        {
            SceneManager.LoadScene(characterSelectSceneName);
        }

        public void OnSettingsClicked()
        {
            settingsPanel.SetActive(true);
        }
    }
}

