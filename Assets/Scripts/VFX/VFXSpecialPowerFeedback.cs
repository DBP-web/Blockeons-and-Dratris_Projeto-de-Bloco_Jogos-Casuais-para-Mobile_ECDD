using UnityEngine;
using UnityEngine.UI;
using BlockeonsDratris.Combat;

namespace BlockeonsDratris.UI
{
    public class VFXSpecialPowerFeedback : MonoBehaviour
    {
        public enum GlowMode { Rainbow, YellowWhitePulse }

        [Header("Dependência")]
        public BattleManager battleManager;

        [Header("Molduras que brilham (arena e habilidade especial)")]
        public Image[] glowImages;

        [Header("Modo do efeito")]
        public GlowMode mode = GlowMode.Rainbow;

        [Header("Arco-íris")]
        [Tooltip("Ciclos completos de cor por segundo")]
        public float rainbowSpeed = 0.5f;
        [Range(0f, 1f)] public float rainbowSaturation = 0.7f;
        [Range(0f, 1f)] public float rainbowValue = 1f;

        [Header("Amarelo <-> Branco")]
        public Color pulseColorA = Color.white;
        public Color pulseColorB = new Color(1f, 0.85f, 0.1f);
        [Tooltip("Alternâncias completas por segundo")]
        public float pulseSpeed = 1.5f;

        private bool isGlowing = false;
        private Color[] originalColors;

        void Awake()
        {
            // Guarda a cor original (branca) de cada moldura para restaurar depois
            originalColors = new Color[glowImages.Length];
            for (int i = 0; i < glowImages.Length; i++)
            {
                if (glowImages[i] != null)
                    originalColors[i] = glowImages[i].color;
            }
        }

        void OnEnable()
        {
            if (battleManager != null)
                battleManager.OnEnergyChanged += HandleEnergyChanged;
        }

        void OnDisable()
        {
            if (battleManager != null)
                battleManager.OnEnergyChanged -= HandleEnergyChanged;

            StopGlow();
        }

        private void HandleEnergyChanged(int current, int max)
        {
            bool shouldGlow = max > 0 && current >= max;

            if (shouldGlow && !isGlowing) isGlowing = true;
            else if (!shouldGlow && isGlowing) StopGlow();
        }

        void Update()
        {
            if (!isGlowing) return;

            Color c;

            if (mode == GlowMode.Rainbow)
            {
                // Time.unscaledTime: continua brilhando mesmo se o jogo estiver pausado
                float hue = Mathf.Repeat(Time.unscaledTime * rainbowSpeed, 1f);
                c = Color.HSVToRGB(hue, rainbowSaturation, rainbowValue);
            }
            else
            {
                // PingPong suave entre 0 e 1 usando seno
                float t = (Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
                c = Color.Lerp(pulseColorA, pulseColorB, t);
            }

            foreach (var img in glowImages)
            {
                if (img == null) continue;
                // Mantém o alpha original de cada imagem
                c.a = img.color.a;
                img.color = c;
            }
        }

        private void StopGlow()
        {
            isGlowing = false;

            if (glowImages == null || originalColors == null) return;

            for (int i = 0; i < glowImages.Length; i++)
            {
                if (glowImages[i] != null)
                    glowImages[i].color = originalColors[i];
            }
        }
    }
}

