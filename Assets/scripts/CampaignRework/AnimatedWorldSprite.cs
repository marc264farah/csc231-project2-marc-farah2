using UnityEngine;
namespace NeonVeil
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class AnimatedWorldSprite : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 12f;
        private SpriteRenderer visual;
        private float lockedWidth;

        private void Awake() { visual = GetComponent<SpriteRenderer>(); }

        // Keeps the object's world width fixed while the frames change, for beams
        // whose frames are drawn at slightly different lengths.
        public void LockWidth(float worldWidth) { lockedWidth = worldWidth; Apply(); }

        private void Update() { Apply(); }

        private void Apply()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            if (frames != null && frames.Length > 0) visual.sprite = frames[(int)(Time.time * framesPerSecond) % frames.Length];
            if (lockedWidth <= 0f || visual.sprite == null) return;
            float spriteWidth = visual.sprite.bounds.size.x;
            if (spriteWidth <= .001f) return;
            Vector3 scale = transform.localScale;
            float parent = transform.parent != null ? Mathf.Abs(transform.parent.lossyScale.x) : 1f;
            scale.x = Mathf.Sign(scale.x == 0f ? 1f : scale.x) * lockedWidth / (spriteWidth * Mathf.Max(.0001f, parent));
            transform.localScale = scale;
        }
    }
}
