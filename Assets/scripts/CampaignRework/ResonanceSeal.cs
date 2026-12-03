using UnityEngine;
namespace NeonVeil
{
    public class ResonanceSeal : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Collider2D barrier;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite brokenArt;
        [SerializeField] private TextMesh label;
        public bool IsBroken { get; private set; }
        public void Break()
        {
            if (IsBroken || !game.CanPlay) return;
            IsBroken = true; barrier.enabled = false; visual.sprite = brokenArt;
            if (label != null) label.text = "ALIEN LOCK BROKEN";
            game.ShowObjectiveHint("GROWTH SHATTERED\nResonance Break also exposes the Carapace Brute's armor.");
            NeonAudio.Instance?.Play(NeonAudio.Cue.Phase);
        }
    }
}
