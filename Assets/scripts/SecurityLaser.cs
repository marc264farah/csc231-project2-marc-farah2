using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class SecurityLaser : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private SpriteRenderer beam;
        [SerializeField, Min(0.1f)] private float safeTime = 2f;
        [SerializeField, Min(0.1f)] private float warningTime = 0.8f;
        [SerializeField, Min(0.1f)] private float activeTime = 1.25f;

        private bool powered = true;
        private Subject09Controller subject;
        private bool hitThisPulse;
        public bool IsPowered => powered;
        private float cycleTime;
        private Vector3 beamScale;
        public bool IsActive => powered && cycleTime >= safeTime + warningTime;

        private void Awake()
        {
            beamScale = beam.transform.localScale;
            subject = FindAnyObjectByType<Subject09Controller>();
        }

        private void Start()
        {
            ResetCycle();
        }

        private void Update()
        {
            if (!game.CanPlay || !powered) return;
            bool safe = cycleTime < safeTime;
            cycleTime = Mathf.Repeat(cycleTime + Time.deltaTime, safeTime + warningTime + activeTime);
            if (!IsActive) hitThisPulse = false;
            if (safe && cycleTime >= safeTime && subject != null && Mathf.Abs(subject.transform.position.x - transform.position.x) < 6f)
                NeonAudio.Instance?.Play(NeonAudio.Cue.HazardWarning);
            UpdateBeam();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!game.CanPlay || !IsActive || hitThisPulse) return;
            Subject09Controller player = other.GetComponent<Subject09Controller>();
            if (player == null) return;
            int before = player.CurrentHealth;
            player.TakeDamage(1, transform.position);
            hitThisPulse = player.CurrentHealth < before;
        }

        public void SetPowered(bool value)
        {
            if (powered == value) return;
            powered = value;
            ResetCycle();
        }

        public void ResetCycle()
        {
            hitThisPulse = false;
            cycleTime = 0f;
            UpdateBeam();
        }

        private void UpdateBeam()
        {
            beam.enabled = powered;
            if (!powered) return;
            float offset = transform.position.x * 0.37f;
            float flicker = PlayOptions.QuietMotion ? 0f : Mathf.Sin(Time.time * 18f + offset) * 0.5f +
                Mathf.Sin(Time.time * 31f + offset) * 0.25f;
            bool warning = !IsActive && cycleTime >= safeTime;
            // Colour is backed up by shape so the states read without colour vision:
            // safe = faint hairline, warning = thin blinking beam, active = thick solid beam.
            float stateWidth = IsActive ? 1.45f : warning ? .6f : .35f;
            float width = stateWidth * (1f + flicker * (IsActive ? 0.14f : 0.08f));
            beam.transform.localScale = new Vector3(
                beamScale.x * width, beamScale.y, beamScale.z);
            if (warning)
            {
                float blinkRate = PlayOptions.QuietMotion ? 4f : 8f;
                beam.enabled = Mathf.Repeat((cycleTime - safeTime) * blinkRate, 1f) < .6f;
            }

            if (IsActive)
                beam.color = new Color(1f, 0.12f, 0.30f, 0.95f + flicker * 0.05f);
            else if (warning)
                beam.color = new Color(1f, 0.75f, 0.16f, 0.78f + flicker * 0.08f);
            else
                beam.color = new Color(0.28f, 0.72f, 0.94f, 0.20f + flicker * 0.04f);
        }
    }
}
