using UnityEngine;

namespace NeonVeil
{
    public class CoreEscape : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private CorePowerRouter router;
        [SerializeField] private Transform coreConsole;
        [SerializeField] private Collider2D entryBarrier;
        [SerializeField] private SpriteRenderer entryBeam;
        [SerializeField] private Collider2D exitBarrier;
        [SerializeField] private SpriteRenderer exitBeam;
        [SerializeField] private EnemyHealth[] exitGuards;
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
        public bool CanExtract => router.AllRouted && IsSealed && DefeatedGuards == exitGuards.Length;
        public string StatusLine => !IsSealed ? $"POWER ROUTED {router.RoutedCount}/{router.RelayCount}" :
            $"EVAC {Mathf.CeilToInt(remaining) / 60}:{Mathf.CeilToInt(remaining) % 60:00}  |  GUARDS {DefeatedGuards}/{exitGuards.Length}";
        public string ExtractionHint => !router.AllRouted ? "EXIT LOCKED\nRoute all three power relays." : !IsSealed ?
            "EXIT LOCKED\nSeal the outbreak core at its console first." : "EXIT SHIELDED\nDefeat the exit guards. Reflect the shielded turret's pulse to disable it.";

        private void Update()
        {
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
            if (!router.AllRouted) { game.ShowObjectiveHint("CORE OFFLINE\nRoute all three relays before sealing the core."); return false; }
            IsSealed = true;
            remaining = escapeTime;
            if (sealingBurst != null) sealingBurst.Play();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Phase);
            game.SetSection(5, "05  LAST SIGNAL", "Reach the evacuation gate. Defeat its guards and parry the shielded pulse turret.");
            game.ShowObjectiveHint("CORE SEALED - EVACUATE\nJump the broken route. Phase across the marked gap. Parry the shielded exit turret.");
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
