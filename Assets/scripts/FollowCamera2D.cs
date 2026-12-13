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

        private bool districtRoute;

        public void SetTarget(Transform player) { target = player; }
        internal void UseDistrictRoute() { districtRoute = true; }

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
            velocity = Vector3.zero;
            transform.position = TargetPosition();
        }

        private Vector3 TargetPosition()
        {
            float y = target.position.y + offset.y;
            if (districtRoute)
            {
                // Only horizontal route progress affects framing. Leave headroom
                // above the high industrial cache and the final tower staircase.
                float x = target.position.x;
                float cache = Mathf.Min(Mathf.InverseLerp(286f, 322f, x),
                                       Mathf.InverseLerp(385f, 348f, x));
                float tower = Mathf.InverseLerp(650f, 686f, x);
                y = 1.85f + Mathf.SmoothStep(0f, 1.7f, cache)
                          + Mathf.SmoothStep(0f, 2.95f, tower);
            }
            return new Vector3(target.position.x + offset.x, Mathf.Max(minimumY, y), transform.position.z);
        }
    }
}
