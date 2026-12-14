using UnityEngine;

namespace NeonVeil
{
    public class FollowCamera2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(2f, 1.5f);
        [SerializeField] private float smoothTime = 0.15f;
        [SerializeField] private float minimumY = 2f;
        [Tooltip("How quickly the framing swings to the side the player faces (units per second).")]
        [SerializeField, Min(0f)] private float lookAheadSpeed = 5f;
        private Vector3 velocity;
        private Vector3 followPosition;
        private float lookAhead;
        private Subject09Controller player;

        private static FollowCamera2D active;
        private float shakeAmplitude;
        private float shakeDuration;
        private float shakeUntil;
        private Transform cinematicFocus;
        private System.Func<float, float> ceiling;

        // Optional upper limit for the camera centre at a given X, for levels whose
        // painted backdrop ends above the playable route.
        internal void SetCeiling(System.Func<float, float> maximumYAtX) { ceiling = maximumYAtX; }

        // Platformer framing: the camera keeps the height of the deck the player
        // jumped from, so an ordinary jump moves the player and not the whole view.
        // Small steps (the District's parkour decks and walkways, under StepTolerance)
        // keep the framing too. It re-frames, easing, after a climb past a normal
        // jump's height or a landing or drop more than StepTolerance away.
        // JumpRoom covers a full jump (about 2.5) from a walkway inside StepTolerance.
        private const float JumpRoom = 4.4f, StepTolerance = 2f, HeightSmoothTime = .32f;
        private bool holdJumpHeight, groundKnown;
        private float groundY, heightVelocity;
        internal void HoldHeightDuringJumps(bool hold) { holdJumpHeight = hold; groundKnown = false; }

        private float FollowHeight()
        {
            float y = target.position.y;
            if (!holdJumpHeight || player == null) return y;
            if (!groundKnown) { groundY = y; groundKnown = true; return y; }
            if (player.IsDead) return groundY;   // respawn snaps the camera afresh
            if (player.IsGrounded)
            {
                if (Mathf.Abs(y - groundY) > StepTolerance) groundY = y;
                return groundY;
            }
            if (y > groundY + JumpRoom) groundY = y - JumpRoom;
            // Dropping toward a lower deck re-frames; dropping into a pit does not, so
            // the player falls out of the bottom of the view before the death screen.
            else if (y < groundY - StepTolerance && !player.FallingToDeath) groundY = y;
            return groundY;
        }

        // Boss intros pull the camera to a point while game time is frozen.
        public static void Focus(Transform point) { if (active != null) active.cinematicFocus = point; }

        public void SetTarget(Transform player) { target = player; this.player = player != null ? player.GetComponent<Subject09Controller>() : null; }

        // Trauma-style screen shake. Ignored when the player has chosen reduced motion.
        public static void Shake(float amplitude, float duration)
        {
            if (active == null || PlayOptions.QuietMotion || amplitude <= 0f || duration <= 0f) return;
            if (Time.unscaledTime < active.shakeUntil && amplitude < active.shakeAmplitude) return;
            active.shakeAmplitude = amplitude;
            active.shakeDuration = duration;
            active.shakeUntil = Time.unscaledTime + duration;
        }

        private void OnEnable() { active = this; }
        private void OnDisable() { if (active == this) active = null; }

        private void Start()
        {
            if (target != null) player = target.GetComponent<Subject09Controller>();
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (cinematicFocus != null)
            {
                Vector3 goal = new Vector3(cinematicFocus.position.x, Mathf.Max(minimumY, cinematicFocus.position.y + offset.y * .5f), transform.position.z);
                followPosition = Vector3.SmoothDamp(followPosition, goal, ref velocity, .45f, Mathf.Infinity, Time.unscaledDeltaTime);
                transform.position = followPosition + ShakeOffset();
                return;
            }
            // The framing leads in the facing direction so the player sees what is ahead.
            float facing = player != null ? player.Facing : 1f;
            lookAhead = Mathf.MoveTowards(lookAhead, facing * offset.x, lookAheadSpeed * Time.deltaTime);
            Vector3 follow = TargetPosition();
            float height = followPosition.y;
            followPosition = Vector3.SmoothDamp(followPosition, follow, ref velocity, smoothTime);
            if (holdJumpHeight) followPosition.y = Mathf.SmoothDamp(height, follow.y, ref heightVelocity, HeightSmoothTime);
            transform.position = followPosition + ShakeOffset();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            velocity = Vector3.zero;
            heightVelocity = 0f;
            groundKnown = false;
            lookAhead = (player != null ? player.Facing : 1f) * offset.x;
            shakeUntil = 0f;
            followPosition = TargetPosition();
            transform.position = followPosition;
        }

        private Vector3 ShakeOffset()
        {
            float remaining = shakeUntil - Time.unscaledTime;
            if (remaining <= 0f || PlayOptions.QuietMotion) return Vector3.zero;
            // Ease out quadratically; Perlin noise keeps the motion smooth rather than jittery.
            float strength = shakeAmplitude * Mathf.Pow(remaining / shakeDuration, 2f);
            float t = Time.unscaledTime * 32f;
            return new Vector3((Mathf.PerlinNoise(t, 0f) - .5f) * 2f, (Mathf.PerlinNoise(0f, t) - .5f) * 2f, 0f) * strength;
        }

        private Vector3 TargetPosition()
        {
            float x = target.position.x + lookAhead;
            float y = Mathf.Max(minimumY, FollowHeight() + offset.y);
            if (ceiling != null) y = Mathf.Min(y, ceiling(target.position.x));
            return new Vector3(x, y, transform.position.z);
        }
    }
}
