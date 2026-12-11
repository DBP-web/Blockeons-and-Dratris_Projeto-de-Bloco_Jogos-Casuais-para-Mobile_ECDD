using UnityEngine;
using BlockeonsDratris.Core;

namespace BlockeonsDratris.UI
{
    /// <summary>
    /// Liga a bolinha vermelha enquanto houver recompensa de conquista não coletada.
    /// Colocar no próprio objeto da bolinha (ou em qualquer objeto e arrastar a bolinha em 'alert').
    /// </summary>
    public class AchievementAlertUI : MonoBehaviour
    {
        [Tooltip("Objeto da bolinha vermelha. Se vazio, usa este próprio GameObject.")]
        [SerializeField] private GameObject alert;

        private AchievementManager subscribed;

        void Awake()
        {
            if (alert == null) alert = gameObject;
        }

        void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        void OnDisable()
        {
            if (subscribed != null)
            {
                subscribed.OnRewardsChanged -= Refresh;
                subscribed = null;
            }
        }

        void Subscribe()
        {
            var mgr = AchievementManager.Instance;
            if (mgr == null) return;
            subscribed = mgr;
            mgr.OnRewardsChanged -= Refresh;
            mgr.OnRewardsChanged += Refresh;
        }

        public void Refresh()
        {
            var mgr = AchievementManager.Instance;
            bool show = mgr != null && mgr.HasPendingReward();
            if (alert != null) alert.SetActive(show);
        }
    }
}