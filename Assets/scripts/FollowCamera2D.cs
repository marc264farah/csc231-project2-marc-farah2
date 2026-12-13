using UnityEngine;

namespace NeonVeil
{
    public class FollowCamera2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(2f, 1.5f);
        [SerializeField] private float smoothTime = 0.15f;
        [SerializeField] private float minimumY = 2f;
        private Vector3 velocity;

        private Subject09Controller groundedTarget;
        private float landingHeight;

        public void SetTarget(Transform player)
        {
            target = player;
            groundedTarget = null;
        }

        internal void FollowLandingHeight(Subject09Controller player)
        {
            groundedTarget = player;
            if (target != null) landingHeight = target.position.y;
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, TargetPosition(), ref velocity, smoothTime);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            landingHeight = target.position.y;
            velocity = Vector3.zero;
            transform.position = TargetPosition();
        }

        private Vector3 TargetPosition()
        {
            float y = target.position.y;
            if (groundedTarget != null)
            {
                // Track the floor through a jump. Keep the player in view on long
                // drops or launches above the normal jump arc.
                if (groundedTarget.IsGrounded) landingHeight = y;
                y = Mathf.Clamp(landingHeight, y - 3.2f, y + 2.4f);
            }
            return new Vector3(target.position.x + offset.x,
                Mathf.Max(minimumY, y + offset.y), transform.position.z);
        }
    }
}
