using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonVeil
{
    [RequireComponent(typeof(Subject09Controller))]
    public class EnergyParry : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private SpriteRenderer guardArc;
        [SerializeField] private ParticleSystem reflectionSparks;
        [SerializeField] private float guardTime = 0.24f;
        [SerializeField] private float cooldown = 0.85f;
        private Subject09Controller player;
        private Subject09Combat combat;
        private Subject09Presentation presentation;
        private InputAction action;
        private float guardUntil;
        private float readyAt;

        public bool IsGuarding => game.CanPlay && !player.IsDead && Time.time < guardUntil;
        public bool IsBusy => Time.time < guardUntil;
        public float Remaining => Mathf.Max(0f, readyAt - Time.time);
        public int Reflections { get; private set; }

        private void Awake()
        {
            player = GetComponent<Subject09Controller>();
            combat = GetComponent<Subject09Combat>();
            presentation = GetComponent<Subject09Presentation>();
            action = inputActions.FindAction("Player/Parry", true);
        }

        private void OnEnable() { action?.Enable(); }
        private void OnDisable() { action?.Disable(); ResetGuard(); }

        private void Update()
        {
            if (action.WasPressedThisFrame()) TryParry();
            if (guardArc != null)
            {
                guardArc.enabled = IsGuarding;
                guardArc.color = new Color(0.5f, 0.95f, 1f, 0.75f + Mathf.Sin(Time.time * 30f) * 0.15f);
            }
        }

        public bool TryParry()
        {
            if (!game.CanPlay || player.IsDead || player.IsPhasing || combat.IsAttacking || Time.time < readyAt) return false;
            guardUntil = Time.time + guardTime;
            readyAt = Time.time + cooldown;
            presentation.PlayParry();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Parry);
            return true;
        }

        public bool TryReflect(TransitProjectile projectile)
        {
            if (!IsGuarding || projectile.IsReflected) return false;
            float side = (projectile.transform.position.x - transform.position.x) * player.Facing;
            if (side < -0.2f || projectile.Direction.x * player.Facing >= 0f) return false;
            projectile.Reflect(GetComponent<Collider2D>());
            Reflections++;
            guardUntil = 0f;
            if (reflectionSparks != null) reflectionSparks.Play();
            presentation.PlayImpact(projectile.transform.position);
            NeonAudio.Instance?.Play(NeonAudio.Cue.ParryImpact);
            return true;
        }

        public void ResetGuard()
        {
            guardUntil = readyAt = 0f;
            if (guardArc != null) guardArc.enabled = false;
        }
    }
}
