using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using BlockeonsDratris.Audio;
using BlockeonsDratris.Core;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.UI
{
    public class SettingsPanelUI : MonoBehaviour
    {
        public enum PanelMode { Title, Map, Battle }

        [Header("Modo")]
        public PanelMode mode = PanelMode.Title;

        [Header("Painel e botão de abrir (Map/Battle)")]
        public GameObject settingsPanel;
        [Tooltip("Engrenagem que abre o painel. Deixe vazio no Title (ele abre via MainMenuController).")]
        public Button openButton;

        [Header("Toggles (todos os modos)")]
        public Button musicToggleButton;
        public TextMeshProUGUI musicButtonLabel;
        public Button sfxToggleButton;
        public TextMeshProUGUI sfxButtonLabel;

        [Header("Fechar / Continue")]
        [Tooltip("Title: botão Close. Map/Battle: botão Continue.")]
        public Button closeButton;

        [Header("Somente Title")]
        public Button creditsButton;
        public Button achievementsButton;
        public GameObject creditsPanel;
        public GameObject achievementsPanel;

        [Header("Map = Main Menu | Battle = Exit Battle")]
        public Button exitButton;
        public TextMeshProUGUI exitButtonLabel;
        public string mainMenuSceneName = "Tittle_Screen";
        public string mapSceneName = "Map_Scene";

        [Header("Somente Battle: missão")]
        public GameObject missionRoot;               // título "MISSION" + caixa
        public TextMeshProUGUI missionText;

        [Header("Somente Title: apagar save")]
        public Button resetSaveButton;
        public GameObject resetSaveConfirmationPanel;
        public Button confirmResetSaveButton;
        public Button cancelResetSaveButton;
        public SOPlayerWallet playerWallet;

        void Awake()
        {
            if (musicToggleButton != null) { musicToggleButton.onClick.RemoveListener(ToggleMusic); musicToggleButton.onClick.AddListener(ToggleMusic); }
            if (sfxToggleButton != null) { sfxToggleButton.onClick.RemoveListener(ToggleSfx); sfxToggleButton.onClick.AddListener(ToggleSfx); }
            if (openButton != null) { openButton.onClick.RemoveListener(Open); openButton.onClick.AddListener(Open); }
            if (closeButton != null) { closeButton.onClick.RemoveListener(Close); closeButton.onClick.AddListener(Close); }
            if (exitButton != null) { exitButton.onClick.RemoveListener(OnExitPressed); exitButton.onClick.AddListener(OnExitPressed); }
            if (resetSaveButton != null) resetSaveButton.onClick.AddListener(OpenResetSaveConfirmation);
            if (confirmResetSaveButton != null) confirmResetSaveButton.onClick.AddListener(ResetSave);
            if (cancelResetSaveButton != null) cancelResetSaveButton.onClick.AddListener(CloseResetSaveConfirmation);
            if (resetSaveConfirmationPanel != null) resetSaveConfirmationPanel.SetActive(false);
            
            if (mode == PanelMode.Title)
            {
                if (creditsButton != null)
                    creditsButton.onClick.AddListener(() => OpenSubPanel(creditsPanel));
                if (achievementsButton != null)
                    achievementsButton.onClick.AddListener(() => OpenSubPanel(achievementsPanel));
            }

            ApplyModeLayout();

            if (mode != PanelMode.Title && settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        void OnEnable()
        {
            RefreshLabels();
        }

        void OnDestroy()
        {
            // Evita ficar pausado ao trocar de cena com o painel aberto
            if (mode == PanelMode.Battle) GamePause.Set(false);
        }

        private void ApplyModeLayout()
        {
            bool isTitle = mode == PanelMode.Title;
            bool isBattle = mode == PanelMode.Battle;

            if (creditsButton != null) creditsButton.gameObject.SetActive(isTitle);
            if (achievementsButton != null) achievementsButton.gameObject.SetActive(isTitle);

            if (exitButton != null) exitButton.gameObject.SetActive(!isTitle);
            if (exitButtonLabel != null)
                exitButtonLabel.text = isBattle ? "EXIT BATTLE" : "MAIN MENU";

            if (missionRoot != null) missionRoot.SetActive(isBattle);

            if (resetSaveButton != null) resetSaveButton.gameObject.SetActive(isTitle);
        }

        // ---------- Abrir / fechar ----------

        public void Open()
        {
            if (settingsPanel == null) return;

            if (mode == PanelMode.Map)
            {
                // Se outra janela do mapa estiver aberta, ignora o clique
                if (!MapWindowManager.TryOpen(settingsPanel)) return;
                RefreshLabels();
                return;
            }

            if (mode == PanelMode.Battle)
            {
                RefreshMission();
                GamePause.Set(true);
            }

            RefreshLabels();
            settingsPanel.SetActive(true);
        }

        public void Close()
        {
            if (settingsPanel == null) return;

            if (mode == PanelMode.Map)
                MapWindowManager.Close(settingsPanel);
            else
                settingsPanel.SetActive(false);

            if (mode == PanelMode.Battle) GamePause.Set(false);
        }

        // ---------- Áudio (mesma lógica de antes) ----------

        private void ToggleMusic()
        {
            if (AudioManager.Instance == null) { Debug.LogWarning("[Settings] AudioManager não encontrado. Comece pela Tittle_Screen."); return; }
            AudioManager.Instance.SetMusicEnabled(!AudioManager.Instance.MusicEnabled);
            RefreshLabels();
        }

        private void ToggleSfx()
        {
            if (AudioManager.Instance == null) { Debug.LogWarning("[Settings] AudioManager não encontrado. Comece pela Tittle_Screen."); return; }
            AudioManager.Instance.SetSfxEnabled(!AudioManager.Instance.SfxEnabled);
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (AudioManager.Instance == null) return;

            if (musicButtonLabel != null)
                musicButtonLabel.text = AudioManager.Instance.MusicEnabled ? "MUSIC: ON" : "MUSIC: OFF";
            if (sfxButtonLabel != null)
                sfxButtonLabel.text = AudioManager.Instance.SfxEnabled ? "SOUND: ON" : "SOUND: OFF";
        }

        // ---------- Missão (Battle) ----------

        private void RefreshMission()
        {
            if (missionText == null) return;
            // Mesma fonte usada pelo BattleUIController
            missionText.text = PlayerPrefs.GetString("CurrentStageObjective", "");
        }

        // ---------- Saída ----------

        private void OnExitPressed()
        {
            if (mode == PanelMode.Battle)
            {
                GamePause.Set(false);
                // Desistir = apenas voltar ao mapa, sem recompensa nem progresso
                SceneManager.LoadScene(mapSceneName);
            }
            else if (mode == PanelMode.Map)
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
        }

        // ---------- Title ----------

        private void OpenSubPanel(GameObject panel)
        {
            settingsPanel.SetActive(false);
            panel.SetActive(true);
        }

        // ------------ ERASE SAVE -----------------

        private void OpenResetSaveConfirmation()
        {
            if (resetSaveConfirmationPanel != null)
                resetSaveConfirmationPanel.SetActive(true);
        }

        private void CloseResetSaveConfirmation()
        {
            if (resetSaveConfirmationPanel != null)
                resetSaveConfirmationPanel.SetActive(false);
        }

        private void ResetSave()
        {
            SaveSystem.ResetAll();

            // Atualiza o saldo que fica carregado no ScriptableObject.
            if (playerWallet != null)
                playerWallet.LoadFromSave();

            // Restaura as opções de áudio para os valores padrão do save novo.
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicEnabled(true);
                AudioManager.Instance.SetSfxEnabled(true);
            }

            RefreshLabels();
            CloseResetSaveConfirmation();

            Debug.Log("[Settings] Save apagado e progresso reiniciado.");
        }

    }
}