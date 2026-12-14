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
        private float guardStartedAt;
        [SerializeField, Range(.035f, .12f)] private float perfectWindow = .075f;
        public bool LastReflectionWasPerfect { get; private set; }
        public float PerfectUntil { get; private set; }
        public int PerfectReflections { get; private set; }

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
            if (action.Press()) TryParry();
            if (guardArc != null)
            {
                guardArc.enabled = IsGuarding;
                guardArc.color = new Color(0.5f, 0.95f, 1f, 0.75f + Mathf.Sin(Time.time * 30f) * 0.15f);
            }
        }

        public void WidenWindows(int level)
        {
            if (level <= 0) return;
            guardTime += .04f * level;
            perfectWindow = Mathf.Min(.12f, perfectWindow + .015f * level);
        }

        public bool TryParry()
        {
            if (!game.CanPlay || player.IsDead || player.IsPhasing || combat.IsAttacking || Time.time < readyAt ||
                GetComponent<PlayerShield>()?.IsBusy == true || GetComponent<ResonanceBreak>()?.IsCharging == true) return false;
            guardStartedAt = Time.time;
            LastReflectionWasPerfect = false;
            combat.CancelAttackChain();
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
            LastReflectionWasPerfect = Time.time - guardStartedAt <= perfectWindow;
            if (LastReflectionWasPerfect)
            {
                PerfectReflections++;
                PerfectUntil = Time.time + .75f;
                combat.RefundPhaseCooldown(.6f);
            }
            guardUntil = 0f;
            if (reflectionSparks != null) reflectionSparks.Play();
            presentation.PlayParryImpact(projectile.transform.position, LastReflectionWasPerfect);
            NeonAudio.Instance?.Play(NeonAudio.Cue.ParryImpact);
            return true;
        }

        public void RestoreCounts(int reflected, int perfect)
        {
            Reflections = reflected;
            PerfectReflections = perfect;
        }

        public void ResetGuard()
        {
            guardUntil = readyAt = 0f;
            PerfectUntil = 0f;
            guardStartedAt = -10f;
            LastReflectionWasPerfect = false;
            if (guardArc != null) guardArc.enabled = false;
        }
    }
}
