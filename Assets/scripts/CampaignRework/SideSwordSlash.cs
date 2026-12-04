using UnityEngine;
namespace NeonVeil
{
    // A two-joint cutout rig moves the original arm pixels; it does not repaint the hero.
    public class SideSwordSlash : MonoBehaviour
    {
        [SerializeField] private Subject09Controller player;
        [SerializeField] private Subject09Combat combat;
        [SerializeField] private SpriteRenderer blade;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private SpriteRenderer armor;
        [SerializeField] private Material preservedArmorMaterial;
        [SerializeField] private Sprite rigSource;
        [SerializeField] private Material rigMaterial;
        private Animator animator;
        private Mesh mesh;
        private MeshRenderer rigRenderer;
        private MaterialPropertyBlock tint;
        private Vector2[] pixels;
        private Vector3[] vertices;
        private Transform rig;
        private bool previousAttack;
        private float started;
        private const int Columns = 48, Rows = 40;
        private static readonly Vector2 Shoulder = new Vector2(260, 366);
        private static readonly Vector2 Elbow = new Vector2(310, 365);
        private static readonly Vector2 Grip = new Vector2(403, 362);

        private void Awake()
        {
            animator = player.GetComponentInChildren<Animator>();
            var obj = new GameObject("Preserved hip-draw arm rig");rig = obj.transform;rig.SetParent(armor.transform, false);
            var filter = obj.AddComponent<MeshFilter>();rigRenderer = obj.AddComponent<MeshRenderer>();
            rigRenderer.sharedMaterial = rigMaterial;rigRenderer.sortingLayerID = armor.sortingLayerID;rigRenderer.sortingOrder = armor.sortingOrder;
            mesh = new Mesh { name = "Original armor with shoulder and elbow joints" };filter.sharedMesh = mesh;
            pixels = new Vector2[(Columns + 1) * (Rows + 1)];vertices = new Vector3[pixels.Length];var uv = new Vector2[pixels.Length];
            var triangles = new int[Columns * Rows * 6];Rect rect = rigSource.rect;
            for (int y = 0; y <= Rows; y++) for (int x = 0; x <= Columns; x++)
            {
                int i = y * (Columns + 1) + x;pixels[i] = new Vector2(rect.width * x / Columns, rect.height * y / Rows);
                uv[i] = new Vector2((rect.x + pixels[i].x) / rigSource.texture.width, (rect.y + pixels[i].y) / rigSource.texture.height);
            }
            int t = 0;for (int y = 0; y < Rows; y++) for (int x = 0; x < Columns; x++)
            {
                int i = y * (Columns + 1) + x;triangles[t++] = i;triangles[t++] = i + Columns + 1;triangles[t++] = i + 1;
                triangles[t++] = i + 1;triangles[t++] = i + Columns + 1;triangles[t++] = i + Columns + 2;
            }
            mesh.vertices = vertices;mesh.uv = uv;mesh.triangles = triangles;tint = new MaterialPropertyBlock();rigRenderer.enabled = false;
        }
        private static Vector2 Rotate(Vector2 point, Vector2 pivot, float angle)
        {
            float radians = angle * Mathf.Deg2Rad, c = Mathf.Cos(radians), s = Mathf.Sin(radians);Vector2 d = point - pivot;
            return pivot + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
        }
        private static Vector2 ArmPoint(Vector2 point, float upper, float forearm)
        {
            float arm = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(273, 300, point.x));
            arm *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(316, 335, point.y)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(402, 422, point.y)));
            float lower = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(304, 320, point.x));
            var bent = Vector2.Lerp(point, Rotate(point, Elbow, forearm), lower);
            return Vector2.Lerp(point, Rotate(bent, Shoulder, upper), arm);
        }
        private void LateUpdate()
        {
            int pose = animator.GetInteger("Pose");bool guard = pose == (int)Subject09Presentation.Pose.Parry && !player.IsDead;
            bool attack = pose == (int)Subject09Presentation.Pose.Attack && combat.IsAttacking && !player.IsDead && !player.IsPhasing;
            if (attack && !previousAttack) started = Time.time;previousAttack = attack;
            float elapsed = Time.time - started;
            bool active = attack || guard;rigRenderer.enabled = active;armor.enabled = !active;
            blade.enabled = active && (guard || elapsed < .3f);
            if (!active) return;
            // Draw across the belt, cut outwards at waist height, then recover towards the hip.
            float draw = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .16f));
            float recover = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .23f) / .09f));
            float upper = guard ? -35 : Mathf.Lerp(Mathf.Lerp(-70, -35, draw), -50, recover);
            float forearm = guard ? -5 : Mathf.Lerp(Mathf.Lerp(-70, 5, draw), -65, recover);
            for (int i = 0; i < pixels.Length; i++) vertices[i] = (ArmPoint(pixels[i], upper, forearm) - rigSource.pivot) / rigSource.pixelsPerUnit;
            mesh.vertices = vertices;mesh.RecalculateBounds();
            tint.SetColor("_Color", armor.color);rigRenderer.SetPropertyBlock(tint);
            if (!blade.enabled || frames.Length == 0) return;
            int frame = guard ? 0 : elapsed < .09f ? 0 : elapsed < .16f ? 1 : elapsed < .23f ? 2 : 3;
            blade.sprite = frames[Mathf.Min(frame, frames.Length - 1)];
            Vector2 grip = ArmPoint(Grip, upper, forearm);
            blade.transform.position = rig.TransformPoint((Vector3)((grip - rigSource.pivot) / rigSource.pixelsPerUnit));
            // The cutting edge stays at the side; there is no raised overhead stroke.
            float angle = guard ? 5 : Mathf.Lerp(-8, 5, draw);
            blade.transform.rotation = Quaternion.Euler(0, 0, angle * player.Facing);
            float handOffset = (blade.transform.position.x - player.transform.position.x) * player.Facing;
            float fullReach = Mathf.Max(2.3f, 3.4f - handOffset);
            float reach = guard ? fullReach : Mathf.Lerp(.25f, fullReach, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .11f)));
            blade.transform.localScale = new Vector3(player.Facing * reach / blade.sprite.bounds.max.x, (guard ? 1.1f : 3f) / blade.sprite.bounds.size.y, 1);
        }
        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
