using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonVeil
{
    // A defensive field around the existing artwork; it never changes the player pose.
    [DefaultExecutionOrder(-20)]
    [RequireComponent(typeof(Subject09Controller))]
    public sealed class PlayerShield : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private SpriteRenderer shieldArt;
        [SerializeField] private Sprite[] ringFrames;
        [SerializeField] private Material ringMaterial;
        [SerializeField, Min(.05f)] private float duration = .5f;
        [SerializeField, Min(.05f)] private float cooldown = 1f;
        private Subject09Controller player;
        private Collider2D playerCollider;
        private InputAction action;
        private ShieldDome visual;
        private float activeUntil, readyAt, startedAt, impactUntil;

        internal Material EnergyMaterial => ringMaterial;
        public float Duration => duration;
        public float Cooldown => cooldown;
        // Includes the active field, followed by one full second of recovery.
        public float Remaining => Mathf.Max(0f, readyAt - Time.time);
        public bool IsActive => isActiveAndEnabled && game != null && game.CanPlay &&
            player != null && !player.IsDead && Time.time < activeUntil;
        public bool IsBusy => IsActive;

        private void Awake()
        {
            player = GetComponent<Subject09Controller>();
            playerCollider = GetComponent<Collider2D>();
            if (game == null) game = FindAnyObjectByType<ChapterGame>();
            action = inputActions != null ? inputActions.FindAction("Player/Shield", false) : null;
            // The painted ring is kept as the sorting reference; the dome replaces its look.
            if (shieldArt != null) shieldArt.enabled = false;
            visual = new ShieldDome(transform, shieldArt);
        }
        private void OnEnable() { action?.Enable(); }
        private void OnDisable() { action?.Disable(); ResetShield(); }
        private void Update()
        {
            if (action != null && action.Press()) TryShield();
        }

        public bool TryShield()
        {
            if (!isActiveAndEnabled || game == null || !game.CanPlay || player == null || player.IsDead ||
                player.IsPhasing || Remaining > 0f || GetComponent<EnergyParry>()?.IsBusy == true ||
                GetComponent<ResonanceBreak>()?.IsCharging == true ||
                GetComponent<ResonanceBreak>()?.DefensiveRemaining > 0f) return false;
            startedAt = Time.time;
            NeonAudio.Instance?.Play(NeonAudio.Cue.ShieldOn);
            activeUntil = startedAt + duration;
            readyAt = activeUntil + cooldown;
            impactUntil = 0f;
            visual?.Open(startedAt);
            // Walking, jumping and ordinary sword attacks stay available.
            return true;
        }

        // E's charge protection shares the defensive recovery without consuming
        // its offensive Resonance cooldown or the console interaction.
        public void DeferCooldown(float seconds)
        {
            if (seconds > 0f) readyAt = Mathf.Max(readyAt, Time.time + seconds);
        }
        public void AbsorbHit()
        {
            if (!IsActive || Time.time < impactUntil) return;
            impactUntil = Time.time + .12f;
            visual?.Impact(Time.time);
            FollowCamera2D.Shake(.08f, .12f);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Absorb);
        }
        public void ResetShield()
        {
            activeUntil = readyAt = impactUntil = 0f;
            visual?.Hide();
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            // The frozen field remains visible behind the pause screen.
            if (game != null && game.State == ChapterGame.GameState.Paused) return;
            if (!IsActive) { visual.Hide(); return; }
            Bounds body = playerCollider != null ? playerCollider.bounds : new Bounds(transform.position, new Vector3(.8f, 1.8f, 1f));
            visual.Draw(body, Time.time - startedAt, activeUntil - Time.time, Time.time);
        }
    }
}
