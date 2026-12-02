using UnityEngine;

namespace NeonVeil
{
    public class CorePowerRelay : MonoBehaviour
    {
        [SerializeField] private int number = 1;
        [SerializeField] private SpriteRenderer consoleArt;
        [SerializeField] private TextMesh label;
        [SerializeField] private Collider2D bulkhead;
        [SerializeField] private SpriteRenderer barrierBeam;
        [SerializeField] private MovingTransitPlatform[] platforms;
        [SerializeField] private SecurityLaser[] lasers;
        [SerializeField] private ParticleSystem routingSparks;
        public bool IsRouted { get; private set; }
        public int Number => number;

        private void Start() { SetRouted(false); }

        public void SetRouted(bool routed)
        {
            IsRouted = routed;
            if (bulkhead != null) bulkhead.enabled = !routed;
            if (barrierBeam != null) barrierBeam.enabled = !routed;
            foreach (var platform in platforms) platform.SetPowered(routed);
            foreach (var laser in lasers) laser.SetPowered(!routed);
            if (consoleArt != null) consoleArt.color = routed ? new Color(0.65f, 1f, 1f) : Color.white;
            if (label != null)
            {
                label.text = $"RELAY {number:00}\n" + (routed ? "TRAVEL POWER ON" : "E  ROUTE POWER");
                label.color = routed ? new Color(0.35f, 1f, 0.85f) : new Color(1f, 0.76f, 0.35f);
            }
            if (routed && routingSparks != null) routingSparks.Play();
        }
    }
}
