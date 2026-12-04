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
        public bool CanExtract => CanSeal && IsSealed && DefeatedGuards == exitGuards.Length && (finalSeal == null || finalSeal.IsBroken);
        public string StatusLine => !IsSealed ? $"ALIEN LOCKS {BrokenSeals}/{resonanceSeals.Length}" :
            $"EVAC {Mathf.CeilToInt(remaining) / 60}:{Mathf.CeilToInt(remaining) % 60:00}  |  GUARDS {DefeatedGuards}/{exitGuards.Length}";
        public string ExtractionHint => !CanSeal ? "EXIT LOCKED\nShatter all three alien locks with a charged Resonance Break." : !IsSealed ?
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
            game.SetSection(5, "05  LAST SIGNAL", "Break armor, slash exposed Brutes, parry the Weaver, then shatter the exit lock.");
            game.ShowObjectiveHint("CORE SEALED - EVACUATE\nBreak armor, slash the exposed Brutes, and reflect the shielded Weaver's glob.");
            return true;
        }

        public void ResetEscape()
        {
            IsSealed = false;
            remaining = 0f;
            entryBarrier.enabled = true;
            entryBeam.enabled = true;
            exitBarrier.enabled = true;
            exitBeam.enabled = true;
        }
    }
}
