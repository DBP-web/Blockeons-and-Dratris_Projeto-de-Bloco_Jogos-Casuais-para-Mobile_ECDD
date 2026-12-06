using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BlockeonsDratris.UI
{
    public class EnergyBarUI : MonoBehaviour
    {
        [Header("Referências UI")]
        public Slider slider;
        public TMP_Text energyText;

        public void SetEnergy(int current, int max)
        {
            if (slider != null)
            {
                slider.maxValue = max;
                slider.value = current;
            }

            if (energyText != null)
                energyText.text = $"{current} / {max}";
        }
    }
}
