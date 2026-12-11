using UnityEngine;
using UnityEngine.SceneManagement;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Fontes")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Trilhas")]
        [SerializeField] private AudioClip menuBGM;
        [SerializeField] private AudioClip exploreBGM;
        [SerializeField] private AudioClip battleBGM;

        [Header("UI")]
        [SerializeField] private AudioClip buttonClick;

        public bool MusicEnabled { get; private set; } = true;
        public bool SfxEnabled { get; private set; } = true;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureSources();

            // Lê o que o jogador escolheu (antes era forçado para ON a cada abertura)
            MusicEnabled = SaveSystem.Data.musicEnabled;
            SfxEnabled = SaveSystem.Data.sfxEnabled;

            ApplyMusicVolume();
            ApplySfxVolume();

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance == this)
                SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void EnsureSources()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            switch (scene.name)
            {
                case "Battle_Scene":
                    PlayMusic(battleBGM);
                    break;

                case "CharacterSelect_Scene":
                case "Map_Scene":
                    PlayMusic(exploreBGM != null ? exploreBGM : menuBGM);
                    break;

                default: // Tittle_Screen e qualquer outra
                    PlayMusic(menuBGM);
                    break;
            }

            ApplyMusicVolume();
            ApplySfxVolume();
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || musicSource == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;

            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
        }

        public void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (!SfxEnabled || clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, volume);
        }

        /// <summary>Toca vários sons ao mesmo tempo (ex.: grito + golpe + rugido).</summary>
        public void PlaySfxMany(params AudioClip[] clips)
        {
            if (clips == null) return;
            foreach (var c in clips) PlaySfx(c);
        }

        public void PlayClick() => PlaySfx(buttonClick);

        public void SetMusicEnabled(bool enabled)
        {
            MusicEnabled = enabled;
            ApplyMusicVolume();

            SaveSystem.Data.musicEnabled = enabled;
            SaveSystem.Save();
        }

        public void SetSfxEnabled(bool enabled)
        {
            SfxEnabled = enabled;
            ApplySfxVolume();

            SaveSystem.Data.sfxEnabled = enabled;
            SaveSystem.Save();
        }

        private void ApplyMusicVolume()
        {
            if (musicSource != null) musicSource.mute = !MusicEnabled;
        }

        private void ApplySfxVolume()
        {
            if (sfxSource != null) sfxSource.mute = !SfxEnabled;
        }
    }
}