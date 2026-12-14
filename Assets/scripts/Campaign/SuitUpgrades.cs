using UnityEngine;

namespace NeonVeil
{
    // Energy Cells become currency between chapters. The bank is the best cell count
    // ever reached in each chapter minus what has been spent, so replaying a chapter
    // to collect more raises the bank but farming the same cells twice does not.
    public static class SuitUpgrades
    {
        public enum Kind { Armor, PhaseCoil, ParryLens }
        public const int MaxLevel = 2;
        private static readonly int[] Costs = { 6, 10 };

        public static readonly string[] Names = { "REINFORCED PLATING", "PHASE COIL", "PARRY LENS" };
        public static readonly string[] Effects =
        {
            "+1 maximum health per level",
            "Phase Strike recharges 15% faster per level",
            "Parry stays up longer and the perfect window widens"
        };

        private static string Key(string suffix) => CampaignProgress.Prefix + "Suit." + suffix;

        public static int Level(Kind kind) => Mathf.Clamp(PlayerPrefs.GetInt(Key(kind.ToString()), 0), 0, MaxLevel);
        public static int Spent => PlayerPrefs.GetInt(Key("Spent"), 0);
        public static int Earned
        {
            get
            {
                int total = 0;
                for (int i = 0; i < 3; i++) total += CampaignProgress.BestCells(i);
                return total;
            }
        }
        public static int Available => Mathf.Max(0, Earned - Spent);
        public static int NextCost(Kind kind) => Level(kind) >= MaxLevel ? -1 : Costs[Level(kind)];

        public static bool TryBuy(Kind kind)
        {
            int cost = NextCost(kind);
            if (cost < 0 || Available < cost) return false;
            PlayerPrefs.SetInt(Key(kind.ToString()), Level(kind) + 1);
            PlayerPrefs.SetInt(Key("Spent"), Spent + cost);
            PlayerPrefs.Save();
            return true;
        }

        public static void Reset()
        {
            foreach (Kind kind in System.Enum.GetValues(typeof(Kind))) PlayerPrefs.DeleteKey(Key(kind.ToString()));
            PlayerPrefs.DeleteKey(Key("Spent"));
        }

        // Called once when a chapter starts, before any checkpoint is restored.
        public static void Apply(Subject09Controller player)
        {
            if (player == null) return;
            player.AddMaximumHealth(Level(Kind.Armor));
            if (player.TryGetComponent<Subject09Combat>(out var combat))
                combat.ScalePhaseCooldown(1f - .15f * Level(Kind.PhaseCoil));
            if (player.TryGetComponent<EnergyParry>(out var parry))
                parry.WidenWindows(Level(Kind.ParryLens));
        }
    }
}
