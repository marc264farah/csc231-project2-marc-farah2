using System;
using UnityEngine;

namespace NeonVeil
{
    // Shared Inspector data for the campaign menus and scene transitions.
    [CreateAssetMenu(fileName = "NeonVeilCampaign", menuName = "NEON VEIL/Campaign Definition")]
    public class CampaignDefinition : ScriptableObject
    {
        [Serializable]
        public class LevelDefinition
        {
            [SerializeField] private string id;
            [SerializeField] private string title;
            [SerializeField] private string scenePath;
            [SerializeField, TextArea] private string mechanic;
            [SerializeField] private bool arrivalPreview;

            public string Id => id;
            public string Title => title;
            public string ScenePath => scenePath;
            public string Mechanic => mechanic;
            public bool ArrivalPreview => arrivalPreview;

            public LevelDefinition(string id, string title, string scenePath, string mechanic)
            {
                this.id = id;
                this.title = title;
                this.scenePath = scenePath;
                this.mechanic = mechanic;
            }
        }

        [SerializeField] private LevelDefinition[] levels =
        {
            new LevelDefinition("dead-district", "The Dead District",
                "Assets/Scenes/NeonVeilChapter1.unity", "Movement, combat and Phase Strike."),
            new LevelDefinition("skyline-transit", "Skyline Transit",
                "Assets/Scenes/NeonVeilChapter2_Playable.unity", "Moving platforms and Energy Parry; reflect pulses to expose the Railwarden core."),
            new LevelDefinition("outbreak-core", "The Outbreak Core",
                "Assets/Scenes/NeonVeilChapter3.unity", "Power-routing switches, then a finale combining all mechanics.")
        };

        public int LevelCount => levels == null ? 0 : levels.Length;

        // Indices start at zero: 0 is Chapter 1.
        public LevelDefinition GetLevel(int index)
        {
            if (index < 0 || index >= LevelCount) return null;
            return levels[index];
        }
    }
}
