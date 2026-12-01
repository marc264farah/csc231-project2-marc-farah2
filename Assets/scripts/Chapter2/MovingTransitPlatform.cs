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
        private float startedAt;
        public Vector2 Delta { get; private set; }

        private void Awake() { body = GetComponent<Rigidbody2D>(); ResetPlatform(); }

        private void FixedUpdate()
        {
            Delta = Vector2.zero;
            if (!game.CanPlay) return;
            float distance = Vector2.Distance(start, end);
            if (distance < 0.01f) return;
            float phase = Mathf.PingPong((Time.time - startedAt) * speed / distance, 1f);
            Vector2 target = Vector2.Lerp(start, end, phase);
            Delta = target - body.position;
            body.MovePosition(target);
        }

        public void ResetPlatform()
        {
            body.position = start;
            transform.position = start;
            startedAt = Time.time;
            Delta = Vector2.zero;
        }
    }
}
