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
            float cycle = Mathf.Repeat(clock, 4.8f);
            IsDangerous = false;
            visual.color = Color.white;
            if (kind == HazardKind.FreightPress)
            {
                float drop = cycle < 1.4f ? 0 : cycle < 2.3f ? 0 : cycle < 2.55f ? (cycle - 2.3f) / .25f : cycle < 3.1f ? 1 : Mathf.Clamp01(1 - (cycle - 3.1f) / .9f);
                visual.transform.localPosition = home + Vector3.down * 2.6f * drop;
                if (cycle >= 1.4f && cycle < 2.3f) visual.color = new Color(1f, .7f, .3f);
                IsDangerous = cycle >= 2.3f && cycle < 3.1f;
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
                bool warning = cycle >= 1.5f && cycle < 2.5f;
                IsDangerous = cycle >= 2.5f && cycle < 3.8f;
                visual.sprite = frames[IsDangerous ? 2 + (int)(clock * 9) % 2 : warning ? 1 : 0];
                if (warning) visual.color = new Color(1f, .85f, .45f);
                if (cloud != null) { cloud.enabled = IsDangerous; cloud.color = new Color(.65f, 1f, .5f, .65f + Mathf.Sin(clock * 13) * .15f); }
            }
            else
            {
                bool warning = cycle >= 1.4f && cycle < 2.4f;
                IsDangerous = cycle >= 2.4f && cycle < 3.2f;
                visual.sprite = frames[IsDangerous ? 2 : warning ? 1 : cycle < 3.8f && cycle >= 3.2f ? 3 : 0];
                float length = IsDangerous ? 3.5f : warning ? 1.4f : 1f;
                visual.transform.localScale = new Vector3(scale.x, length / visual.sprite.bounds.size.y, 1);
                if (warning) visual.color = new Color(1f, .7f, .55f);
            }
            if (!IsDangerous || player.IsDead) return;
            var bounds = kind == HazardKind.SporeVent && cloud != null ? cloud.bounds : visual.bounds;
            if (bounds.Intersects(player.GetComponent<Collider2D>().bounds)) player.TakeDamage(1, visual.transform.position);
        }
        public void ResetCycle() { clock = phaseOffset; IsDangerous = false; if (cloud != null) cloud.enabled = false; }
    }
}
