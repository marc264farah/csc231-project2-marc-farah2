using UnityEngine;
namespace NeonVeil
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class AnimatedWorldSprite : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 12f;
        private SpriteRenderer visual;
        private void Awake() { visual = GetComponent<SpriteRenderer>(); }
        private void Update() { if (frames != null && frames.Length > 0) visual.sprite = frames[(int)(Time.time * framesPerSecond) % frames.Length]; }
    }
}
