using UnityEngine;

namespace NeonVeil
{
    // Only chapter progress is reset by New Game. Audio preferences are kept.
    public static class CampaignProgress
    {
        internal static string Prefix
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetBool("NeonVeil.Testing", false)) return "NeonVeil.Preview.";
#endif
                return "NeonVeil.Campaign.";
            }
        }
        public static string Slot(int index) => Prefix + "Checkpoint." + index;
        public static float Best(int index) => PlayerPrefs.GetFloat(Prefix + "Best." + index, 0);
        public static bool Archive(int index) => PlayerPrefs.GetInt(Prefix + "Archive." + index, 0) == 1;
        // A grade rewards exploration, survival and pace independently. It never gates a chapter.
        public static int TargetMinutes(int index) => index == 0 ? 5 : index == 1 ? 7 : 9;
        public static int RunScore(int index, float seconds, int cells, int total, int deaths)
        {
            int score = 1;
            if (deaths == 0) score++;
            if (total > 0 && cells >= total) score++;
            if (seconds <= TargetMinutes(index) * 60f) score++;
            return score;
        }
        public static string Rank(int score) => score switch { 4 => "S", 3 => "A", 2 => "B", 1 => "C", _ => "-" };
        public static int BestScore(int index) => PlayerPrefs.GetInt(Prefix + "Rank." + index, 0);
        public static int BestCells(int index) => PlayerPrefs.GetInt(Prefix + "Cells." + index, 0);
        public static void RecordRun(int index, float seconds, int cells, int total, int deaths)
        {
            int score = RunScore(index, seconds, cells, total, deaths);
            if (score > BestScore(index)) PlayerPrefs.SetInt(Prefix + "Rank." + index, score);
            if (Best(index) <= 0 || seconds < Best(index)) PlayerPrefs.SetFloat(Prefix + "Best." + index, seconds);
            if (cells > BestCells(index)) PlayerPrefs.SetInt(Prefix + "Cells." + index, cells);
            if (total > 0 && cells >= total) PlayerPrefs.SetInt(Prefix + "Archive." + index, 1);
        }
        public static bool HasProgress => PlayerPrefs.GetInt(Prefix + "Started", 0) == 1;

        public static bool IsCompleted(CampaignDefinition campaign, int index)
        {
            var level = campaign.GetLevel(index);
            return level != null && PlayerPrefs.GetInt(Prefix + "Completed." + level.Id, 0) == 1;
        }

        public static bool IsUnlocked(CampaignDefinition campaign, int index)
        {
            if (campaign == null || campaign.GetLevel(index) == null) return false;
            for (int i = 0; i < index; i++)
                if (!IsCompleted(campaign, i)) return false;
            return true;
        }

        public static int ContinueIndex(CampaignDefinition campaign)
        {
            string last = PlayerPrefs.GetString(Prefix + "LastLevel", "");
            for (int i = 0; i < campaign.LevelCount; i++)
                if (campaign.GetLevel(i).Id == last && IsUnlocked(campaign, i)) return i;
            return 0;
        }

        public static void BeginLevel(CampaignDefinition campaign, int index)
        {
            if (!IsUnlocked(campaign, index)) return;
            PlayerPrefs.SetInt(Prefix + "Started", 1);
            PlayerPrefs.SetString(Prefix + "LastLevel", campaign.GetLevel(index).Id);
            PlayerPrefs.Save();
        }

        public static void CompleteLevel(CampaignDefinition campaign, int index)
        {
            if (!IsUnlocked(campaign, index)) return;
            PlayerPrefs.SetInt(Prefix + "Started", 1);
            PlayerPrefs.SetInt(Prefix + "Completed." + campaign.GetLevel(index).Id, 1);
            int next = Mathf.Min(index + 1, campaign.LevelCount - 1);
            PlayerPrefs.SetString(Prefix + "LastLevel", campaign.GetLevel(next).Id);
            PlayerPrefs.Save();
        }

        public static void NewGame(CampaignDefinition campaign)
        {
            for (int i = 0; i < campaign.LevelCount; i++)
                {
                PlayerPrefs.DeleteKey(Slot(i));
                PlayerPrefs.DeleteKey(Prefix + "Completed." + campaign.GetLevel(i).Id);
            }
            PlayerPrefs.DeleteKey(Prefix + "Started");
            PlayerPrefs.DeleteKey(Prefix + "LastLevel");
            // Suit upgrades belong to one campaign: a new game refunds nothing and starts the bank at zero.
            for (int i = 0; i < campaign.LevelCount; i++) PlayerPrefs.DeleteKey(Prefix + "Cells." + i);
            SuitUpgrades.Reset();
            PlayerPrefs.Save();
        }
    }
}
