using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(MovingTransitPlatform), typeof(BoxCollider2D))]
    public class FreightRideEncounter : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        private MovingTransitPlatform platform;
        private BoxCollider2D deck;
        private bool boarded;
        public bool HasDeparted => boarded;

        private void Awake()
        {
            platform = GetComponent<MovingTransitPlatform>();
            deck = GetComponent<BoxCollider2D>();
            platform.SetPowered(false);
        }
        public void ResetBoarding()
        {
            boarded = false;
            platform.SetPowered(false);
        }
        private void Update()
        {
            if (player == null || game == null) return;
            if (player.IsDead) { boarded = false; platform.SetPowered(false); return; }
            if (!game.CanPlay || boarded) return;
            var playerBox = player.GetComponent<Collider2D>().bounds;
            Bounds floor = deck.bounds;
            bool above = playerBox.min.y >= floor.max.y - .16f && playerBox.min.y <= floor.max.y + .3f;
            bool over = playerBox.center.x > floor.min.x && playerBox.center.x < floor.max.x;
            if (!player.IsGrounded || !above || !over) return;
            boarded = true;
            platform.SetPowered(true);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Motor);
            game.ShowObjectiveHint("FREIGHT RUN\nDeck departing. Parry amber shots and jump at the far stop.");
        }
    }
}
