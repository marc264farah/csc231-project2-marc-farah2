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
        [SerializeField] private bool hideWhenBroken;
        public bool IsBroken { get; private set; }
        public void Break()
        {
            if (IsBroken || !game.CanPlay) return;
            RestoreBroken();
            game.ScheduleSave();
            game.ShowObjectiveHint("GROWTH SHATTERED\nResonance Break also exposes the Carapace Brute's armor.");
        }
        public void RestoreBroken()
        {
            IsBroken = true; barrier.enabled = false; visual.sprite = brokenArt;
            if (hideWhenBroken) { visual.enabled = false; if (label != null) label.gameObject.SetActive(false); }
            if (label != null) label.text = "ALIEN LOCK BROKEN";

        }
    }
}
