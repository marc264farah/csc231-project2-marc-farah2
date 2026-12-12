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
        [Header("Chapter preview cards")]
        [SerializeField] private RawImage[] levelPreviews = new RawImage[0];
        [SerializeField] private Text[] levelBadges = new Text[0];
        [SerializeField] private Text[] levelDescriptions = new Text[0];
        [SerializeField] private string[] levelShortNames = { "DEAD DISTRICT", "SKYLINE TRANSIT", "OUTBREAK CORE" };
        [SerializeField] private string[] levelSummaries = {
            "PHASE STRIKE / ESCAPE THE QUARANTINE",
            "ENERGY PARRY / BREAK THE TRANSIT LOCK",
            "RESONANCE / SILENCE THE OUTBREAK"
        };

        public void Show(ChapterGame.GameState state)
        {
            if (levelSelectPanel != null) levelSelectPanel.SetActive(state == ChapterGame.GameState.LevelSelect);
            if (newGameConfirmation != null) newGameConfirmation.SetActive(false);
            if (state == ChapterGame.GameState.Title || state == ChapterGame.GameState.LevelSelect ||
                state == ChapterGame.GameState.Complete) Refresh();
        }

        public void Refresh()
        {
            if (flow == null || flow.Campaign == null) return;
            var campaign = flow.Campaign;
            if (continueButton != null)
                continueButton.interactable = CampaignProgress.HasProgress && flow.IsAvailable(flow.ContinueLevelIndex);
            bool finalChapter = flow.LevelIndex == campaign.LevelCount - 1;
            if (nextLevelButton != null)
            {
                nextLevelButton.interactable = finalChapter || (CampaignProgress.IsUnlocked(campaign, flow.LevelIndex + 1) && flow.IsAvailable(flow.LevelIndex + 1));
                var label = nextLevelButton.GetComponentInChildren<Text>(true);
                if (label != null) label.text = finalChapter ? "Return to title" : "Continue to next chapter";
            }
            if (levelButtons == null) return;
            for (int i = 0; i < levelButtons.Length; i++)
            {
                var level = campaign.GetLevel(i);
                if (levelButtons[i] == null || level == null) continue;
                bool unlocked = CampaignProgress.IsUnlocked(campaign, i);
                bool available = flow.IsAvailable(i);
                bool completed = CampaignProgress.IsCompleted(campaign, i);
                bool card = levelBadges != null && i < levelBadges.Length && levelBadges[i] != null;
                string status = !unlocked ? "LOCKED" : !available ? "NOT AVAILABLE YET" :
                    level.ArrivalPreview ? "ARRIVAL PREVIEW" : completed ? "COMPLETE" : "UNLOCKED";
                if (levelLabels != null && i < levelLabels.Length && levelLabels[i] != null)
                {
                    string shortName = levelShortNames != null && i < levelShortNames.Length && !string.IsNullOrEmpty(levelShortNames[i])
                        ? levelShortNames[i] : level.Title.ToUpperInvariant();
                    levelLabels[i].text = card ? $"{i + 1:00}  {shortName}" : $"{i + 1:00}  {level.Title.ToUpperInvariant()}  /  {status}";
                    levelLabels[i].color = unlocked && available ? Color.white : new Color(.74f, .81f, .87f, 1f);
                }
                levelButtons[i].interactable = unlocked && available;
                if (card)
                {
                    levelBadges[i].text = !unlocked ? "LOCKED" : !available ? "UNAVAILABLE" : level.ArrivalPreview ? "PREVIEW" : completed ? "COMPLETE" : "READY";
                    Color stateColor = !unlocked ? new Color(.72f, .79f, .84f) : !available ? new Color(1f, .72f, .35f)
                        : completed ? new Color(.35f, 1f, .85f) : new Color(.55f, .9f, 1f);
                    levelBadges[i].color = stateColor;
                    var badgeBackground = levelBadges[i].transform.parent.GetComponent<Image>();
                    if (badgeBackground != null) badgeBackground.color = new Color(stateColor.r * .12f, stateColor.g * .15f, stateColor.b * .18f, 1);
                }
                if (levelPreviews != null && i < levelPreviews.Length && levelPreviews[i] != null)
                    levelPreviews[i].color = unlocked && available ? Color.white : new Color(.4f, .48f, .56f, 1);
                if (levelDescriptions != null && i < levelDescriptions.Length && levelDescriptions[i] != null)
                {
                    levelDescriptions[i].text = levelSummaries != null && i < levelSummaries.Length ? levelSummaries[i] : level.Mechanic;
                    levelDescriptions[i].color = unlocked && available ? new Color(.66f, .83f, .9f, 1) : new Color(.64f, .71f, .78f, 1);
                }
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
