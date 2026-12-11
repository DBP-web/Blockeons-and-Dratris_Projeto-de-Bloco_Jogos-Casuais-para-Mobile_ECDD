using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlockeonsDratris.Audio
{
    /// <summary>
    /// Toca o som de clique em todo Button do jogo, em todas as cenas.
    /// Cria-se sozinho, não precisa colocar em nenhum objeto.
    /// </summary>
    public class GlobalButtonClickSound : MonoBehaviour
    {
        private static GlobalButtonClickSound instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("GlobalButtonClickSound");
            instance = go.AddComponent<GlobalButtonClickSound>();
            DontDestroyOnLoad(go);
        }

        private float nextScan;

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Hook();
        }

        void Update()
        {
            // Pega botões criados depois (slots da loja, mochila, conquistas...)
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.5f;
            Hook();
        }

        private void Hook()
        {
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var b in buttons)
            {
                if (b.GetComponent<ButtonClickMarker>() != null) continue;
                b.gameObject.AddComponent<ButtonClickMarker>();
                b.onClick.AddListener(PlayClick);
            }
        }

        private static void PlayClick()
        {
            AudioManager.Instance?.PlayClick();
        }

        /// <summary>Marca botões já registrados (evita ouvir o clique duplicado).</summary>
        private class ButtonClickMarker : MonoBehaviour { }
    }
}