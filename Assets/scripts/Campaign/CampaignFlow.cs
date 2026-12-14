using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonVeil
{
    public class CampaignFlow : MonoBehaviour
    {
        private enum EntryScreen { Title, Intro, Playing, LevelSelect, Resume, Duel }
        [SerializeField] private CampaignDefinition campaign;
        [SerializeField] private int levelIndex;
        private ChapterGame game;
        private bool loading;
        private static EntryScreen nextEntry = EntryScreen.Title;

        public CampaignDefinition Campaign => campaign;
        public bool Resuming { get; private set; }
        public bool Practice { get; private set; }
        public int LevelIndex => levelIndex;

        private void Awake() { game = GetComponent<ChapterGame>(); }

        public void OnChapterReady()
        {
            EntryScreen entry = nextEntry;
            nextEntry = EntryScreen.Title;
            if (entry == EntryScreen.LevelSelect) game.OpenLevelSelect();
            else if (entry == EntryScreen.Intro) game.StartChapter();
            else if (entry == EntryScreen.Playing || entry == EntryScreen.Resume || entry == EntryScreen.Duel)
            {
                Resuming = entry == EntryScreen.Resume;
                Practice = entry == EntryScreen.Duel;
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

        public void ContinueGame()
        {
            int index = ContinueLevelIndex;
            Load(index, PlayerPrefs.HasKey(CampaignProgress.Slot(index)) ? EntryScreen.Resume : EntryScreen.Intro);
        }
        public void Duel(int index)
        {
            if (index > 0 && CampaignProgress.IsCompleted(campaign,index)) Load(index,EntryScreen.Duel);
        }

        public void LoadLevel(int index) { Load(index, EntryScreen.Intro); }

        private void Load(int index, EntryScreen entry)
        {
            if (loading || !CampaignProgress.IsUnlocked(campaign, index) || !IsAvailable(index)) return;
            loading = true;
            nextEntry = entry;
            game.EnterLoading();
            SceneManager.LoadSceneAsync(campaign.GetLevel(index).ScenePath);
        }

        public void RestartLevel() { Load(levelIndex, Practice ? EntryScreen.Duel : EntryScreen.Playing); }
        public void NextLevel() { LoadLevel(levelIndex + 1); }
        public void RecordCompletion() { CampaignProgress.CompleteLevel(campaign, levelIndex); }
        public void RecordStarted() { CampaignProgress.BeginLevel(campaign, levelIndex); }
        public void ReturnToTitle() { game.SaveNow(); ReturnToMenu(campaign, false); }

        // Boss Rush: the Railwarden then the Veilheart back to back, timed as one run.
        private static bool bossRush;
        private static float bossRushTime;
        public static bool InBossRush => bossRush;
        public static float BossRushTime => bossRushTime;
        public static bool BossRushFinished { get; private set; }
        public static float BestBossRush => PlayerPrefs.GetFloat(CampaignProgress.Prefix + "BossRush.Best", 0f);
        public bool BossRushUnlocked => campaign != null && campaign.LevelCount >= 3 &&
            CampaignProgress.IsCompleted(campaign, 1) && CampaignProgress.IsCompleted(campaign, 2);

        public void StartBossRush()
        {
            if (!BossRushUnlocked || loading) return;
            bossRush = true;
            bossRushTime = 0f;
            BossRushFinished = false;
            Load(1, EntryScreen.Duel);
        }

        // Called when a duel is won. Returns true when the next boss is loading.
        public bool AdvanceBossRush(float duelSeconds)
        {
            if (!bossRush) return false;
            bossRushTime += duelSeconds;
            if (levelIndex < 2) { Load(levelIndex + 1, EntryScreen.Duel); return true; }
            bossRush = false;
            BossRushFinished = true;
            if (BestBossRush <= 0f || bossRushTime < BestBossRush)
            {
                PlayerPrefs.SetFloat(CampaignProgress.Prefix + "BossRush.Best", bossRushTime);
                PlayerPrefs.Save();
            }
            return false;
        }

        public static void ReturnToMenu(CampaignDefinition definition, bool selectLevels)
        {
            bossRush = false;
            BossRushFinished = false;
            nextEntry = selectLevels ? EntryScreen.LevelSelect : EntryScreen.Title;
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(definition.GetLevel(0).ScenePath);
        }
    }
}
