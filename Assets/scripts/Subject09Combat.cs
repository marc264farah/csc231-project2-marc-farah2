using System.Collections.Generic;
using UnityEngine;

namespace NeonVeil
{
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(Subject09Controller))]
    public class Subject09Combat : MonoBehaviour
    {
        [SerializeField] private Subject09Presentation presentation;
        [SerializeField] private LayerMask enemyLayers = 1;
        [SerializeField] private LayerMask obstacleLayers = 1;

        [Header("Blade")]
        [SerializeField, Min(1)] private int bladeDamage = 1;
        [SerializeField, Min(0.1f)] private float bladeReach = 1.55f;
        [SerializeField, Min(.36f)] private float bladeDelay = .36f;
        [SerializeField, Range(.05f, .25f)] private float attackBuffer = .14f;

        [Header("Phase Strike")]
        [SerializeField, Min(1)] private int phaseDamage = 2;
        [SerializeField, Min(1f)] private float phaseSpeed = 19f;
        [SerializeField, Min(0.02f)] private float phaseDuration = .22f;
        [SerializeField, Min(.25f)] private float phaseCooldown = 2.5f;

        private Subject09Controller player;
        private Rigidbody2D body;
        private ChapterGame game;
        private SideSwordSlash sword;
        private readonly HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();
        private readonly Collider2D[] enemies = new Collider2D[16];
        private readonly List<Collider2D> struck = new List<Collider2D>();
        private const float BladeGlowReach = 1.15f;
        private bool sweepStarted;
        private Vector2 sweepGrip;
        private float sweepAngle;
        private readonly RaycastHit2D[] obstacles = new RaycastHit2D[8];
        private float nextBlade;
        private float nextPhase;
        private float swingStartedAt;
        private float swingDuration;
        private float queuedUntil = -1f;
        private bool bladeActive;
        private bool airAttackUsed;
        private bool groundedLastFrame;

        public bool IsAttacking => bladeActive && Time.time < nextBlade;
        public float BladeReach => bladeReach;
        public float PhaseRemaining => Mathf.Max(0f, nextPhase - Time.time);
        public float PhaseReach => phaseSpeed * phaseDuration;
        public float PhaseSpeed => phaseSpeed;
        public int ComboStep => IsAttacking ? 1 : 0;
        public bool HasBufferedAttack => queuedUntil >= Time.time;
        public float SwingProgress => swingDuration > 0 ? Mathf.Clamp01((Time.time - swingStartedAt) / swingDuration) : 1;
        public bool AirAttackUsed => airAttackUsed;

        private void Awake()
        {
            player = GetComponent<Subject09Controller>();
            body = GetComponent<Rigidbody2D>();
            game = FindAnyObjectByType<ChapterGame>();
            sword = GetComponent<SideSwordSlash>();
        }

        // Attacks can start and resolve while moving; air attacks still have one use per jump.
        private bool CanAct => game != null && game.CanPlay && !player.IsDead && !player.IsPhasing
            && GetComponent<ResonanceBreak>()?.IsCharging != true
            && GetComponent<EnergyParry>()?.IsBusy != true && presentation?.IsHurtAction != true;
        private bool CanStartSlash => CanAct && (player.IsGrounded || !airAttackUsed);

        private void TrackAirAttack()
        {
            if (player.IsGrounded)
            {
                if (!groundedLastFrame) airAttackUsed = false;
            }
            else if (IsAttacking)
            {
                // A grounded cut carried off an edge or into a jump uses the same one air attack.
                airAttackUsed = true;
            }
            groundedLastFrame = player.IsGrounded;
        }

        private void Update()
        {
            TrackAirAttack();
            if (bladeActive && Time.time >= nextBlade) bladeActive = false;
            if (!CanAct)
            {
                queuedUntil = -1f;
                if (game != null && game.CanPlay && (player.IsDead || player.IsPhasing || presentation?.IsHurtAction == true))
                    CancelAttackChain();
                return;
            }
            // Airborne input is never saved for a later landing or cooldown expiry.
            if (!player.IsGrounded) queuedUntil = -1f;
            if (queuedUntil >= Time.time && Time.time >= nextBlade && CanStartSlash) BeginSlash();
            else if (queuedUntil < Time.time) queuedUntil = -1f;
        }

        public void TryAttack()
        {
            TrackAirAttack();
            if (!CanAct) return;
            if (Time.time < nextBlade)
            {
                // One late click may repeat the same slash while grounded, including while moving.
                if (player.IsGrounded && nextBlade - Time.time <= attackBuffer)
                    queuedUntil = nextBlade + .12f;
                return;
            }
            if (CanStartSlash) BeginSlash();
        }

        private void BeginSlash()
        {
            swingDuration = Mathf.Max(.36f, bladeDelay);
            swingStartedAt = Time.time;
            nextBlade = Time.time + swingDuration;
            bladeActive = true;
            if (!player.IsGrounded) airAttackUsed = true;
            queuedUntil = -1f;
            damagedEnemies.Clear();
            sweepStarted = false;
            presentation?.PlayAttack(0, swingDuration);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Attack);
        }

        private void LateUpdate()
        {
            if (!bladeActive || !CanAct || !IsAttacking || presentation?.IsAttackAction != true) return;
            float progress = SwingProgress;
            if (progress < .22f || progress > .78f) return;
            DamageEnemies(bladeReach, 1.5f, bladeDamage, true);
        }

        public void TryPhase()
        {
            if (GetComponent<ResonanceBreak>()?.IsCharging == true || GetComponent<EnergyParry>()?.IsBusy == true
                || GetComponent<PlayerShield>()?.IsBusy == true
                || Time.time < nextPhase || !player.BeginPhase(phaseSpeed, phaseDuration)) return;
            CancelAttackChain();
            nextPhase = Time.time + phaseCooldown;
            damagedEnemies.Clear();
            presentation?.PlayPhase();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Phase);
        }

        public void CheckPhaseHit(float travel) => DamageEnemies(travel + .55f, 1.45f, phaseDamage);

        public void ScalePhaseCooldown(float factor) { phaseCooldown = Mathf.Max(.25f, phaseCooldown * Mathf.Clamp(factor, .3f, 1f)); }

        public void RefreshPhaseCooldown()
        {
            if (player == null || player.IsDead || game == null || !game.CanPlay) return;
            nextPhase = Time.time;
        }

        public void RefundPhaseCooldown(float seconds)
        {
            if (player == null || player.IsDead || game == null || !game.CanPlay || seconds <= 0) return;
            nextPhase = Mathf.Max(Time.time, nextPhase - seconds);
        }

        public void CancelAttackChain()
        {
            // Input can cancel a ground-started cut on the very first airborne frame,
            // before this component's Update has recorded it. Count it before clearing.
            TrackAirAttack();
            bladeActive = false;
            queuedUntil = -1f;
            // Dash, parry and hurt cancellation must not grant another slash before landing.
        }

        private void DamageEnemies(float reach, float height, int damage, bool bladeStrike = false)
        {
            Vector2 origin = body.position;
            Vector2 center = origin + Vector2.right * (reach * .5f * player.Facing);
            var filter = new ContactFilter2D();
            filter.SetLayerMask(enemyLayers);
            filter.useTriggers = true;
            struck.Clear();
            if (bladeStrike && sword != null)
            {
                if (!sword.TryGetBladeSegment(out Vector2 grip, out Vector2 tip)) return;
                // The hit area is the whole visible blade, glow included, swept from where
                // it was on the previous tick: the slash jumps tens of degrees between
                // painted frames, and everything the arc passed through is struck.
                Vector2 axis = tip - grip;
                float length = axis.magnitude * BladeGlowReach;
                float angle = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;
                float fromAngle = sweepStarted ? sweepAngle : angle;
                Vector2 fromGrip = sweepStarted ? sweepGrip : grip;
                int steps = 1 + Mathf.CeilToInt(Mathf.Abs(Mathf.DeltaAngle(fromAngle, angle)) / 12f);
                sweepStarted = true; sweepAngle = angle; sweepGrip = grip;
                for (int s = 1; s <= steps; s++)
                {
                    float t = (float)s / steps, a = Mathf.LerpAngle(fromAngle, angle, t);
                    Vector2 g = Vector2.Lerp(fromGrip, grip, t), direction = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    int found = Physics2D.OverlapCapsule(g + direction * (length * .5f), new Vector2(length + .2f, .42f),
                        CapsuleDirection2D.Horizontal, a, filter, enemies);
                    for (int i = 0; i < found; i++) if (!struck.Contains(enemies[i])) struck.Add(enemies[i]);
                }
            }
            else
            {
                int found = Physics2D.OverlapBox(center, new Vector2(reach, height), 0, filter, enemies);
                for (int i = 0; i < found; i++) struck.Add(enemies[i]);
            }
            bool hit = false;
            for (int i = 0; i < struck.Count; i++)
            {
                EnemyHealth enemy = struck[i].GetComponentInParent<EnemyHealth>();
                if (enemy == null || enemy.IsDefeated || damagedEnemies.Contains(enemy)) continue;
                Vector2 target = struck[i].bounds.center;
                if (IsBlocked(origin, target)) continue;
                damagedEnemies.Add(enemy);
                int before = enemy.CurrentHealth;
                enemy.TakeDamage(damage, bladeStrike);
                if (enemy.CurrentHealth >= before) continue;
                hit = true;
                presentation?.PlayImpact(target);
            }
            if (hit && bladeStrike)
            {
                NeonAudio.Instance?.PlayBladeImpact(false);
                game?.HitStop(.045f);
                FollowCamera2D.Shake(.06f, .1f);
            }
            else if (hit) FollowCamera2D.Shake(.12f, .16f);
        }

        private bool IsBlocked(Vector2 origin, Vector2 target)
        {
            Vector2 direction = target - origin;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(obstacleLayers);
            filter.useTriggers = false;
            return Physics2D.Raycast(origin, direction.normalized, filter, obstacles, direction.magnitude) > 0;
        }

        public void ResetCombat()
        {
            GetComponent<EnergyParry>()?.ResetGuard();
            GetComponent<ResonanceBreak>()?.ResetCharge();
            GetComponent<PlayerShield>()?.ResetShield();
            CancelAttackChain();
            nextBlade = nextPhase = 0;
            airAttackUsed = false;
            groundedLastFrame = player != null && player.IsGrounded;
            damagedEnemies.Clear();
        }
    }
}
