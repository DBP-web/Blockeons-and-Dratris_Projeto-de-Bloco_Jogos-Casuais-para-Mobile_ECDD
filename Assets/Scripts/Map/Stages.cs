using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Stages : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] TextMeshProUGUI stageNumberTXT;
    [SerializeField] GameObject Lock;
    [SerializeField] GameObject[] stars;
    int activatedStars = 3;
    int stageNumber;
    string theme;

    private void Awake()
    {
        ActivatedStarsUpdade();
    }

    void ActivatedStarsUpdade()
    {
        string _key = theme + stageNumber.ToString("00");
        activatedStars = PlayerPrefs.GetInt(_key, 0); ;

        foreach (var _star in stars)
        { 
           _star.SetActive(false);
        }
        for (int i = 0; i < activatedStars; i++)
        {
            stars[i].SetActive(true);
        }
    }

    public void ButtonConfig(string _theme, int _stageNumber)
    { 
       stageNumber = _stageNumber;
       theme = _theme;
       stageNumberTXT.text = _stageNumber.ToString("00");
       ActivatedStarsUpdade();
    }

    public void StageBlock(bool block)
     {
        Lock.SetActive(block);
        button.interactable = !block;
     }
}
