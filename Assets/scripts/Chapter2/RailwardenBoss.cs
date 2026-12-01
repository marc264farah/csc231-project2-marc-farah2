using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(EnemyHealth))]
    public class RailwardenBoss : MonoBehaviour
    {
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
        private int attacks;
        private float hurtUntil;
        private int facing = -1;

        public bool IsDefeated => health != null && health.IsDefeated;
        public bool IsActive => state != BossState.Dormant && state != BossState.Defeated;
        public bool CanBeDamaged => state == BossState.Exposed;
        public int CurrentHealth => health.CurrentHealth;
        public Vector2 CorePosition => (Vector2)transform.position + new Vector2(coreOffset.x * -facing, coreOffset.y);
        public string Status => state == BossState.Exposed ? "CORE EXPOSED - STRIKE NOW" :
            state == BossState.SweepWarning ? "JUMP - RAIL SWEEP CHARGING" :
            state == BossState.Sweeping ? "RAIL SWEEP - STAY ABOVE THE BEAM" : "PARRY THE AMBER PULSE";

        private void Awake() { health = GetComponent<EnemyHealth>(); }
        private void Start() { ResetEncounter(); }

        private void Update()
        {
            if (!game.CanPlay || IsDefeated) return;
            facing = player.transform.position.x < transform.position.x ? -1 : 1;
            visual.flipX = facing > 0;
            if (frames != null && frames.Length == 6 && state != BossState.Dormant)
            {
                int frame = Time.time < hurtUntil ? 4 : state == BossState.Exposed ? 3 :
                    state == BossState.Recovering ? (Time.time > stateUntil - 1.3f ? 0 : 2) :
                    state == BossState.Charging || state == BossState.SweepWarning ? 1 : 2;
                visual.sprite = frames[frame];
            }
            if (state == BossState.Dormant)
            {
                if (player.transform.position.x >= triggerX)
                {
                    SetBarriers(true);
                    SetState(BossState.Charging, 1.6f);
                }
                return;
            }
            if (state == BossState.Sweeping && sweepBeam.bounds.Intersects(player.GetComponent<Collider2D>().bounds))
                player.TakeDamage(1, sweepBeam.transform.position);
            if (Time.time < stateUntil) return;
            switch (state)
            {
                case BossState.Charging:
                    Vector2 muzzle = (Vector2)transform.position + new Vector2(muzzleOffset.x * -facing, muzzleOffset.y);
                    Vector2 aim = (Vector2)player.transform.position - muzzle;
                    if (aim.x * facing < 0.25f) aim.x = facing * 0.25f;
                    var shot = Instantiate(projectilePrefab, muzzle, Quaternion.identity);
                    shot.Launch(game, aim, 7f, 1, null, this);
                    NeonAudio.Instance?.Play(NeonAudio.Cue.Shot);
                    attacks++;
                    SetState(BossState.Recovering, 1.5f);
                    break;
                case BossState.Recovering:
                    SetState(attacks % 2 == 1 ? BossState.SweepWarning : BossState.Charging, 1.3f);
                    break;
                case BossState.SweepWarning:
                    SetState(BossState.Sweeping, 0.65f);
                    break;
                case BossState.Sweeping:
                    attacks++;
                    SetState(BossState.Recovering, 1.2f);
                    break;
                case BossState.Exposed:
                    SetState(BossState.Charging, 1.5f);
                    break;
            }
        }

        private void SetState(BossState next, float duration)
        {
            state = next;
            stateUntil = Time.time + duration;
            int frame = next == BossState.Charging || next == BossState.SweepWarning ? 1 :
                next == BossState.Recovering || next == BossState.Sweeping ? 2 :
                next == BossState.Exposed ? 3 : next == BossState.Defeated ? 5 : 0;
            if (frames != null && frames.Length > frame) visual.sprite = frames[frame];
            sweepBeam.enabled = next == BossState.SweepWarning || next == BossState.Sweeping;
            sweepBeam.color = next == BossState.Sweeping ? new Color(1f, 0.18f, 0.25f, 0.95f) : new Color(1f, 0.75f, 0.2f, 0.4f);
        }

        public void ReceiveReflection()
        {
            if (!game.CanPlay || !IsActive || IsDefeated) return;
            SetState(BossState.Exposed, 3.2f);
            health.TakeDamage(2);
            player.GetComponent<Subject09Presentation>()?.PlayImpact(CorePosition);
        }

        public void OnHit() { hurtUntil = Time.time + 0.16f; }

        public void OnDefeated()
        {
            SetState(BossState.Defeated, 0f);
            SetBarriers(false);
            if (defeatSparks != null) defeatSparks.Play();
            NeonAudio.Instance?.Play(NeonAudio.Cue.BossDefeat);
            game.ShowObjectiveHint("RAILWARDEN DISABLED\nThe exit is open. Reach the transit gate.");
        }

        public void ResetEncounter()
        {
            if (IsDefeated) return;
            health.RestoreHealth();
            attacks = 0;
            SetBarriers(false);
            // The far gate remains closed until the boss is defeated.
            exitBarrier.enabled = true;
            exitBeam.enabled = true;
            SetState(BossState.Dormant, 0f);
        }

        private void SetBarriers(bool closed)
        {
            entryBarrier.enabled = exitBarrier.enabled = closed;
            entryBeam.enabled = exitBeam.enabled = closed;
        }
    }
}

