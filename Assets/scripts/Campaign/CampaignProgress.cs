using UnityEngine;

namespace NeonVeil
{
    // Only chapter progress is reset by New Game. Audio preferences are kept.
    public static class CampaignProgress
    {
        private const string Prefix = "NeonVeil.Campaign.";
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
                PlayerPrefs.DeleteKey(Prefix + "Completed." + campaign.GetLevel(i).Id);
            PlayerPrefs.DeleteKey(Prefix + "Started");
            PlayerPrefs.DeleteKey(Prefix + "LastLevel");
            PlayerPrefs.Save();
        }
    }
}
