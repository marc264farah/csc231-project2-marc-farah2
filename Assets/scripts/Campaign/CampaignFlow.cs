using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonVeil
{
    public class CampaignFlow : MonoBehaviour
    {
        private enum EntryScreen { Title, Intro, Playing, LevelSelect }
        [SerializeField] private CampaignDefinition campaign;
        [SerializeField] private int levelIndex;
        private ChapterGame game;
        private bool loading;
        private static EntryScreen nextEntry = EntryScreen.Title;

        public CampaignDefinition Campaign => campaign;
        public int LevelIndex => levelIndex;

        private void Awake() { game = GetComponent<ChapterGame>(); }

        public void OnChapterReady()
        {
            EntryScreen entry = nextEntry;
            nextEntry = EntryScreen.Title;
            if (entry == EntryScreen.LevelSelect) game.OpenLevelSelect();
            else if (entry == EntryScreen.Intro) game.StartChapter();
            else if (entry == EntryScreen.Playing)
            {
                game.StartChapter();
                game.BeginLevel();
            }
        }

        public bool IsAvailable(int index)
        {
            var level = campaign.GetLevel(index);
            return level != null && Application.CanStreamedLevelBeLoaded(level.ScenePath);
        }

        public void StartNewGame()
        {
            if (loading || !IsAvailable(0)) return;
            CampaignProgress.NewGame(campaign);
            LoadLevel(0);
        }

        public int ContinueLevelIndex
        {
            get
            {
                int index = CampaignProgress.ContinueIndex(campaign);
                while (index > 0 && !IsAvailable(index)) index--;
                return index;
            }
        }

        public void ContinueGame() { LoadLevel(ContinueLevelIndex); }

        public void LoadLevel(int index) { Load(index, EntryScreen.Intro); }

        private void Load(int index, EntryScreen entry)
        {
            if (loading || !CampaignProgress.IsUnlocked(campaign, index) || !IsAvailable(index)) return;
            loading = true;
            nextEntry = entry;
            game.EnterLoading();
            SceneManager.LoadSceneAsync(campaign.GetLevel(index).ScenePath);
        }

        public void RestartLevel() { Load(levelIndex, EntryScreen.Playing); }
        public void NextLevel() { LoadLevel(levelIndex + 1); }
        public void RecordCompletion() { CampaignProgress.CompleteLevel(campaign, levelIndex); }
        public void RecordStarted() { CampaignProgress.BeginLevel(campaign, levelIndex); }
        public void ReturnToTitle() { ReturnToMenu(campaign, false); }

        public static void ReturnToMenu(CampaignDefinition definition, bool selectLevels)
        {
            nextEntry = selectLevels ? EntryScreen.LevelSelect : EntryScreen.Title;
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(definition.GetLevel(0).ScenePath);
        }
    }
}
