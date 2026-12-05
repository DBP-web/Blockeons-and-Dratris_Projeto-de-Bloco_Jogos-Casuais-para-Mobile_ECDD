using BlockeonsDratris.Core;
using UnityEngine;
using UnityEngine.UI;

public class StageBackgroundSetter : MonoBehaviour
{
    [Header("Image de Canvas que mostra o fundo")]
    [SerializeField] private Image backgroundImage;

    [Header("Ordem: Vila, Floresta, Pântano, Caverna, Ruínas")]
    [SerializeField] private Sprite[] biomeSprites = new Sprite[5];

    [SerializeField] private int stagesPerBiome = 5;

    private void Start()
    {
        int stageIndex = 0;

        if (GameCore.Instance != null)
            stageIndex = GameCore.Instance.currentStageIndex;
        else
            Debug.LogWarning("[Background] GameCore não encontrado. Usando fundo da fase 0.");

        ApplyBackground(stageIndex);
    }

    public void ApplyBackground(int stageIndex)
    {
        if (backgroundImage == null)
        {
            Debug.LogError("[Background] backgroundImage não atribuída no Inspector.");
            return;
        }

        int biome = Mathf.Clamp(stageIndex / stagesPerBiome, 0, biomeSprites.Length - 1);

        if (biomeSprites[biome] == null)
        {
            Debug.LogWarning($"[Background] Sprite do bioma {biome} não atribuído.");
            return;
        }

        backgroundImage.sprite = biomeSprites[biome];
        Debug.Log($"[Background] Fase idx {stageIndex} -> bioma {biome}");
    }
}