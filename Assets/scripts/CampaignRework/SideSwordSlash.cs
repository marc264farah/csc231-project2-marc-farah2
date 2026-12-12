using UnityEngine;
namespace NeonVeil
{
    // Retains the original overhead poses and uses the same blue sword for attacking and parrying.
    [DefaultExecutionOrder(100)]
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
        [SerializeField] private Sprite originalBlueBlade;
        [SerializeField] private SpriteRenderer trail;
        [SerializeField] private Material overheadArmorMaterial;
        [SerializeField, Min(.1f)] private float swordLength = 1.2f;
        private MaterialPropertyBlock overheadProperties;
        private static readonly Vector2[] OverheadGrips = { new Vector2(273, 450), new Vector2(426, 435), new Vector2(430, 381), new Vector2(352, 241) };
        private static readonly float[] OverheadAngles = { 155.8f, 58f, 4f, -34f };
        public float SwordLength => swordLength;
        private Animator animator;
        private Subject09Presentation presentation;
        private Material normalArmorMaterial;
        private Mesh mesh;
        private MeshRenderer rigRenderer;
        private MaterialPropertyBlock tint;
        private Vector2[] pixels;
        private Vector3[] vertices;
        private Transform rig;
        private bool hasBladeSegment;
        private Vector2 bladeGrip, bladeTip;
        public bool TryGetBladeSegment(out Vector2 grip, out Vector2 tip)
        {
            grip = bladeGrip; tip = bladeTip;
            return hasBladeSegment && blade != null && blade.enabled && presentation != null && presentation.IsAttackAction;
        }
        private const int Columns = 48, Rows = 40;
        private static readonly Vector2 Shoulder = new Vector2(260, 366);
        private static readonly Vector2 Elbow = new Vector2(310, 365);
        private static readonly Vector2 Grip = new Vector2(403, 362);

        private void Awake()
        {
            overheadProperties = new MaterialPropertyBlock();
            animator = player.GetComponentInChildren<Animator>();
            presentation = player.GetComponent<Subject09Presentation>();normalArmorMaterial = armor.sharedMaterial;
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
            hasBladeSegment = false;
            int pose = animator.GetInteger("Pose");
            bool guard = !player.IsDead && !presentation.IsAttackAction && (presentation.IsParryAction || pose == (int)Subject09Presentation.Pose.Parry);
            int frame = -1;const string prefix = "Subject09_SlashRebuilt_";
            if (armor.sprite != null && armor.sprite.name.StartsWith(prefix)) int.TryParse(armor.sprite.name.Substring(prefix.Length), out frame);
            bool overhead = !player.IsDead && !guard && frame >= 0 && frame < 4 && overheadArmorMaterial != null && (presentation.IsAttackAction || pose == (int)Subject09Presentation.Pose.Attack);
            bool sidePose = armor.sprite != null && armor.sprite.name == "Subject09_SideStrikePreserved";
            armor.sharedMaterial = overhead ? overheadArmorMaterial : sidePose ? preservedArmorMaterial : normalArmorMaterial;
            rigRenderer.enabled = guard;armor.enabled = !guard;blade.enabled = guard || overhead;
            if (trail != null) trail.enabled = false;
            if (overhead)
            {
                Vector2 grip = OverheadGrips[frame];float angle = OverheadAngles[frame];float radians = angle * Mathf.Deg2Rad;
                if (overheadProperties == null) overheadProperties = new MaterialPropertyBlock();
                armor.GetPropertyBlock(overheadProperties);
                overheadProperties.SetVector("_FrameOrigin", new Vector4(armor.sprite.rect.x, armor.sprite.rect.y, 0, 0));
                overheadProperties.SetVector("_BladeOrigin", new Vector4(grip.x, grip.y, 0, 0));
                overheadProperties.SetVector("_BladeAxis", new Vector4(Mathf.Cos(radians), Mathf.Sin(radians), 0, 0));
                overheadProperties.SetFloat("_UpperBlade", frame < 2 ? 1 : 0);
                armor.SetPropertyBlock(overheadProperties);
                SetBlade(armor.transform.TransformPoint((Vector3)((grip - armor.sprite.pivot) / armor.sprite.pixelsPerUnit)), angle);
                return;
            }
            if (!guard) return;
            for (int i = 0; i < pixels.Length; i++) vertices[i] = (ArmPoint(pixels[i], -35, -5) - rigSource.pivot) / rigSource.pixelsPerUnit;
            mesh.vertices = vertices;mesh.RecalculateBounds();
            tint.SetColor("_Color", armor.color);rigRenderer.SetPropertyBlock(tint);
            Vector2 parryGrip = ArmPoint(Grip, -35, -5);
            SetBlade(rig.TransformPoint((Vector3)((parryGrip - rigSource.pivot) / rigSource.pixelsPerUnit)), 5);
        }
        private void SetBlade(Vector3 grip, float angle)
        {
            hasBladeSegment = true;
            bladeGrip = grip;
            float radians = angle * Mathf.Deg2Rad;
            bladeTip = (Vector2)grip + new Vector2(Mathf.Cos(radians) * player.Facing, Mathf.Sin(radians)) * swordLength;
            blade.sprite = originalBlueBlade;blade.color = Color.white;blade.sortingOrder = armor.sortingOrder + 2;
            blade.transform.position = grip;
            blade.transform.rotation = Quaternion.Euler(0, 0, (angle - 155.8f) * player.Facing);
            float size = swordLength / (new Vector2(151, 68).magnitude / originalBlueBlade.pixelsPerUnit);
            blade.transform.localScale = new Vector3(player.Facing * size, size, 1);
        }
        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
