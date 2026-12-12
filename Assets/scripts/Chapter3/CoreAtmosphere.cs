using UnityEngine;

namespace NeonVeil
{
    public class CoreAtmosphere : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private CoreEscape escape;
        [SerializeField] private SpriteRenderer reactor;
        [SerializeField] private SpriteRenderer consoleArt;
        [SerializeField] private SpriteRenderer[] doorBeams;
        private Vector3 reactorScale;
        private void Awake() { reactorScale = reactor.transform.localScale; }

        private void Update()
        {
            if (!game.CanPlay) return;
            float pulse = PlayOptions.QuietMotion ? .5f : .5f + .5f * Mathf.Sin(Time.time * (escape.IsSealed ? 1.1f : 3.1f));
            reactor.transform.localScale = reactorScale;
            reactor.color = escape.FinalBoss != null && escape.FinalBoss.IsDefeated ? new Color(.28f, .38f, .42f) :
                escape.IsSealed ? new Color(.55f, .82f, .78f) : Color.white;
            consoleArt.color = escape.IsSealed ? new Color(.55f, 1f, .8f) : Color.white;
            foreach (var beam in doorBeams)
                beam.color = new Color(.65f, .4f, 1f, .55f + pulse * .25f);
        }
    }
}
