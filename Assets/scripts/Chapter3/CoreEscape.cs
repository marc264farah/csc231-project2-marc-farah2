using UnityEngine;

namespace NeonVeil
{
    public class CoreEscape : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private CorePowerRouter router;
        [SerializeField] private ResonanceSeal[] resonanceSeals = new ResonanceSeal[0];
        [SerializeField] private Transform coreConsole;
        [SerializeField] private Collider2D entryBarrier;
        [SerializeField] private SpriteRenderer entryBeam;
        [SerializeField] private Collider2D exitBarrier;
        [SerializeField] private SpriteRenderer exitBeam;
        public const int RequiredKills = 5;
        [SerializeField] private ResonanceSeal finalSeal;
        [SerializeField] private VeilheartBoss finalBoss;
        public VeilheartBoss FinalBoss => finalBoss;
        [SerializeField] private TextMesh consoleLabel;
        [SerializeField] private float escapeTime = 115f;
        [SerializeField] private ParticleSystem sealingBurst;
        private float remaining;
        public bool IsSealed { get; private set; }
        public float Remaining => remaining;
        public bool IsNearConsole => Vector2.Distance(player.transform.position, coreConsole.position + Vector3.up * 0.9f) < 2.5f;
        public int BrokenSeals { get { int count = 0; foreach (var seal in resonanceSeals) if (seal.IsBroken) count++; return count; } }
        private bool LocksCleared => resonanceSeals.Length > 0 ? BrokenSeals == resonanceSeals.Length : router != null && router.AllRouted;
        private int KillsLeft => Mathf.Max(0, RequiredKills - game.EnemyDefeats);
        public bool CanSeal => LocksCleared && KillsLeft == 0;
        public bool InEvacuation => IsSealed && (finalBoss == null || !finalBoss.ArenaReached) && remaining > 0;
        public bool CanFaceBoss => IsSealed && (finalSeal == null || finalSeal.IsBroken);
        public bool CanExtract => CanFaceBoss && (finalBoss == null || (finalBoss.IsDefeated && finalBoss.DefeatSequenceComplete));
        private int displayedLocks = -1, displayedKills = -1, displayedSeconds = -1;
        private string requirements, escapeStatus;
        private string Requirements
        {
            get
            {
                int locks = BrokenSeals, kills = RequiredKills - KillsLeft;
                if (locks != displayedLocks || kills != displayedKills)
                {
                    displayedLocks = locks;
                    displayedKills = kills;
                    requirements = $"Locks {locks}/{resonanceSeals.Length}   |   Aliens {kills}/{RequiredKills}";
                }
                return requirements;
            }
        }
        private string EscapeStatus
        {
            get
            {
                int seconds = Mathf.CeilToInt(remaining);
                if (seconds != displayedSeconds)
                {
                    displayedSeconds = seconds;
                    escapeStatus = seconds <= 20 ? $"EVAC   {seconds}s LEFT   /   RUN!" :
                        $"EVAC {seconds / 60}:{seconds % 60:00}   |   SPRINT +20%";
                }
                return escapeStatus;
            }
        }
        public string StatusLine => finalBoss != null && finalBoss.ArenaReached ? (finalBoss.IsDefeated ? "VEILHEART DESTROYED" : $"VEILHEART {finalBoss.CurrentHealth}/12") :
            !IsSealed ? Requirements : EscapeStatus;
        public string ExtractionHint => finalBoss != null && finalBoss.IsDefeated && !finalBoss.DefeatSequenceComplete ? "CORE COLLAPSING\nWait for the evacuation gate to open." :
            finalBoss != null && !finalBoss.IsDefeated && finalBoss.ArenaReached ? "EXIT SHIELDED\nDefeat the Veilheart Sovereign." :
            !IsSealed ? "EXIT LOCKED\nSeal the core first. " + Requirements :
            "EXIT ENTANGLED\nRelease Resonance Break beside the final alien lock.";

        private void Update()
        {
            if (consoleLabel != null)
            {
                // The countdown replaces the console prompt once the seal engages.
                string prompt = IsSealed ? string.Empty : "[E] SEAL CORE";
                if (consoleLabel.text != prompt) consoleLabel.text = prompt;
            }
            if (game.State == ChapterGame.GameState.Dying || game.State == ChapterGame.GameState.GameOver)
            {
                if (IsSealed && (finalBoss == null || finalBoss.IsActive || !finalBoss.ArenaReached)) ResetEscape();
                return;
            }
            entryBarrier.enabled = !IsSealed;
            entryBeam.enabled = !IsSealed;
            bool open = CanExtract;
            exitBarrier.enabled = !open;
            exitBeam.enabled = !open;
            if (!game.CanPlay || !IsSealed) return;
            // The evacuation traversal is timed; the final duel has its own checkpoint.
            if (finalBoss != null && finalBoss.ArenaReached) return;
            float previous = remaining;
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            if (previous > 20f && remaining <= 20f) NeonAudio.Instance?.Play(NeonAudio.Cue.Alarm);
            if (remaining <= 0f)
            {
                game.ShowObjectiveHint("EVACUATION WINDOW LOST\nRespawn at the core checkpoint and try again.");
                player.DefeatFromHazard();
            }
        }

        public bool TrySeal()
        {
            if (!game.CanPlay || IsSealed || !IsNearConsole) return false;
            if (!CanSeal)
            {
                string missing = KillsLeft > 0 ? $"Defeat {KillsLeft} more alien{(KillsLeft == 1 ? "" : "s")}" : "";
                if (!LocksCleared) missing += (KillsLeft > 0 ? " and break" : "Break") + " the remaining locks";
                game.ShowCriticalAlert("CORE LOCKED", missing + ".   " + Requirements);
                return false;
            }
            IsSealed = true;
            remaining = escapeTime;
            if (sealingBurst != null) sealingBurst.Play();
            NeonAudio.Instance?.Play(NeonAudio.Cue.CoreSeal);
            game.SetSection(5, "05  LAST SIGNAL", "Race past the aliens. Break the final lock with E.");
            game.ShowCriticalAlert("CORE SEALED - COUNTDOWN STARTED", $"{Mathf.CeilToInt(remaining) / 60}:{Mathf.CeilToInt(remaining) % 60:00} remaining. Sprint +20%. Reach the arena before time runs out.", 5f);
            return true;
        }

        public void ResetEscape()
        {
            // A boss retry stays in its arena instead of requiring another full evacuation.
            bool bossRetry = finalBoss != null && finalBoss.ArenaReached;
            finalBoss?.ResetEncounter();
            IsSealed = bossRetry;
            remaining = 0f;
            entryBarrier.enabled = true;
            entryBeam.enabled = true;
            exitBarrier.enabled = true;
            exitBeam.enabled = true;
        }
    }
}

