using UnityEngine;
using System.Linq;

namespace NeonVeil
{
    [RequireComponent(typeof(EnemyHealth), typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class VeilheartBoss : MonoBehaviour
    {
        private enum State { Dormant, PhaseShift, Charging, RakeWarning, Raking, RuptureWarning, Rupture, Recovery, Cracked, Exposed, Defeated }
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private CoreEscape core;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private Sprite[] phaseTwoFrames = new Sprite[0];
        [SerializeField] private Vector3 phaseTwoScale = Vector3.one;
        private Vector3 firstPhaseScale;
        [SerializeField] private TransitProjectile projectile;
        [SerializeField] private Sprite[] shotFrames;
        [SerializeField] private SpriteRenderer ruptureArt;
        [SerializeField] private SpriteRenderer heartHalo;
        private MaterialPropertyBlock ringProperties;
        [SerializeField] private Sprite[] ruptureFrames;
        [SerializeField] private Collider2D entryBarrier;
        [SerializeField] private SpriteRenderer entryBeam;
        private EnemyHealth health;
        private State state;
        private float until, started, hurtUntil;
        private int strikesLeft, facing = -1;
        private bool dealtHit;
        private bool secondPhase, phaseChangePending;
        private float stateDuration;
        private Vector2 rupturePosition;
        public bool ArenaReached { get; private set; }
        public bool IsDefeated => health != null && health.IsDefeated;
        public bool IsActive => state != State.Dormant && state != State.Defeated;
        public int CurrentHealth => health.CurrentHealth;
        public int Phase => secondPhase ? 2 : 1;
        public float AttackSpeed => secondPhase ? 2f : 1f;
        private bool HasTransformedArt => phaseTwoFrames != null && phaseTwoFrames.Length == 6;
        private Sprite[] ActiveFrames => secondPhase && HasTransformedArt ? phaseTwoFrames : frames;
        public Vector2 CorePosition => (Vector2)transform.position + Vector2.up * 1.9f;
        public string Status => state == State.PhaseShift ? "PHASE 2 - TRANSFORMING: HEALTH RESTORED" : state == State.Cracked ? "SHIELD CRACKED - RELEASE RESONANCE NEAR THE CORE" :
            state == State.Exposed ? $"CORE OPEN - {strikesLeft} SWORD STRIKES LEFT" :
            state == State.RakeWarning || state == State.Raking ? "SCYTHE SWEEP - KEEP YOUR DISTANCE" :
            state == State.RuptureWarning || state == State.Rupture ? "GROUND RUPTURE - JUMP OR MOVE OFF THE MARK" :
            "FACE THE CYAN SHOT AND PARRY [RMB]";
        private bool IsOffensiveState(State value) => value == State.Charging || value == State.RakeWarning || value == State.Raking || value == State.RuptureWarning || value == State.Rupture || value == State.Recovery;

        private void Awake() { health = GetComponent<EnemyHealth>(); firstPhaseScale = visual.transform.localScale; }
        private void Start()
        {
            Physics2D.IgnoreCollision(GetComponent<Collider2D>(), player.GetComponent<Collider2D>());
            ResetEncounter();
        }
        private void Update()
        {
            if (!game.CanPlay || IsDefeated) return;
            if (state == State.Dormant)
            {
                entryBarrier.enabled = entryBeam.enabled = !core.CanFaceBoss;
                if (core.CanFaceBoss && player.transform.position.x >= 629f)
                {
                    ArenaReached = true;
                    game.SetSection(6, "06  VEILHEART SOVEREIGN", "Parry its cyan shot. Release Resonance near its cracked shield, then slash the core.");
                    game.ActivateCheckpoint(6, new Vector2(631, .95f));
                    game.ShowObjectiveHint("VEILHEART SOVEREIGN\nParry the cyan shot, release a charged Resonance Break nearby, then use your sword.");
                    entryBarrier.enabled = true; entryBeam.enabled = true;
                    if (phaseChangePending && !secondPhase) BeginSecondPhase();
                    else Change(State.Charging, 1.25f);
                }
                return;
            }
            if (state != State.Raking && Mathf.Abs(player.transform.position.x - transform.position.x) > .4f)
                facing = player.transform.position.x < transform.position.x ? -1 : 1;
            visual.flipX = facing < 0;
            heartHalo.color = state == State.Cracked ? new Color(1f, .65f, .15f, .7f) : state == State.Exposed ? new Color(.35f, 1f, 1f, .9f) : secondPhase ? new Color(.95f, .3f, 1f, .5f + Mathf.Sin(Time.time * (state == State.PhaseShift ? 22f : 9f)) * .2f) : new Color(.35f, 1f, 1f, .28f + Mathf.Sin(Time.time * 3) * .08f);
            CropRing(heartHalo);
            int pose = Time.time < hurtUntil ? 4 : state == State.Exposed || state == State.Cracked ? 3 :
                state == State.PhaseShift || state == State.Charging || state == State.RakeWarning || state == State.RuptureWarning ? 1 : state == State.Raking ? 2 : 0;
            ApplyPose(pose);
            if (state == State.Raking && !dealtHit)
            {
                var bounds = new Bounds(transform.position + new Vector3(facing * 1.9f, 1.2f, 0), new Vector3(3.8f, 1.25f, 1));
                if (bounds.Intersects(player.GetComponent<Collider2D>().bounds)) { dealtHit = true; player.TakeDamage(1, transform.position); }
            }
            if (state == State.RuptureWarning || state == State.Rupture)
            {
                bool burst = state == State.Rupture;
                ruptureArt.sprite = ruptureFrames[Mathf.Clamp((int)((Time.time - started) * 14 * AttackSpeed), 0, ruptureFrames.Length - 1)];
                CropRing(ruptureArt);
                ruptureArt.color = burst ? new Color(1f, .35f, .6f, .95f) : new Color(1f, .7f, .1f, .5f + .3f * Mathf.Sin(Time.time * 18));
                if (burst && !dealtHit && new Bounds(rupturePosition + Vector2.up * .45f, new Vector3(2.5f, .9f, 1)).Intersects(player.GetComponent<Collider2D>().bounds))
                { dealtHit = true; player.TakeDamage(1, rupturePosition); }
            }
            if (Time.time < until) return;
            switch (state)
            {
                case State.PhaseShift: Change(State.Charging, 1.1f); break;
                case State.Charging:
                    Vector2 muzzle = CorePosition + Vector2.right * facing * 1.05f;
                    var shot = Instantiate(projectile, muzzle, Quaternion.identity);
                    shot.SetAppearance(shotFrames, .85f, .7f, new Color(.35f, .9f, 1f));
                    shot.LaunchFromCoreBoss(game, (Vector2)player.transform.position - muzzle, secondPhase ? 8.2f : 5.8f, this);
                    NeonAudio.Instance?.Play(NeonAudio.Cue.Shot);
                    Change(State.RakeWarning, .85f); break;
                case State.RakeWarning: Change(State.Raking, .25f); break;
                case State.Raking:
                    rupturePosition = new Vector2(Mathf.Clamp(player.transform.position.x, 630, 645), .12f);
                    ruptureArt.transform.position = rupturePosition;
                    Change(State.RuptureWarning, .9f); break;
                case State.RuptureWarning: Change(State.Rupture, .24f); break;
                case State.Rupture: Change(State.Recovery, .65f); break;
                case State.Exposed: FinishOpening(); break;
                case State.Cracked: Change(State.Recovery, .65f); break;
                case State.Recovery: Change(State.Charging, 1.1f); break;
            }
        }
        private void Change(State next, float duration)
        {
            state = next; started = Time.time;
            stateDuration = IsOffensiveState(next) ? duration / AttackSpeed : duration;
            until = Time.time + stateDuration; dealtHit = false;
            ruptureArt.enabled = next == State.Rupture || next == State.RuptureWarning;
        }
        public void ReceiveReflection()
        {
            if (!game.CanPlay || !IsActive || IsDefeated || state == State.Exposed || state == State.PhaseShift) return;
            Change(State.Cracked, 6f);
            player.GetComponent<Subject09Presentation>()?.PlayImpact(CorePosition);
        }
        public void ReceiveResonance()
        {
            if (!game.CanPlay || state != State.Cracked || IsDefeated) return;
            strikesLeft = 4; Change(State.Exposed, 3.6f);
            player.GetComponent<Subject09Presentation>()?.PlayImpact(CorePosition);
        }
        public bool TryAcceptHit(bool bladeStrike)
        {
            if (!game.CanPlay || state != State.Exposed || strikesLeft <= 0 || !bladeStrike) return false;
            strikesLeft--; return true;
        }
        public void OnHit()
        {
            hurtUntil = Time.time + .13f;
            if (!secondPhase && CurrentHealth <= 6) phaseChangePending = true;
            // Let the player finish the opening they already earned before switching phases.
            if (strikesLeft == 0 && !IsDefeated) FinishOpening();
        }
        private void FinishOpening()
        {
            if (phaseChangePending && !secondPhase)
            {
                BeginSecondPhase();
            }
            else Change(State.Recovery, .65f);
        }
        private void BeginSecondPhase()
        {
            if (secondPhase) return;
            secondPhase = true; phaseChangePending = false;
            health.RestoreHealth();
            Change(State.PhaseShift, 1.2f);
            ApplyPose(1);
            player.GetComponent<Subject09Presentation>()?.PlayImpact(CorePosition);
        }
        private void ApplyPose(int pose)
        {
            var active = ActiveFrames;
            if (active == null || active.Length <= pose || active[pose] == null) return;
            visual.sprite = active[pose];
            visual.transform.localScale = secondPhase && HasTransformedArt ? phaseTwoScale : firstPhaseScale;
            float feet = -visual.sprite.vertices.Min(v => v.y) * visual.transform.localScale.y;
            float lunge = state == State.Raking ? facing * Mathf.Sin(Mathf.Clamp01((Time.time - started) / stateDuration) * Mathf.PI) * .65f : 0;
            visual.transform.localPosition = new Vector3(lunge, feet, 0);
        }
        private void CropRing(SpriteRenderer ring)
        {
            if (ringProperties == null) ringProperties = new MaterialPropertyBlock();
            var r = ring.sprite.textureRect; var t = ring.sprite.texture;
            ring.GetPropertyBlock(ringProperties);
            ringProperties.SetVector("_UVRect", new Vector4(r.x/t.width, r.y/t.height, r.width/t.width, r.height/t.height));
            ring.SetPropertyBlock(ringProperties);
        }
        public void OnDefeated()
        {
            heartHalo.enabled = false;
            Change(State.Defeated, 0); entryBarrier.enabled = false; entryBeam.enabled = false;
            ApplyPose(5);
            NeonAudio.Instance?.Play(NeonAudio.Cue.BossDefeat);
            player.GetComponent<Subject09Presentation>()?.PlayImpact(CorePosition);
            game.ShowObjectiveHint("VEILHEART DESTROYED\nThe evacuation gate is open. Leave the core behind.");
        }
        public void ResetEncounter()
        {
            entryBarrier.enabled = entryBeam.enabled = false;
            if (IsDefeated) return;
            heartHalo.enabled = true; CropRing(heartHalo);
            strikesLeft = 0; hurtUntil = 0; facing = -1;
            // Phase two stays latched after its heal, even when its health is above half.
            phaseChangePending = !secondPhase && CurrentHealth <= 6;
            Change(State.Dormant, 0);
            ApplyPose(0);
        }
    }
}
