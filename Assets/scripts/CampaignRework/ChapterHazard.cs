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
        private Vector3 home;
        private Vector3 scale;
        public HazardKind Kind => kind;
        public bool IsDangerous { get; private set; }
        private void Awake() { home = visual.transform.localPosition; scale = visual.transform.localScale; clock = phaseOffset; }
        private void Update()
        {
            if (!game.CanPlay) return;
            clock += Time.deltaTime;
            float cycle = Mathf.Repeat(clock, kind == HazardKind.CeilingTendril ? 3.2f : 3.8f);
            IsDangerous = false;
            visual.color = Color.white;
            if (kind == HazardKind.FreightPress)
            {
                float drop = cycle < 1.9f ? 0 : cycle < 2.1f ? (cycle - 1.9f) / .2f : cycle < 2.55f ? 1 : Mathf.Clamp01(1 - (cycle - 2.55f) / .7f);
                visual.transform.localPosition = home + Vector3.down * 2.6f * drop;
                if (cycle >= 1.2f && cycle < 1.9f) visual.color = new Color(1f, .7f, .3f);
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
                bool warning = cycle >= 1f && cycle < 1.65f;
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
                bool warning = cycle >= .8f && cycle < 1.35f;
                IsDangerous = cycle >= 1.35f && cycle < 1.75f;
                visual.sprite = frames[IsDangerous ? 2 : warning ? 1 : cycle < 2.1f && cycle >= 1.75f ? 3 : 0];
                float length = IsDangerous ? 3.5f : warning ? 1.4f : 1f;
                visual.transform.localScale = new Vector3(scale.x, length / visual.sprite.bounds.size.y, 1);
                if (warning) visual.color = new Color(1f, .7f, .55f);
            }
            if (!IsDangerous || player.IsDead) return;
            if (kind == HazardKind.RailSaw)
            {
                float diameter = Mathf.Min(visual.sprite.bounds.size.x * Mathf.Abs(visual.transform.lossyScale.x), visual.sprite.bounds.size.y * Mathf.Abs(visual.transform.lossyScale.y));
                Vector2 contact = player.GetComponent<Collider2D>().ClosestPoint(visual.transform.position);
                if (Vector2.Distance(contact, visual.transform.position) <= diameter * .5f) player.TakeDamage(1, visual.transform.position);
                return;
            }
            var bounds = kind == HazardKind.SporeVent ? new Bounds(transform.position + Vector3.up * .8f, new Vector3(2, 1.6f, 1)) : visual.bounds;
            if (bounds.Intersects(player.GetComponent<Collider2D>().bounds)) player.TakeDamage(1, visual.transform.position);
        }
        public void ResetCycle() { clock = phaseOffset; IsDangerous = false; if (cloud != null) cloud.enabled = false; if (spores != null) spores.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
    }
}
