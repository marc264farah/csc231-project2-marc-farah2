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
        private MaterialPropertyBlock properties;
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
            properties = new MaterialPropertyBlock();
            if (shieldArt != null)
            {
                if (ringMaterial != null) shieldArt.sharedMaterial = ringMaterial;
                shieldArt.enabled = false;
            }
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
            // Walking, jumping and ordinary sword attacks stay available.
            return true;
        }

        // E's charge protection shares the defensive recovery without consuming
        // its offensive Resonance cooldown or the console interaction.
        public void DeferCooldown(float seconds)
        {
            if (seconds > 0f) readyAt = Mathf.Max(readyAt, Time.time + seconds);
        }
        public void AbsorbHit() { if (IsActive && Time.time >= impactUntil) { impactUntil = Time.time + .12f; NeonAudio.Instance?.Play(NeonAudio.Cue.Absorb); } }
        public void ResetShield()
        {
            activeUntil = readyAt = impactUntil = 0f;
            if (shieldArt != null) shieldArt.enabled = false;
        }

        private void LateUpdate()
        {
            if (shieldArt == null) return;
            // The frozen field remains visible behind the pause screen.
            if (game != null && game.State == ChapterGame.GameState.Paused) return;
            shieldArt.enabled = IsActive && ringFrames != null && ringFrames.Length > 0;
            if (!shieldArt.enabled) return;
            float age = Time.time - startedAt;
            shieldArt.sprite = ringFrames[Mathf.Min(ringFrames.Length - 1, (int)(age * 12f) % ringFrames.Length)];
            if (shieldArt.sprite == null) { shieldArt.enabled = false; return; }
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / .06f));
            float close = Mathf.Clamp01((activeUntil - Time.time) / .12f);
            float pulse = 1f + Mathf.Sin(age * 26f) * .025f + (Time.time < impactUntil ? .07f : 0f);
            Bounds body = playerCollider != null ? playerCollider.bounds : new Bounds(transform.position, new Vector3(.8f, 1.8f, 1f));
            shieldArt.transform.position = body.center;
            float height = body.size.y + .55f;
            float width = Mathf.Max(body.size.x + .65f, height * .86f);
            float size = Mathf.Lerp(.8f, 1f, open) * pulse;
            shieldArt.transform.localScale = new Vector3(width / Mathf.Max(.01f, shieldArt.sprite.bounds.size.x),
                height / Mathf.Max(.01f, shieldArt.sprite.bounds.size.y), 1f) * size;
            shieldArt.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 7f) * 7f);
            shieldArt.color = new Color(.48f, .88f, 1f, open * close * (Time.time < impactUntil ? .85f : .58f));
            var rect = shieldArt.sprite.textureRect;
            var texture = shieldArt.sprite.texture;
            properties.SetVector("_UVRect", new Vector4(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
            shieldArt.SetPropertyBlock(properties);
        }
    }
}
