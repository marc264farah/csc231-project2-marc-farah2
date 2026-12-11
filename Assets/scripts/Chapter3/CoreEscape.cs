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
        [SerializeField] private EnemyHealth[] exitGuards;
        [SerializeField] private ResonanceSeal finalSeal;
        [SerializeField] private VeilheartBoss finalBoss;
        public VeilheartBoss FinalBoss => finalBoss;
        [SerializeField] private TextMesh consoleLabel;
        [SerializeField] private float escapeTime = 85f;
        [SerializeField] private ParticleSystem sealingBurst;
        private float remaining;
        public bool IsSealed { get; private set; }
        public float Remaining => remaining;
        public bool IsNearConsole => Vector2.Distance(player.transform.position, coreConsole.position + Vector3.up * 0.9f) < 2.5f;
        public int DefeatedGuards
        {
            get { int count = 0; foreach (var guard in exitGuards) if (guard.IsDefeated) count++; return count; }
        }
        public int BrokenSeals { get { int count = 0; foreach (var seal in resonanceSeals) if (seal.IsBroken) count++; return count; } }
        public bool CanSeal => resonanceSeals.Length > 0 ? BrokenSeals == resonanceSeals.Length : router != null && router.AllRouted;
        public bool CanFaceBoss => CanSeal && IsSealed && DefeatedGuards == exitGuards.Length && (finalSeal == null || finalSeal.IsBroken);
        public bool CanExtract => CanFaceBoss && (finalBoss == null || finalBoss.IsDefeated);
        public string StatusLine => finalBoss != null && finalBoss.ArenaReached ? (finalBoss.IsDefeated ? "VEILHEART DESTROYED" : $"VEILHEART {finalBoss.CurrentHealth}/12") : !IsSealed ? $"ALIEN LOCKS {BrokenSeals}/{resonanceSeals.Length}" :
            $"EVAC {Mathf.CeilToInt(remaining) / 60}:{Mathf.CeilToInt(remaining) % 60:00}  |  GUARDS {DefeatedGuards}/{exitGuards.Length}";
        public string ExtractionHint => finalBoss != null && !finalBoss.IsDefeated && finalBoss.ArenaReached ? "EXIT SHIELDED\nDefeat the Veilheart Sovereign: parry, Resonance Break, then sword strikes." : !CanSeal ? "EXIT LOCKED\nShatter all three alien locks with a charged Resonance Break." : !IsSealed ?
            "EXIT LOCKED\nSeal the outbreak core at its console first." : DefeatedGuards < exitGuards.Length ? "EXIT SHIELDED\nBreak Brute armor, finish it with your sword, and parry the shielded Weaver." : "EXIT ENTANGLED\nRelease Resonance Break beside the final alien lock.";

        private void Update()
        {
            if (consoleLabel != null) consoleLabel.text = IsSealed ? "CORE SEALED" : "[E] SEAL CORE";
            if (game.State == ChapterGame.GameState.Dying || game.State == ChapterGame.GameState.GameOver)
            {
                if (IsSealed) ResetEscape();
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
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            if (remaining <= 0f)
            {
                game.ShowObjectiveHint("EVACUATION WINDOW LOST\nRespawn at the core checkpoint and try again.");
                player.DefeatFromHazard();
            }
        }

        public bool TrySeal()
        {
            if (!game.CanPlay || IsSealed || !IsNearConsole) return false;
            if (!CanSeal) { game.ShowObjectiveHint("CORE ENTANGLED\nShatter all three alien locks before sealing the core."); return false; }
            IsSealed = true;
            remaining = escapeTime;
            if (sealingBurst != null) sealingBurst.Play();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Phase);
            game.SetSection(5, "05  LAST SIGNAL", "Break armor, parry the Weaver, shatter the exit lock, then face the Veilheart.");
            game.ShowObjectiveHint("CORE SEALED - EVACUATE\nBreak armor, slash the exposed Brutes, and reflect the shielded Weaver's glob.");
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
