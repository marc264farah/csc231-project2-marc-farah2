using UnityEngine;
namespace NeonVeil
{
    public class ChapterHazard : MonoBehaviour
    {
        public enum HazardKind { FreightPress, RailSaw, SporeVent, CeilingTendril }
        [SerializeField] private HazardKind kind;
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteRenderer cloud;
        [SerializeField] private ParticleSystem spores;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float phaseOffset;
        private float clock;
        private Collider2D playerBody;
        private bool warningActive, hitThisCycle;
        private Vector3 home;
        private Vector3 scale;
        public HazardKind Kind => kind;
        public bool IsDangerous { get; private set; }
        private void Awake() { playerBody = player.GetComponent<Collider2D>(); home = visual.transform.localPosition; scale = visual.transform.localScale; clock = phaseOffset; }
        private void Update()
        {
            if (!game.CanPlay) return;
            bool wasDangerous = IsDangerous;
            clock += Time.deltaTime;
            float cycle = Mathf.Repeat(clock, kind == HazardKind.CeilingTendril ? 3.2f : 3.8f);
            IsDangerous = false;
            bool warn = kind == HazardKind.FreightPress ? cycle >= 1.2f && cycle < 1.9f :
                kind == HazardKind.SporeVent ? cycle >= 1f && cycle < 1.65f :
                kind == HazardKind.CeilingTendril && cycle >= .8f && cycle < 1.35f;
            if (warn && !warningActive && Vector2.Distance(player.transform.position, visual.transform.position) < 7f)
                NeonAudio.Instance?.Play(NeonAudio.Cue.HazardWarning);
            warningActive = warn;
            visual.color = Color.white;
            if (kind == HazardKind.FreightPress)
            {
                float drop = cycle < 1.9f ? 0 : cycle < 2.1f ? (cycle - 1.9f) / .2f : cycle < 2.55f ? 1 : Mathf.Clamp01(1 - (cycle - 2.55f) / .7f);
                visual.transform.localPosition = home + Vector3.down * 2.6f * drop;
                if (warn) visual.color = new Color(1f, .7f, .3f);
                IsDangerous = cycle >= 1.9f && cycle < 2.55f;
            }
            else if (kind == HazardKind.RailSaw)
            {
                visual.transform.localPosition = home + Vector3.right * Mathf.Sin(clock * 1.3f) * 1.7f;
                visual.transform.localRotation = Quaternion.Euler(0, 0, -clock * 300);
                visual.sprite = frames[(int)(clock * 12) % frames.Length];
                IsDangerous = true;
            }
            else if (kind == HazardKind.SporeVent)
            {
                bool warning = warn;
                IsDangerous = cycle >= 1.65f && cycle < 2.85f;
                visual.sprite = frames[IsDangerous ? 2 + (int)(clock * 9) % 2 : warning ? 1 : 0];
                if (warning) visual.color = new Color(1f, .85f, .45f);
                if (cloud != null) { cloud.enabled = IsDangerous; cloud.color = new Color(.65f, 1f, .5f, .65f + Mathf.Sin(clock * 13) * .15f); }
                if (spores != null)
                {
                    if (IsDangerous && !spores.isPlaying) spores.Play();
                    else if (!IsDangerous && spores.isPlaying) spores.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
            else
            {
                bool warning = warn;
                IsDangerous = cycle >= 1.35f && cycle < 1.75f;
                visual.sprite = frames[IsDangerous ? 2 : warning ? 1 : cycle < 2.1f && cycle >= 1.75f ? 3 : 0];
                float length = IsDangerous ? 3.5f : warning ? 1.4f : 1f;
                visual.transform.localScale = new Vector3(scale.x, length / visual.sprite.bounds.size.y, 1);
                if (warning) visual.color = new Color(1f, .78f, .28f);
            }
            if (!IsDangerous) { hitThisCycle = false; return; }
            if (player.IsDead || hitThisCycle) return;
            if (!wasDangerous && kind != HazardKind.RailSaw &&
                Vector2.Distance(player.transform.position, visual.transform.position) < 8f)
                NeonAudio.Instance?.Play(kind == HazardKind.FreightPress ? NeonAudio.Cue.Press :
                    kind == HazardKind.SporeVent ? NeonAudio.Cue.Rift : NeonAudio.Cue.Rumble);
            if (kind == HazardKind.RailSaw)
            {
                float diameter = Mathf.Min(visual.sprite.bounds.size.x * Mathf.Abs(visual.transform.lossyScale.x), visual.sprite.bounds.size.y * Mathf.Abs(visual.transform.lossyScale.y));
                Vector2 contact = playerBody.ClosestPoint(visual.transform.position);
                if (Vector2.Distance(contact, visual.transform.position) <= diameter * .5f) player.TakeDamage(1, visual.transform.position);
                return;
            }
            var bounds = kind == HazardKind.SporeVent ? new Bounds(transform.position + Vector3.up * .8f, new Vector3(2, 1.6f, 1)) : visual.bounds;
            // Check the actual capsule against the solid center of the effect.
            // A lingering cloud can cost one heart per eruption.
            bounds.Expand(new Vector3(-.14f, -.10f, 0));
            if (!bounds.Intersects(playerBody.bounds)) return;
            Vector2 nearest = bounds.ClosestPoint(playerBody.bounds.center);
            if (!playerBody.OverlapPoint(nearest)) return;
            int before = player.CurrentHealth;
            player.TakeDamage(1, visual.transform.position);
            hitThisCycle = player.CurrentHealth < before;
        }
        public void ResetCycle() { hitThisCycle = warningActive = false; clock = phaseOffset; IsDangerous = false; if (cloud != null) cloud.enabled = false; if (spores != null) spores.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
    }
}
