using UnityEngine;

namespace NeonVeil
{
    // FollowCamera2D applies its movement in LateUpdate first.
    [DefaultExecutionOrder(100)]
    public class NeonParallax : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform farLayer;
        [SerializeField] private Transform middleLayer;
        [SerializeField] private Transform nearLayer;
        [SerializeField] private Vector2 farFollow = new Vector2(0.84f, 0.64f);
        [SerializeField] private Vector2 middleFollow = new Vector2(0.55f, 0.40f);
        [SerializeField] private Vector2 nearFollow = new Vector2(0.27f, 0.22f);

        private Vector3 lastCameraPosition;
        private bool district;

        // These original 8.7-unit strips predate the wider camera. Scale their
        // spacing together with the artwork so neither the seams nor the cropped
        // top/bottom edges show through the gaps between decks.
        private static void FitDistrictStrip(Transform layer, string prefix)
        {
            if (layer == null) return;
            foreach (Transform tile in layer)
            {
                if (!tile.name.StartsWith(prefix, System.StringComparison.Ordinal)) continue;
                Vector3 p = tile.localPosition;
                tile.localPosition = new Vector3(p.x * 1.6f, p.y + .38f, p.z);
                tile.localScale = Vector3.Scale(tile.localScale, new Vector3(1.6f, 1.6f, 1));
                if (tile.TryGetComponent<SpriteRenderer>(out var art)) art.color *= new Color(.85f, .89f, .94f, 1f);
            }
        }

        public void Setup(Transform camera, Transform far, Transform middle, Transform near)
        {
            cameraTransform = camera;
            farLayer = far;
            middleLayer = middle;
            nearLayer = near;
        }

        // Capture the authored origin before Continue or a practice fight snaps the camera.
        private void Awake()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            if (cameraTransform == null)
            {
                enabled = false;
                return;
            }

            lastCameraPosition = cameraTransform.position;
            district = nearLayer != null && nearLayer.name == "Near Infrastructure";
            if (district)
            {
                FitDistrictStrip(middleLayer, "Painted city facades");
                FitDistrictStrip(nearLayer, "Painted infrastructure");
            }
        }

        private void LateUpdate()
        {
            Vector3 delta = cameraTransform.position - lastCameraPosition;
            lastCameraPosition = cameraTransform.position;

            if (district)
            {
                // Keep a fixed screen height for the skyline even through the tower
                // ascent. Absolute placement also makes backtracking reversible.
                PanDistrict(farLayer, delta.x * farFollow.x, 1.85f);
                PanDistrict(middleLayer, PlayOptions.QuietMotion ? 0f : delta.x * middleFollow.x, 1.73f);
                PanDistrict(nearLayer, PlayOptions.QuietMotion ? 0f : delta.x * nearFollow.x, 1.58f);
                return;
            }

            MoveLayer(farLayer, delta, farFollow);
            if (PlayOptions.QuietMotion) return;
            MoveLayer(middleLayer, delta, middleFollow);
            MoveLayer(nearLayer, delta, nearFollow);
        }

        private void PanDistrict(Transform layer, float travel, float center)
        {
            if (layer == null) return;
            Vector3 position = layer.position;
            position.x += travel;
            position.y = cameraTransform.position.y - center;
            layer.position = position;
        }

        private static void MoveLayer(Transform layer, Vector3 delta, Vector2 follow)
        {
            if (layer != null)
                layer.position += new Vector3(delta.x * follow.x, delta.y * follow.y, 0f);
        }
    }
}
