using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonVeil
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public class Subject09Controller : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private ChapterGame game;
        [SerializeField] private Transform visual;
        [SerializeField] private Subject09Presentation presentation;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 7.2f;
        [SerializeField, Min(0f)] private float acceleration = 45f;
        [SerializeField, Min(0f)] private float jumpSpeed = 12f;
        [SerializeField, Min(0f)] private float coyoteTime = 0.1f;
        [SerializeField, Min(0f)] private float jumpBuffer = 0.12f;
        [SerializeField, Min(0f)] private float maximumFallSpeed = 20f;
        [SerializeField] private LayerMask groundLayers = 1;
        [SerializeField] private float fallLimit = -9f;

        [Header("Health")]
        [SerializeField, Min(1)] private int maximumHealth = 4;
        [SerializeField, Min(0f)] private float immunityTime = 0.9f;
        [SerializeField, Min(0f)] private float knockbackSpeed = 5f;

        private Rigidbody2D body;
        private CapsuleCollider2D bodyCollider;
        private Subject09Combat combat;
        private InputActionMap playerActions;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction attackAction;
        private InputAction phaseAction;
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
        private float groundedUntil = -1f;
        private float jumpQueuedUntil = -1f;
        private float invulnerableUntil = -1f;
        private float knockbackUntil = -1f;
        private float phaseUntil = -1f;
        private float phaseSpeed;
        private float knockbackDirection;
        private float moveInput;
        private float previousVerticalVelocity;
        private bool jumpHeld;
        private float speedBoostUntil;
        private MovingTransitPlatform ridingPlatform;

        [Header("Wall jump")]
        [SerializeField] private bool wallJumpEnabled = true;
        [SerializeField, Min(0f)] private float wallSlideSpeed = 2.4f;
        [SerializeField, Min(0f)] private float wallCoyoteTime = .1f;
        private float wallContactUntil = -1f;
        private float wallJumpLockUntil = -1f;
        private int lastWallSide;
        private static bool wallHintShown;

        public bool IsGrounded { get; private set; }
        internal LayerMask GroundLayers => groundLayers;
        internal float FallLimit => fallLimit;
        // True once the player is past saving: no steering, Phase dash or wall kick
        // left to him reaches ground before the fall boundary.
        public bool FallingToDeath { get; private set; }

        private bool LethalFallAhead()
        {
            // The flail plays only once nothing can save the fall any more: steering
            // hard either way (or letting go), a Phase dash either way when it is ready,
            // and a wall kick where wall jumping is unlocked must all miss every surface
            // he could land on before the fall limit. Simulated with his own capsule
            // (slightly slimmer, so a wall he touches is not a hit) so ledge corners
            // count the way the physics treats them.
            Vector2 velocity = body.linearVelocity;
            if (IsDead || IsPhasing || velocity.y > -1f) return false;
            if (Time.time < nextLethalCheck) return false;
            nextLethalCheck = Time.time + .05f;
            Bounds bounds = bodyCollider.bounds;
            Vector2 size = new Vector2(bounds.size.x * .85f, bounds.size.y * .9f);
            Vector2 centre = bounds.center;
            if (Physics2D.CapsuleCast(centre, size, bodyCollider.direction, 0f, Vector2.down, centre.y - fallLimit + 1f, groundLayers))
                return false;
            float dash = combat != null && combat.PhaseRemaining <= 0f ? combat.PhaseReach : 0f;
            for (int steer = -1; steer <= 1; steer++)
            {
                if (CanStillLand(centre, size, velocity, steer)) return false;
                if (dash <= 0f || steer == 0) continue;
                // Phase: a level dash, then he drops from rest carrying the dash speed.
                RaycastHit2D wall = Physics2D.CapsuleCast(centre, size, bodyCollider.direction, 0f, Vector2.right * steer, dash, groundLayers);
                Vector2 after = centre + Vector2.right * (steer * (wall ? Mathf.Max(0f, wall.distance - .02f) : dash));
                if (CanStillLand(after, size, new Vector2(steer * combat.PhaseSpeed, 0f), steer)) return false;
            }
            return true;
        }

        private bool CanStillLand(Vector2 centre, Vector2 size, Vector2 velocity, int steer)
        {
            float gravity = Physics2D.gravity.y * body.gravityScale;
            const float step = .05f;
            for (int i = 0; i < 80 && centre.y - size.y * .5f > fallLimit; i++)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, steer * NormalMoveSpeed, acceleration * step);
                velocity.y = Mathf.Max(velocity.y + gravity * step, -maximumFallSpeed);
                Vector2 move = velocity * step;
                float distance = move.magnitude;
                if (distance < .0001f) continue;
                RaycastHit2D hit = Physics2D.CapsuleCast(centre, size, bodyCollider.direction, 0f, move / distance, distance, groundLayers);
                if (!hit) { centre += move; continue; }
                if (hit.normal.y > .5f) return true;                        // a surface he lands on
                centre = hit.centroid + hit.normal * .02f;
                if (WallJumpUnlocked && Mathf.Abs(hit.normal.x) > .7f && LedgeWithinKick(hit)) return true;
                // A ledge corner or a wall: slide along it, keeping the steering.
                float into = Vector2.Dot(velocity, hit.normal);
                if (into < 0f) velocity -= into * hit.normal;
            }
            return false;
        }

        // A wall kick lifts him about 2.2 units; a ledge top that close above the
        // wall contact can still be reached.
        private bool LedgeWithinKick(RaycastHit2D wall)
        {
            Vector2 above = wall.point - wall.normal * .3f + Vector2.up * 2.4f;
            RaycastHit2D top = Physics2D.Raycast(above, Vector2.down, 2.6f, groundLayers);
            return top && top.normal.y > .5f;
        }
        private float nextLethalCheck;
        private int rollDirection;
        private const float RollSpeed = 7.5f;
        public int Facing { get; private set; } = 1;
        public int CurrentHealth { get; private set; }
        public int MaximumHealth => maximumHealth;
        public bool IsDead => CurrentHealth == 0;
        public bool IsPhasing => Time.time < phaseUntil;
        public float SpeedBoostRemaining => Mathf.Max(0f, speedBoostUntil - Time.time);
        public float NormalMoveSpeed => moveSpeed * (SpeedBoostRemaining > 0f ? 1.25f : game.EvacuationSprint ? 1.2f : 1f);

        public bool ApplySpeedBoost()
        {
            if (!game.CanPlay || IsDead || SpeedBoostRemaining > 0f) return false;
            speedBoostUntil = Time.time + 4f;
            return true;
        }

        // Suit upgrades raise the cap for this chapter; called once before play starts.
        public void AddMaximumHealth(int amount)
        {
            if (amount <= 0) return;
            maximumHealth += amount;
            CurrentHealth = maximumHealth;
        }

        public bool RestoreHealth(int amount)
        {
            if (IsDead || amount <= 0 || CurrentHealth >= maximumHealth) return false;
            CurrentHealth = Mathf.Min(maximumHealth, CurrentHealth + amount);
            return true;
        }


        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            combat = GetComponent<Subject09Combat>();
            CurrentHealth = maximumHealth;
            if (fallLimit < -30f)
            {
                Debug.LogWarning("Fall boundary is outside this level; using -9.", this);
                fallLimit = -9f;
            }
            if (inputActions == null)
            {
                Debug.LogError("Assign the chapter input actions to Subject 09.", this);
                enabled = false;
                return;
            }

            playerActions = inputActions.FindActionMap("Player", true);
            moveAction = playerActions.FindAction("Move", true);
            jumpAction = playerActions.FindAction("Jump", true);
            attackAction = playerActions.FindAction("Attack", true);
            phaseAction = playerActions.FindAction("Phase", true);
        }

        private void OnEnable()
        {
            playerActions?.Enable();
        }

        private void OnDisable()
        {
            playerActions?.Disable();
            ClearInput();
        }

        private void Update()
        {
            if (!game.CanPlay || IsDead)
            {
                ClearInput();
                return;
            }
            // Every chapter shares one action asset, and a scene being unloaded disables
            // its actions in OnDisable; if that lands after this scene enabled them, the
            // player would be left without controls. Re-enable rather than stay stuck.
            if (playerActions != null)
                foreach (InputAction action in playerActions)
                    if (!action.enabled) { playerActions.Enable(); break; }

            moveInput = moveAction.ReadValue<float>();
            jumpHeld = jumpAction.Held();
            if (jumpAction.Press())
                jumpQueuedUntil = Time.time + jumpBuffer;

            if (!IsPhasing && Time.time >= wallJumpLockUntil && Mathf.Abs(moveInput) > 0.01f && presentation?.IsRolling != true)
                Face(moveInput > 0 ? 1 : -1);

            if (phaseAction.Press())
                combat.TryPhase();
            if (attackAction.Press())
                combat.TryAttack();

            bool groundFarBelow = !Physics2D.Raycast(body.position, Vector2.down, 2.6f, groundLayers);
            FallingToDeath = IsGrounded || IsPhasing ? false : FallingToDeath || LethalFallAhead();
            presentation?.SetMovement(body.linearVelocity.x, IsGrounded, body.position.y, body.linearVelocity.y, groundFarBelow, moveInput, FallingToDeath);
        }

        private void FixedUpdate()
        {
            if (!game.CanPlay || IsDead)
                return;

            if (body.position.y < fallLimit)
            {
                Die(true);
                return;
            }

            if (ridingPlatform != null && IsGrounded)
                body.position += Vector2.right * ridingPlatform.Delta.x;
            bool wasGrounded = IsGrounded;
            CheckGround();
            if (IsGrounded)
            {
                groundedUntil = Time.time + coyoteTime;
                if (!wasGrounded && previousVerticalVelocity < -2f)
                {
                    float impact = Mathf.InverseLerp(2f, 14f, -previousVerticalVelocity);
                    NeonAudio.Instance?.Play(NeonAudio.Cue.Land, Mathf.Lerp(.32f, 1f, impact));
                    presentation?.PlayLanding(body.position, impact, Mathf.Abs(moveInput) > .1f || Mathf.Abs(body.linearVelocity.x) > 2.5f, -previousVerticalVelocity);
                }
            }

            Vector2 velocity = body.linearVelocity;
            previousVerticalVelocity = velocity.y;
            if (IsPhasing)
            {
                MovePhase();
                return;
            }

            if (Time.time < knockbackUntil)
            {
                body.linearVelocity = new Vector2(knockbackDirection * knockbackSpeed, velocity.y);
                return;
            }

            if (Time.time >= wallJumpLockUntil)
                velocity.x = Mathf.MoveTowards(velocity.x, moveInput * NormalMoveSpeed, acceleration * Time.fixedDeltaTime);
            // A landing roll carries him on the way he was running.
            if (presentation != null && presentation.IsRolling && IsGrounded)
            {
                if (rollDirection == 0) rollDirection = Facing;
                velocity.x = rollDirection * Mathf.Max(rollDirection * velocity.x, RollSpeed);
            }
            else rollDirection = 0;
            if (jumpQueuedUntil >= Time.time && groundedUntil >= Time.time)
            {
                float platformVerticalSpeed = ridingPlatform != null ? ridingPlatform.Delta.y / Time.fixedDeltaTime : 0f;
                ridingPlatform = null;
                velocity.y = jumpSpeed + Mathf.Max(0f, platformVerticalSpeed);
                jumpQueuedUntil = -1f;
                groundedUntil = -1f;
                IsGrounded = false;
                presentation?.BeginJump(body.position.y);
                NeonAudio.Instance?.Play(NeonAudio.Cue.Jump);
            }
            else if (WallJumpUnlocked && !IsGrounded)
                WallMovement(ref velocity);

            if (!jumpHeld && velocity.y > 0f)
                velocity.y = Mathf.MoveTowards(velocity.y, 0f, 35f * Time.fixedDeltaTime);

            velocity.y = Mathf.Max(velocity.y, -maximumFallSpeed);
            body.linearVelocity = velocity;
        }

        // Wall jump (Chapter 2 onward): slide slowly while pressing into a wall,
        // then jump away from it. Control is briefly locked so the push-off carries.
        private bool WallJumpUnlocked => wallJumpEnabled && game.LevelIndex >= 1;

        private void WallMovement(ref Vector2 velocity)
        {
            int wall = TouchingWall();
            if (wall != 0)
            {
                lastWallSide = wall;
                if (!wallHintShown && moveInput * wall > .1f)
                {
                    wallHintShown = true;
                    game.ShowObjectiveHint("WALL JUMP\nHold toward a wall to slide, then press Jump to kick off.");
                }
                wallContactUntil = Time.time + wallCoyoteTime;
                if (moveInput * wall > .1f && velocity.y < -wallSlideSpeed)
                    velocity.y = -wallSlideSpeed;
            }
            if (jumpQueuedUntil < Time.time || Time.time > wallContactUntil) return;
            velocity = new Vector2(-lastWallSide * moveSpeed * 1.1f, jumpSpeed * .95f);
            jumpQueuedUntil = -1f;
            wallContactUntil = -1f;
            wallJumpLockUntil = Time.time + .16f;
            Face(-lastWallSide);
            presentation?.BeginJump(body.position.y);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Jump);
        }

        private int TouchingWall()
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(groundLayers);
            filter.useTriggers = false;
            for (int side = -1; side <= 1; side += 2)
            {
                int count = bodyCollider.Cast(Vector2.right * side, filter, groundHits, .06f);
                for (int i = 0; i < count; i++)
                    if (groundHits[i].normal.x * side < -.7f && groundHits[i].collider.GetComponent<MovingTransitPlatform>() == null)
                        return side;
            }
            return 0;
        }

        private void Face(int direction)
        {
            Facing = direction;
            if (visual != null)
                visual.localScale = new Vector3(Facing, 1f, 1f);
        }

        private void CheckGround()
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(groundLayers);
            filter.useTriggers = false;
            int count = bodyCollider.Cast(Vector2.down, filter, groundHits, 0.08f);
            IsGrounded = false;
            for (int i = 0; i < count; i++)
            {
                var support = groundHits[i].collider.GetComponent<MovingTransitPlatform>();
                float supportSpeed = support != null ? support.Delta.y / Time.fixedDeltaTime : 0f;
                if (groundHits[i].normal.y > 0.65f &&
                    (body.linearVelocity.y - supportSpeed <= .1f ||
                     (support != null && ridingPlatform == support && body.linearVelocity.y <= .1f)))
                    IsGrounded = true;
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            var platform = collision.collider.GetComponent<MovingTransitPlatform>();
            if (platform == null) return;
            for (int i = 0; i < collision.contactCount; i++)
                if (collision.GetContact(i).normal.y > .5f) { ridingPlatform = platform; break; }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.collider.GetComponent<MovingTransitPlatform>() == ridingPlatform) ridingPlatform = null;
        }

        public bool BeginPhase(float speed, float duration)
        {
            if (!game.CanPlay || IsDead || IsPhasing || GetComponent<PlayerShield>()?.IsBusy == true || Time.time < knockbackUntil)
                return false;

            phaseSpeed = speed;
            phaseUntil = Time.time + duration;
            jumpQueuedUntil = -1f;
            return true;
        }

        private void MovePhase()
        {
            float distance = phaseSpeed * Time.fixedDeltaTime;
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(groundLayers);
            filter.useTriggers = false;
            int count = bodyCollider.Cast(Vector2.right * Facing, filter, groundHits, distance + 0.025f);
            for (int i = 0; i < count; i++)
            {
                if (groundHits[i].normal.x * Facing < -0.2f)
                    distance = Mathf.Min(distance, Mathf.Max(0f, groundHits[i].distance - 0.025f));
            }

            combat.CheckPhaseHit(distance);
            if (distance < 0.005f)
                phaseUntil = -1f;

            body.linearVelocity = new Vector2(Facing * distance / Time.fixedDeltaTime, 0f);
        }

        public void TakeDamage(int damage, Vector2 source)
        {
            if (!game.CanPlay || IsDead || IsPhasing || Time.time < invulnerableUntil || damage <= 0)
                return;
            var shield = GetComponent<PlayerShield>();
            if (shield != null && shield.IsActive) { shield.AbsorbHit(); return; }
            if (GetComponent<ResonanceBreak>()?.IsShielded == true) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            if (IsDead)
            {
                Die();
                return;
            }
            NeonAudio.Instance?.Play(NeonAudio.Cue.Hurt);
            FollowCamera2D.Shake(.22f, .25f);
            NeonPostFX.Hurt();

            invulnerableUntil = Time.time + immunityTime;
            knockbackUntil = Time.time + 0.14f;
            knockbackDirection = body.position.x < source.x ? -1 : 1;
            body.linearVelocity = new Vector2(0f, 3.5f);
            ClearInput();
            presentation?.PlayHurt();
        }

        // A cinematic freezes time; drop an attack or guard in progress so the player is
        // not held mid-swing for the whole intro and resumes from a clean stance.
        public void PrepareForCinematic()
        {
            ClearInput();
            combat?.CancelAttackChain();
            presentation?.CancelAction();
        }

        public void DefeatFromHazard()
        {
            if (game.CanPlay && !IsDead) Die();
        }

        private void Die(bool fell = false)
        {
            ridingPlatform = null;
            speedBoostUntil = 0f;
            CurrentHealth = 0;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            ClearInput();
            combat.ResetCombat();
            presentation?.PlayDeath(fell);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Death);
            FollowCamera2D.Shake(.35f, .4f);
            game.ShowDeath();
        }

        public void Revive(Vector2 position)
        {
            ridingPlatform = null;
            speedBoostUntil = 0f;
            body.position = position;
            transform.position = position;
            body.linearVelocity = Vector2.zero;
            body.simulated = true;
            CurrentHealth = maximumHealth;
            if (fallLimit < -30f)
            {
                Debug.LogWarning("Fall boundary is outside this level; using -9.", this);
                fallLimit = -9f;
            }
            invulnerableUntil = Time.time + immunityTime;
            knockbackUntil = -1f;
            wallJumpLockUntil = wallContactUntil = -1f;
            phaseUntil = -1f;
            IsGrounded = false;
            FallingToDeath = false;
            groundedUntil = -1f;
            previousVerticalVelocity = 0f;
            ClearInput();
            Face(1);
            combat.ResetCombat();
            presentation?.ResetPresentation();
        }

        private void ClearInput()
        {
            moveInput = 0f;
            jumpHeld = false;
            jumpQueuedUntil = -1f;
        }
    }
}
