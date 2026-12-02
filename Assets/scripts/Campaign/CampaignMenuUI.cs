using UnityEngine;
using UnityEngine.UI;

namespace NeonVeil
{
    public class CampaignMenuUI : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private CampaignFlow flow;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject newGameConfirmation;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private Text[] levelLabels;

        public void Show(ChapterGame.GameState state)
        {
            levelSelectPanel.SetActive(state == ChapterGame.GameState.LevelSelect);
            newGameConfirmation.SetActive(false);
            if (state == ChapterGame.GameState.Title || state == ChapterGame.GameState.LevelSelect ||
                state == ChapterGame.GameState.Complete) Refresh();
        }

        public void Refresh()
        {
            var campaign = flow.Campaign;
            continueButton.interactable = CampaignProgress.HasProgress && flow.IsAvailable(flow.ContinueLevelIndex);
            bool finalChapter = flow.LevelIndex == campaign.LevelCount - 1;
            nextLevelButton.interactable = finalChapter || (CampaignProgress.IsUnlocked(campaign, flow.LevelIndex + 1) && flow.IsAvailable(flow.LevelIndex + 1));
            nextLevelButton.GetComponentInChildren<Text>().text = finalChapter ? "Return to title" : "Continue to next chapter";
            for (int i = 0; i < levelButtons.Length; i++)
            {
                bool unlocked = CampaignProgress.IsUnlocked(campaign, i);
                bool available = flow.IsAvailable(i);
                string status = !unlocked ? "LOCKED" : !available ? "NOT AVAILABLE YET" :
                    campaign.GetLevel(i).ArrivalPreview ? "ARRIVAL PREVIEW" :
                    CampaignProgress.IsCompleted(campaign, i) ? "COMPLETE" : "UNLOCKED";
                levelLabels[i].text = $"{i + 1:00}  {campaign.GetLevel(i).Title.ToUpperInvariant()}  /  {status}";
                levelButtons[i].interactable = unlocked && available;
            }
        }

        public void NewGame()
        {
            if (CampaignProgress.HasProgress) newGameConfirmation.SetActive(true);
            else flow.StartNewGame();
        }
        public void ConfirmNewGame() { flow.StartNewGame(); }
        public void CancelNewGame() { newGameConfirmation.SetActive(false); }
        public void ContinueGame() { flow.ContinueGame(); }
        public void SelectLevels() { game.OpenLevelSelect(); }
        public void Back() { game.ShowTitle(); }
        public void LevelOne() { flow.LoadLevel(0); }
        public void LevelTwo() { flow.LoadLevel(1); }
        public void LevelThree() { flow.LoadLevel(2); }
        public void NextLevel()
        {
            if (flow.LevelIndex == flow.Campaign.LevelCount - 1) flow.ReturnToTitle();
            else flow.NextLevel();
        }
        public void ReturnToTitle() { flow.ReturnToTitle(); }
    }
}
