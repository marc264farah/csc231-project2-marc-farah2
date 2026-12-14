using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(EnemyHealth))]
    public class RailwardenBoss : MonoBehaviour
    {
        public enum SweepWarningStage { None, BlueOne, BlueTwo, Jump }
        private enum BossState { Dormant, Charging, Recovering, Exposed, SweepWarning, Sweeping, Defeated }
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private TransitProjectile projectilePrefab;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private Collider2D entryBarrier;
        [SerializeField] private Collider2D exitBarrier;
        [SerializeField] private SpriteRenderer entryBeam;
        [SerializeField] private SpriteRenderer exitBeam;
        [SerializeField] private SpriteRenderer sweepBeam;
        [SerializeField] private ParticleSystem defeatSparks;
        [SerializeField] private Vector2 muzzleOffset = new Vector2(-1.95f, 2.98f);
        [SerializeField] private Vector2 coreOffset = new Vector2(-0.1f, 2.15f);
        [SerializeField] private float triggerX = 521f;
        private EnemyHealth health;
        private BossState state;
        private float stateUntil;
        private float hurtUntil;
        private int facing = -1;
        private int followUpHits;
        private bool reflectedHit;
        private bool sweepPending;
        private float stateStarted;

        public bool IsDefeated => health != null && health.IsDefeated;
        private bool introShown;
        public bool IsActive => state != BossState.Dormant && state != BossState.Defeated;
        public bool CanBeDamaged => state == BossState.Exposed && (reflectedHit || followUpHits > 0);
        public int FollowUpHits => followUpHits;
        public int CurrentHealth => health.CurrentHealth;
        public SweepWarningStage WarningStage => state != BossState.SweepWarning ? SweepWarningStage.None :
            Time.time - stateStarted < .75f ? SweepWarningStage.BlueOne :
            Time.time - stateStarted < 1.3f ? SweepWarningStage.BlueTwo : SweepWarningStage.Jump;
        public float WarningRemaining => state == BossState.SweepWarning ? Mathf.Max(0f, stateUntil - Time.time) : 0f;
        public bool IsSweepActive => state == BossState.Sweeping;
        public Vector2 CorePosition => (Vector2)transform.position + new Vector2(coreOffset.x * -facing, coreOffset.y);
        public string Status => state == BossState.Exposed ? (followUpHits == 1 ? "CORE OPEN - 1 STRIKE LEFT" : "CORE OPEN - 2 STRIKES LEFT") :
            state == BossState.SweepWarning ? (Time.time - stateStarted < .75f ? "BLUE 1/2 - GET READY" : Time.time - stateStarted < 1.3f ? "BLUE 2/2 - GET READY" : "JUMP NOW - RED NEXT") :
            state == BossState.Sweeping ? "RAIL SWEEP - STAY ABOVE THE BEAM" : "PARRY THE AMBER PULSE";

        private Vector3 visualRest;
        private bool secondTone, sweepContact;
        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            visualRest = visual.transform.localPosition;
        }
        private void Start() { ResetEncounter(); }

        private void Update()
        {
            if (!game.CanPlay || IsDefeated) return;
            facing = player.transform.position.x < transform.position.x ? -1 : 1;
            visual.flipX = facing > 0;
            if (frames != null && frames.Length == 6 && state != BossState.Dormant)
            {
                int frame = Time.time < hurtUntil ? 4 : state == BossState.Exposed ? 3 :
                    state == BossState.Recovering ? (Time.time - stateStarted < .18f ? 2 : 0) :
                    state == BossState.Charging || state == BossState.SweepWarning ? 1 : 2;
                visual.sprite = frames[frame];
                float recoil = state == BossState.Recovering && sweepPending
                    ? Mathf.Sin(Mathf.Clamp01((Time.time - stateStarted) / .18f) * Mathf.PI) : 0;
                if (visual.transform != transform)
                    visual.transform.localPosition = visualRest - Vector3.right * (facing * .13f * recoil);
                visual.color = state == BossState.Exposed ? new Color(.72f, 1f, 1f) :
                    state == BossState.Charging ? Color.Lerp(Color.white, new Color(1f,.75f,.48f),
                        Mathf.Clamp01(Time.time - stateStarted)) : Color.white;
            }
            if (state == BossState.Dormant)
            {
                if (player.transform.position.x >= triggerX)
                {
                    SetBarriers(true);
                    ExtendSweepToGate();
                    SetState(BossState.Charging, 1.05f);
                    if (!introShown) { introShown = true; game.PlayBossIntro(transform, "THE RAILWARDEN", "Transit enforcement unit  /  line integrity above all"); }
                }
                return;
            }
            if (state == BossState.SweepWarning)
            {
                float elapsed = Time.time - stateStarted;
                if (elapsed >= .75f && !secondTone)
                {
                    secondTone = true;
                    NeonAudio.Instance?.Play(NeonAudio.Cue.BlueTwo);
                }
                sweepBeam.enabled = elapsed < .55f || (elapsed >= .75f && elapsed < 1.3f);
                sweepBeam.color = new Color(.15f, .55f, 1f, .95f);
            }
            if (state == BossState.Sweeping && Time.time < stateUntil && !sweepContact &&
                sweepBeam.bounds.Intersects(player.GetComponent<Collider2D>().bounds))
            {
                sweepContact = true;
                player.TakeDamage(1, sweepBeam.transform.position);
            }
            if (Time.time < stateUntil) return;
            switch (state)
            {
                case BossState.Charging:
                    // At point-blank range the cannon may extend behind the player.
                    // Keep the pulse on the telegraphed side so a frontal parry works.
                    float offset = Mathf.Min(Mathf.Abs(muzzleOffset.x),
                        Mathf.Max(0f, Mathf.Abs(player.transform.position.x - transform.position.x) - .75f));
                    Vector2 muzzle = (Vector2)transform.position + new Vector2(offset * facing, muzzleOffset.y);
                    Vector2 aim = (Vector2)player.transform.position - muzzle;
                    if (aim.x * facing < 0.25f) aim.x = facing * 0.25f;
                    var shot = Instantiate(projectilePrefab, muzzle, Quaternion.identity);
                    shot.Launch(game, aim, 8.2f, 1, null, this);
                    NeonAudio.Instance?.Play(NeonAudio.Cue.Shot);
                    sweepPending = true;
                    SetState(BossState.Recovering, .65f);
                    break;
                case BossState.Recovering:
                    if (sweepPending) { sweepPending = false; SetState(BossState.SweepWarning, 1.65f); }
                    else SetState(BossState.Charging, 1.05f);
                    break;
                case BossState.SweepWarning:
                    SetState(BossState.Sweeping, .18f);
                    break;
                case BossState.Sweeping:
                    SetState(BossState.Recovering, .65f);
                    break;
                case BossState.Exposed:
                    SetState(BossState.Recovering, .35f);
                    break;
            }
        }

        private void SetState(BossState next, float duration)
        {
            state = next;
            if (next == BossState.SweepWarning)
            {
                secondTone = false;
                NeonAudio.Instance?.Play(NeonAudio.Cue.Blue);
            }
            if (next == BossState.Sweeping)
            {
                sweepContact = false;
                NeonAudio.Instance?.Play(NeonAudio.Cue.Sweep);
            }
            if (next == BossState.Dormant || next == BossState.Defeated)
            {
                visual.color = Color.white;
                if (visual.transform != transform) visual.transform.localPosition = visualRest;
            }
            stateStarted = Time.time;
            stateUntil = Time.time + duration;
            int frame = next == BossState.Charging || next == BossState.SweepWarning ? 1 :
                next == BossState.Recovering || next == BossState.Sweeping ? 2 :
                next == BossState.Exposed ? 3 : next == BossState.Defeated ? 5 : 0;
            if (frames != null && frames.Length > frame) visual.sprite = frames[frame];
                float recoil = state == BossState.Recovering && sweepPending
                    ? Mathf.Sin(Mathf.Clamp01((Time.time - stateStarted) / .18f) * Mathf.PI) : 0;
                if (visual.transform != transform)
                    visual.transform.localPosition = visualRest - Vector3.right * (facing * .13f * recoil);
                visual.color = state == BossState.Exposed ? new Color(.72f, 1f, 1f) :
                    state == BossState.Charging ? Color.Lerp(Color.white, new Color(1f,.75f,.48f),
                        Mathf.Clamp01(Time.time - stateStarted)) : Color.white;
            sweepBeam.enabled = next == BossState.SweepWarning || next == BossState.Sweeping;
            sweepBeam.color = next == BossState.Sweeping ? new Color(1f, .08f, .12f, .95f) : new Color(.15f, .55f, 1f, .95f);
        }

        public void ReceiveReflection()
        {
            if (!game.CanPlay || !IsActive || IsDefeated) return;
            followUpHits = 2;
            sweepPending = true;
            SetState(BossState.Exposed, 1.4f);
            reflectedHit = true;
            health.TakeDamage(2);
            reflectedHit = false;
            player.GetComponent<Subject09Presentation>()?.PlayImpact(CorePosition);
        }

        public bool TryAcceptHit(bool bladeStrike = false)
        {
            if (!CanBeDamaged || (!reflectedHit && !bladeStrike)) return false;
            if (!reflectedHit) followUpHits--;
            return true;
        }
        public void OnHit()
        {
            hurtUntil = Time.time + .16f;
            if (!reflectedHit && followUpHits == 0) SetState(BossState.Recovering, .35f);
        }

        public void OnDefeated()
        {
            SetState(BossState.Defeated, 0f);
            foreach (var shot in FindObjectsByType<TransitProjectile>())
                if (shot.FromRailwarden) { shot.gameObject.SetActive(false); Destroy(shot.gameObject); }
            SetBarriers(false);
            if (defeatSparks != null) defeatSparks.Play();
            NeonAudio.Instance?.Play(NeonAudio.Cue.BossDefeat);
            game.ShowObjectiveHint(game.EnemyDefeats >= game.RequiredDefeats ? "RAILWARDEN DISABLED\nThe exit is open. Reach the transit gate." : "RAILWARDEN DISABLED\nDefeat the remaining hostiles to unlock extraction.");
        }

        internal void RestoreEncounter(int hp)
        {
            health.RestoreValue(hp);
            if (IsDefeated) { SetState(BossState.Defeated,0); SetBarriers(false); }
        }
        public void ResetEncounter()
        {
            if (IsDefeated) return;
            // Retrying resets the attack sequence, while damage persists until the chapter is reloaded.
            followUpHits = 0; sweepPending = reflectedHit = false;
            SetBarriers(false);
            // The far gate remains closed until the boss is defeated.
            exitBarrier.enabled = true;
            exitBeam.enabled = true;
            SetState(BossState.Dormant, 0f);
        }

        // Detection is unchanged (triggerX). Once engaged, the floor sweep reaches all
        // the way back to the entry gate, so there is no pocket out of its range.
        private bool sweepExtended;
        private void ExtendSweepToGate()
        {
            if (sweepExtended || sweepBeam == null || sweepBeam.sprite == null || entryBarrier == null) return;
            sweepExtended = true;
            // Span the whole arena floor, gate to gate, so there is no safe corner by
            // the entrance once the fight starts. The beam is a flipbook whose frames are
            // drawn at different lengths, so its width is locked rather than scaled once.
            Transform t = sweepBeam.transform;
            float left = entryBarrier.transform.position.x + .45f;
            float right = exitBarrier != null ? exitBarrier.transform.position.x - .45f : t.position.x + sweepBeam.sprite.bounds.max.x * Mathf.Abs(t.lossyScale.x);
            float width = right - left;
            if (width <= 1f) return;
            var flipbook = sweepBeam.GetComponent<AnimatedWorldSprite>();
            if (flipbook != null) flipbook.LockWidth(width);
            else
            {
                Vector3 localScale = t.localScale;
                localScale.x *= width / Mathf.Max(.001f, sweepBeam.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x));
                t.localScale = localScale;
            }
            float scale = Mathf.Abs(t.lossyScale.x);
            t.position = new Vector3((left + right) * .5f - sweepBeam.sprite.bounds.center.x * scale, t.position.y, t.position.z);
        }

        private void SetBarriers(bool closed)
        {
            entryBarrier.enabled = exitBarrier.enabled = closed;
            entryBeam.enabled = exitBeam.enabled = closed;
        }
    }
}


