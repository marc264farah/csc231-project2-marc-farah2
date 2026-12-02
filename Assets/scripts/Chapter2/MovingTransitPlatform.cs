using UnityEngine;

namespace NeonVeil
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class MovingTransitPlatform : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Vector2 start;
        [SerializeField] private Vector2 end;
        [SerializeField, Min(0.1f)] private float speed = 1.8f;
        private Rigidbody2D body;
        private ParticleSystem[] thrusters;
        private float poweredTime;
        private bool powered = true;
        public bool IsPowered => powered;
        public Vector2 Delta { get; private set; }

        private void Awake() { body = GetComponent<Rigidbody2D>(); thrusters = GetComponentsInChildren<ParticleSystem>(); ResetPlatform(); }

        private void FixedUpdate()
        {
            Delta = Vector2.zero;
            if (!game.CanPlay || !powered) return;
            float distance = Vector2.Distance(start, end);
            if (distance < 0.01f) return;
            poweredTime += Time.fixedDeltaTime;
            float phase = Mathf.PingPong(poweredTime * speed / distance, 1f);
            Vector2 target = Vector2.Lerp(start, end, phase);
            Delta = target - body.position;
            body.MovePosition(target);
        }

        public void SetPowered(bool value)
        {
            powered = value; Delta = Vector2.zero;
            if (thrusters == null) thrusters = GetComponentsInChildren<ParticleSystem>();
            foreach (var thruster in thrusters) { var emission = thruster.emission; emission.enabled = value; }
        }

        public void ResetPlatform()
        {
            body.position = start;
            transform.position = start;
            poweredTime = 0f;
            Delta = Vector2.zero;
        }
    }
}
