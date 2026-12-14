using UnityEngine;

namespace NeonVeil
{
    // Recovered data logs: three per chapter. Collection is remembered across runs
    // (like chapter files) and can be reread from Records & duels.
    public static class StoryLogs
    {
        public readonly struct Entry
        {
            public readonly int Chapter;
            public readonly string Title, Text;
            public Entry(int chapter, string title, string text) { Chapter = chapter; Title = title; Text = text; }
        }

        public const int PerChapter = 3;

        public static readonly Entry[] All =
        {
            new Entry(0, "QUARANTINE ORDER 7",
                "All residents of District 4 will remain indoors until further notice. Do not open your door for family. Do not answer voices you recognise."),
            new Entry(0, "MAINTENANCE NOTE",
                "Unit S-09 refuses to power down. Medical says the operator stopped responding on day two. The suit is still walking his patrol route."),
            new Entry(0, "CHILD'S RECORDER",
                "Mum says the lights over the towers are just drones. Then why do they follow the trains home?"),
            new Entry(1, "RAILWARDEN DIRECTIVE",
                "Protect the line. Passengers are cargo. Cargo is optional. The line is not."),
            new Entry(1, "CONDUCTOR'S LAST LOG",
                "We sealed carriage six with them still inside. The Railwarden logged it as a successful delivery and asked for the next stop."),
            new Entry(1, "SIGNAL TRACE",
                "The distress call isn't coming from the city. It's coming from the core, and it is speaking in Subject 09's voice."),
            new Entry(2, "VEIL RESEARCH 01",
                "The organism does not kill its hosts. It rewires them into relays. Every flickering light in Veyra-9 is a nerve ending."),
            new Entry(2, "VEIL RESEARCH 14",
                "We named it the Sovereign as a joke. Last night it began answering to the name."),
            new Entry(2, "FINAL ENTRY",
                "If Subject 09 reaches this vault, he should know the truth: his suit was built from the first thing that crawled out of the core."),
        };

        private static string Key(int id) => CampaignProgress.Prefix + "Log." + id;
        public static bool IsFound(int id) => PlayerPrefs.GetInt(Key(id), 0) == 1;
        public static void MarkFound(int id) { PlayerPrefs.SetInt(Key(id), 1); PlayerPrefs.Save(); }

        public static int FoundInChapter(int chapter)
        {
            int count = 0;
            for (int i = 0; i < All.Length; i++) if (All[i].Chapter == chapter && IsFound(i)) count++;
            return count;
        }
    }
}
