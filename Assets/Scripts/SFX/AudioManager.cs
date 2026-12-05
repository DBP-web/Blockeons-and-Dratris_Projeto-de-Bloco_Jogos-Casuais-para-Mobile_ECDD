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
        [SerializeField] private AudioClip battleBGM;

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

            MusicEnabled = true;
            SfxEnabled = true;

            SaveSystem.Data.musicEnabled = true;
            SaveSystem.Data.sfxEnabled = true;
            SaveSystem.Save();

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
            if (scene.name == "Battle_Scene")
                PlayMusic(battleBGM);
            else
                PlayMusic(menuBGM);

            // Reaplica o estado salvo em toda troca de cena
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

        public void PlaySfx(AudioClip clip)
        {
            if (!SfxEnabled || clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip);
        }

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