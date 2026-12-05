using UnityEngine;

public class StageManager : MonoBehaviour
{
    [SerializeField] Stages[] stages;
    [SerializeField] string theme;
    int currentStage = 3;

    private void Awake()
    {
        ButtonConfiguration();
    }

    void ButtonConfiguration()
    {
        currentStage = PlayerPrefs.GetInt(theme, 1);

        for (int i = 0; i < stages.Length; i++)
        {
            int _stageNumber = i + 1;
            stages[i].ButtonConfig(theme, _stageNumber);

            bool _blockStage = _stageNumber > currentStage;
            stages[i].ButtonConfig(theme, _stageNumber);
        }
    }   
}
