using UnityEngine;

namespace NeonVeil
{
    // The Chapter 2 arrival screen. The playable route is added in the next milestone.
    public class ChapterTwoArrival : MonoBehaviour
    {
        [SerializeField] private CampaignDefinition campaign;

        private void Start()
        {
            Time.timeScale = 1f;
            CampaignProgress.BeginLevel(campaign, 1);
        }

        public void ChapterSelect() { CampaignFlow.ReturnToMenu(campaign, true); }
        public void ReturnToTitle() { CampaignFlow.ReturnToMenu(campaign, false); }
    }
}
