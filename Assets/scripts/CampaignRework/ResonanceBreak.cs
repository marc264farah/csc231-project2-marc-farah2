using UnityEngine;
using UnityEngine.InputSystem;
namespace NeonVeil
{
    [RequireComponent(typeof(Subject09Controller))]
    public class ResonanceBreak : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private CoreEscape core;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private SpriteRenderer chargeArt;
        [SerializeField] private Sprite[] burstFrames;
        [SerializeField] private Material ringMaterial;
        [SerializeField] private AudioSource chargeSound;
        private MaterialPropertyBlock ringProperties;
        [SerializeField] private float chargeTime = .7f;
        [SerializeField] private float radius = 3.4f;
        private Subject09Controller player;
        private InputAction action;
        private float charged;
        private float readyAt;
        private float burstUntil;
        private readonly Collider2D[] targets = new Collider2D[24];
        public float Charge => Mathf.Clamp01(charged / chargeTime);
        public float Remaining => Mathf.Max(0, readyAt - Time.time);
        public bool IsCharging => charged > 0;
        public bool IsShielded => isActiveAndEnabled && game.CanPlay && !player.IsDead &&
            (action != null && action.IsPressed() && Remaining <= 0 && !player.IsPhasing && charged < chargeTime);
        private void Awake() { player = GetComponent<Subject09Controller>(); action = inputActions.FindAction("Player/Interact", true); ringProperties = new MaterialPropertyBlock(); if (ringMaterial != null) chargeArt.sharedMaterial = ringMaterial; }
        private void OnEnable() { action?.Enable(); }
        private void OnDisable() { action?.Disable(); ResetCharge(); }
        private void Update()
        {
            if (!game.CanPlay || player.IsDead) { charged = 0; chargeArt.enabled = false; UpdateChargeSound(false); return; }
            if (action.WasPressedThisFrame() && core.IsNearConsole && core.CanSeal && !core.IsSealed) { core.TrySeal(); charged = 0; StopChargeSound(); return; }
            if (action.IsPressed() && Remaining <= 0 && !player.IsPhasing)
                charged += Time.deltaTime;
            else if (charged > 0)
            {
                if (charged >= chargeTime) Release();
                charged = 0;
            }
            UpdateChargeSound(charged > 0 && charged < chargeTime);
            bool burst = Time.time < burstUntil;
            chargeArt.enabled = burst || (charged > .05f && charged < chargeTime);
            chargeArt.transform.position = transform.position;
            if (!chargeArt.enabled || burstFrames.Length == 0) return;
            chargeArt.sprite = burstFrames[burst ? Mathf.Clamp((int)((.3f - (burstUntil - Time.time)) / .075f), 0, burstFrames.Length - 1) : 0];
            ApplyRingCrop();
            chargeArt.color = new Color(.65f, 1f, 1f, burst ? .9f : .2f + Charge * .6f);
            float size = burst ? radius * 2 : .8f + Charge;
            chargeArt.transform.localScale = Vector3.one * size / chargeArt.sprite.bounds.size.x;
        }
        private void UpdateChargeSound(bool charging)
        {
            if (chargeSound == null) return;
            float gain = NeonAudio.Instance != null ? NeonAudio.Instance.EffectsVolume * .8f : .576f;
            float target = charging ? gain * Mathf.Lerp(.16f, .55f, Charge) : 0;
            chargeSound.volume = Mathf.MoveTowards(chargeSound.volume, target, Time.unscaledDeltaTime * 12f);
            if (charging)
            {
                chargeSound.pitch = Mathf.Lerp(.7f, 1.2f, Charge);
                if (!chargeSound.isPlaying) chargeSound.Play();
            }
            else if (chargeSound.volume <= .001f) chargeSound.Stop();
        }
        private void StopChargeSound()
        {
            if (chargeSound == null) return;
            chargeSound.Stop(); chargeSound.volume = 0;
        }
        private void ApplyRingCrop()
        {
            if (ringMaterial == null || chargeArt.sprite == null) return;
            if (ringProperties == null) ringProperties = new MaterialPropertyBlock();
            Rect rect = chargeArt.sprite.textureRect;
            Texture2D texture = chargeArt.sprite.texture;
            chargeArt.GetPropertyBlock(ringProperties);
            ringProperties.SetVector("_UVRect", new Vector4(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
            chargeArt.SetPropertyBlock(ringProperties);
        }
        public void ResetCharge() { StopChargeSound(); charged = readyAt = burstUntil = 0; if (chargeArt != null) chargeArt.enabled = false; }
        private void Release()
        {
            readyAt = Time.time + 1.2f; burstUntil = Time.time + .3f;
            int count = Physics2D.OverlapCircle(transform.position, radius, new ContactFilter2D { useTriggers = true }, targets);
            for (int i = 0; i < count; i++)
            {
                targets[i].GetComponentInParent<ResonanceSeal>()?.Break();
                targets[i].GetComponentInParent<CampaignEnemy>()?.ReceiveResonance();
                targets[i].GetComponentInParent<VeilheartBoss>()?.ReceiveResonance();
            }
            GetComponent<Subject09Presentation>()?.PlayImpact(transform.position);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Resonance);
        }
    }
}
