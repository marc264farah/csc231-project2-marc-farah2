using System;
using UnityEngine;

namespace NeonVeil
{
    // Decoration only: every target is behind gameplay and has no physics component.
    public sealed class DistrictAmbientMotion : MonoBehaviour
    {
        public enum MotionKind { Freight, Machinery, Growth, HangingCable, Reactor }

        [Serializable]
        public sealed class MotionItem
        {
            public Transform target;
            public SpriteRenderer visual;
            public MotionKind kind;
            public Vector2 travel = Vector2.zero;
            public float frequency = .65f;
            public float phase;
            public float rotation = .4f;
            public float breathing = .009f;
            public float cycleSeconds = 26f;
            public float crossingSeconds = 10f;
            public float parallax = .1f;
            public float visibilityDistance = 35f;
            public bool arena;
            public bool continuousFreight;
            public Vector2 routeStart, routeEnd;
            public float routeSpeed = 1.8f;
            public float offscreenMargin = 2.5f;
        }

        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private VeilheartBoss boss;
        [SerializeField] private MotionItem[] motionItems = new MotionItem[0];

        private sealed class RestPose
        {
            public MotionItem item;
            public Vector3 position, scale, worldAnchor;
            public Quaternion rotation;
            public Color color;
            public bool rendererEnabled, activeSelf;
            public Mesh mesh;
            public MeshRenderer meshRenderer;
            public Vector3[] vertices, deformed;
            public Vector2[] grid;
            public MaterialPropertyBlock properties;
            public float routeT;
            public int routeDirection;
        }

        private RestPose[] rest;
        private Material growthMaterial;
        private Camera viewCamera;
        private float elapsed, arenaElapsed, arenaIntensity, arenaPower = 1f;
        private bool resetOnResume, arenaPoweredDown, started;
        public float AmbientClock => elapsed;
        public float ArenaIntensity => arenaIntensity;
        public bool IsArenaPoweredDown => arenaPoweredDown;
        public int VisibleMotionCount { get; private set; }

        public void Configure(ChapterGame owner, Subject09Controller subject, Transform camera,
            VeilheartBoss arenaBoss, MotionItem[] items)
        {
            game = owner; player = subject; cameraTransform = camera; boss = arenaBoss;
            motionItems = items ?? new MotionItem[0];
        }

        private void Awake()
        {
            if (game == null || player == null) { enabled = false; return; }
            viewCamera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
            rest = new RestPose[motionItems.Length];
            for (int i = 0; i < motionItems.Length; i++)
            {
                var item = motionItems[i];
                if (item == null || item.target == null || item.visual == null) continue;
                var pose = new RestPose
                {
                    item = item, position = item.target.localPosition, scale = item.target.localScale,
                    rotation = item.target.localRotation, worldAnchor = item.target.position,
                    color = item.visual.color, rendererEnabled = item.visual.enabled, activeSelf = item.target.gameObject.activeSelf
                };
                rest[i] = pose;
                if (item.kind == MotionKind.Growth || item.kind == MotionKind.Reactor) CreateBreathingMesh(pose);
            }
            ResetAmbience();
        }

        private void OnEnable()
        {
            if (rest != null) ResetAmbience();
        }

        private void Start()
        {
            // Every scene Awake has finished, so the boss health is initialized now.
            started = true;
            ResetAmbience();
        }

        private void Update()
        {
            if (PlayOptions.QuietMotion || rest == null || game == null || player == null) return;
            if (!game.CanPlay || player.IsDead)
            {
                if (player.IsDead || game.State == ChapterGame.GameState.Dying ||
                    game.State == ChapterGame.GameState.GameOver) resetOnResume = true;
                return;
            }
            if (resetOnResume) ResetAmbience();
            elapsed += Time.deltaTime;
            if (boss != null && boss.IsDefeated) PowerDownArena();
            float target = !arenaPoweredDown && boss != null && boss.IsActive && boss.Phase == 2 ? 1f : 0f;
            arenaIntensity = Mathf.MoveTowards(arenaIntensity, target, Time.deltaTime * .8f);
            arenaPower = Mathf.MoveTowards(arenaPower, arenaPoweredDown ? 0f : 1f, Time.deltaTime * .45f);
            arenaElapsed += Time.deltaTime * Mathf.Lerp(.12f, 1f, arenaPower) * (1f + arenaIntensity * 1.8f);
            VisibleMotionCount = 0;
            Vector3 view = cameraTransform != null ? cameraTransform.position : player.transform.position;
            foreach (var pose in rest) if (pose != null) Animate(pose, view);
        }

        private void Animate(RestPose pose, Vector3 view)
        {
            var item = pose.item;
            if (item.target == null || item.visual == null) return;
            if (item.kind == MotionKind.Freight && item.continuousFreight)
            {
                AnimateFreight(pose, view);
                return;
            }
            bool visible = Mathf.Abs(view.x - pose.worldAnchor.x) <= item.visibilityDistance;
            Vector3 position = pose.position;
            float clock = item.arena ? arenaElapsed : elapsed;
            float alert = item.arena ? arenaIntensity : 0f;
            float wave = Mathf.Sin(clock * item.frequency + item.phase);
            position.x += Mathf.Clamp(view.x - pose.worldAnchor.x, -32f, 32f) * item.parallax;
            if (item.kind == MotionKind.Freight)
            {
                float cycle = Mathf.Max(item.crossingSeconds + 2f, item.cycleSeconds);
                float progress = Mathf.Repeat(elapsed + item.phase, cycle) / Mathf.Max(.1f, item.crossingSeconds);
                visible &= progress < 1f;
                position += (Vector3)(item.travel * (progress - .5f));
            }
            else
            {
                position += (Vector3)(item.travel * wave);
                if (item.arena)
                    position += new Vector3(Mathf.Sin(clock * 21f + item.phase) * alert * .018f,
                        Mathf.Sin(clock * 17f + item.phase) * alert * .009f, 0f);
            }
            if (item.target.gameObject.activeSelf != visible) item.target.gameObject.SetActive(visible);
            item.target.localPosition = position;
            item.target.localRotation = pose.rotation * Quaternion.Euler(0, 0,
                item.kind == MotionKind.HangingCable ? wave * item.rotation * (1f + alert * 2f) : 0f);
            item.target.localScale = pose.scale;
            float flicker = 1f;
            if (item.arena)
            {
                // Local painted lights fluctuate; the scene palette and playable art stay untouched.
                flicker = Mathf.Lerp(.58f, 1f, arenaPower) *
                    (1f - alert * (.035f + .045f * Mathf.Sin(clock * 13f + item.phase)));
            }
            else if (item.kind != MotionKind.Freight) flicker = .97f + wave * .03f;
            Color color = new Color(pose.color.r * flicker, pose.color.g * flicker, pose.color.b * flicker, pose.color.a);
            item.visual.color = color;
            item.visual.enabled = visible && pose.rendererEnabled && pose.meshRenderer == null;
            if (pose.meshRenderer != null)
            {
                pose.meshRenderer.enabled = visible && pose.rendererEnabled;
                pose.properties.SetColor("_Color", color);
                pose.meshRenderer.SetPropertyBlock(pose.properties);
                if (visible) DeformGrowth(pose, clock, alert);
            }
            if (visible) VisibleMotionCount++;
        }

        private void AnimateFreight(RestPose pose, Vector3 view)
        {
            var item = pose.item;
            float distance = Vector2.Distance(item.routeStart, item.routeEnd);
            if (distance < .01f) return;
            float next = pose.routeT + pose.routeDirection * Mathf.Max(.05f, item.routeSpeed) * Time.deltaTime / distance;
            if (next > 1 || next < 0)
            {
                bool atRight = next > 1;
                Vector3 endpoint = atRight ? (Vector3)item.routeEnd : item.routeStart;
                Vector3 opposite = atRight ? (Vector3)item.routeStart : item.routeEnd;
                // A wrap is allowed only after the ENTIRE carrier has left the expanded view,
                // and when its new position is also outside it. Moving cameras cannot expose a teleport.
                if (FreightOutsideView(pose, endpoint, view, item.offscreenMargin)
                    && FreightOutsideView(pose, opposite, view, item.offscreenMargin))
                    next = atRight ? next - 1 : next + 1;
                else
                {
                    // A visible loading dock is a continuous shuttle turnaround, never a disappearing carrier.
                    next = atRight ? 2 - next : -next;
                    pose.routeDirection *= -1;
                }
            }
            pose.routeT = Mathf.Clamp01(next);
            item.target.position = Vector2.Lerp(item.routeStart, item.routeEnd, pose.routeT);
            item.target.localRotation = pose.rotation;
            item.target.localScale = pose.scale;
            item.visual.color = pose.color;
            item.visual.enabled = pose.rendererEnabled;
            // Three carriers are cheap; Unity culls their renderers against the camera itself.
            // Do not toggle objects from fixed-distance or elapsed-time tests while they can be seen.
            if (!FreightOutsideView(pose, item.target.position, view, 0)) VisibleMotionCount++;
        }

        private bool FreightOutsideView(RestPose pose, Vector3 candidate, Vector3 view, float margin)
        {
            Bounds bounds = pose.item.visual.bounds;
            bounds.center += candidate - pose.item.target.position;
            float halfHeight = viewCamera != null && viewCamera.orthographic ? viewCamera.orthographicSize : 9f;
            float halfWidth = viewCamera != null ? halfHeight * viewCamera.aspect : 16f;
            margin = Mathf.Max(0, margin);
            return bounds.max.x < view.x - halfWidth - margin || bounds.min.x > view.x + halfWidth + margin
                || bounds.max.y < view.y - halfHeight - margin || bounds.min.y > view.y + halfHeight + margin;
        }

        private void CreateBreathingMesh(RestPose pose)
        {
            Sprite sprite = pose.item.visual.sprite;
            Shader shader = Shader.Find("Sprites/Default");
            if (sprite == null || shader == null) return;
            if (growthMaterial == null) growthMaterial = new Material(shader) { name = "Ambient painted growth (runtime)" };
            const int columns = 10, rows = 12;
            int count = (columns + 1) * (rows + 1);
            pose.vertices = new Vector3[count]; pose.deformed = new Vector3[count]; pose.grid = new Vector2[count];
            var uv = new Vector2[count]; var colors = new Color[count];
            Rect rect = sprite.textureRect;
            Vector2 size = sprite.rect.size / sprite.pixelsPerUnit;
            Vector2 minimum = -sprite.pivot / sprite.pixelsPerUnit;
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                int index = y * (columns + 1) + x;
                float u = x / (float)columns, v = y / (float)rows;
                pose.grid[index] = new Vector2(u, v);
                pose.vertices[index] = new Vector3(minimum.x + u * size.x, minimum.y + v * size.y, 0);
                uv[index] = new Vector2((rect.x + u * rect.width) / sprite.texture.width,
                    (rect.y + v * rect.height) / sprite.texture.height);
                colors[index] = Color.white;
            }
            var triangles = new int[columns * rows * 6];
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                int vertex = y * (columns + 1) + x, index = (y * columns + x) * 6;
                triangles[index] = vertex; triangles[index + 1] = vertex + columns + 1; triangles[index + 2] = vertex + 1;
                triangles[index + 3] = vertex + 1; triangles[index + 4] = vertex + columns + 1; triangles[index + 5] = vertex + columns + 2;
            }
            pose.mesh = new Mesh { name = "Anchored painted reactor breathing" };
            pose.mesh.vertices = pose.vertices; pose.mesh.uv = uv; pose.mesh.colors = colors; pose.mesh.triangles = triangles;
            var bounds = sprite.bounds; bounds.Expand(.3f); pose.mesh.bounds = bounds;
            var obj = new GameObject("Animated painted growth");
            obj.transform.SetParent(pose.item.visual.transform, false);
            obj.AddComponent<MeshFilter>().sharedMesh = pose.mesh;
            pose.meshRenderer = obj.AddComponent<MeshRenderer>();
            pose.meshRenderer.sharedMaterial = growthMaterial;
            pose.meshRenderer.sortingLayerID = pose.item.visual.sortingLayerID;
            pose.meshRenderer.sortingOrder = pose.item.visual.sortingOrder;
            pose.properties = new MaterialPropertyBlock();
            pose.properties.SetTexture("_MainTex", sprite.texture);
            pose.properties.SetColor("_Color", pose.color);
            pose.meshRenderer.SetPropertyBlock(pose.properties);
            pose.item.visual.enabled = false;
        }

        private static void DeformGrowth(RestPose pose, float clock, float alert)
        {
            Vector3 size = pose.item.visual.sprite.bounds.size;
            float wave = Mathf.Sin(clock * pose.item.frequency + pose.item.phase);
            for (int i = 0; i < pose.vertices.Length; i++)
            {
                Vector2 uv = pose.grid[i];
                // Center reactor, perimeter and attachment points remain fixed.
                float side = Mathf.Abs(uv.x - .5f) * 2f;
                float wings = Mathf.Sin(side * Mathf.PI) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, .65f, side));
                float anchor = Mathf.Sin(uv.y * Mathf.PI);
                Vector3 vertex = pose.vertices[i];
                vertex.x += Mathf.Sign(uv.x - .5f) * wings * anchor * wave * size.x *
                    pose.item.breathing * (1f + alert * 1.2f);
                vertex.y += wings * anchor * Mathf.Sin(clock * .6f + uv.x * 5f + pose.item.phase) *
                    size.y * pose.item.breathing * .18f;
                pose.deformed[i] = vertex;
            }
            pose.mesh.vertices = pose.deformed;
        }

        public void PowerDownArena() { arenaPoweredDown = true; }

        public void ResetAmbience()
        {
            elapsed = arenaElapsed = arenaIntensity = 0f; arenaPower = 1f;
            arenaPoweredDown = started && boss != null && boss.IsDefeated;
            resetOnResume = false; VisibleMotionCount = 0;
            if (rest == null) return;
            foreach (var pose in rest)
            {
                if (pose == null || pose.item.target == null || pose.item.visual == null) continue;
                pose.item.target.gameObject.SetActive(pose.activeSelf);
                pose.item.target.localPosition = pose.position; pose.item.target.localRotation = pose.rotation;
                if (pose.item.continuousFreight)
                {
                    pose.routeT = Mathf.Clamp01(pose.item.phase);
                    pose.routeDirection = pose.item.travel.x < 0 ? -1 : 1;
                    pose.item.target.position = Vector2.Lerp(pose.item.routeStart, pose.item.routeEnd, pose.routeT);
                }
                pose.item.target.localScale = pose.scale; pose.item.visual.color = pose.color;
                pose.item.visual.enabled = pose.rendererEnabled && pose.meshRenderer == null;
                if (pose.meshRenderer != null)
                {
                    pose.meshRenderer.enabled = pose.rendererEnabled;
                    pose.mesh.vertices = pose.vertices;
                    pose.properties.SetColor("_Color", pose.color);
                    pose.meshRenderer.SetPropertyBlock(pose.properties);
                }
            }
        }

        private void OnDisable()
        {
            if (rest == null) return;
            foreach (var pose in rest)
            {
                if (pose == null || pose.item.target == null || pose.item.visual == null) continue;
                pose.item.target.gameObject.SetActive(pose.activeSelf);
                pose.item.target.localPosition = pose.position; pose.item.target.localRotation = pose.rotation;
                pose.item.target.localScale = pose.scale; pose.item.visual.color = pose.color;
                pose.item.visual.enabled = pose.rendererEnabled;
                if (pose.meshRenderer != null) pose.meshRenderer.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (rest != null)
                foreach (var pose in rest) if (pose != null && pose.mesh != null) Destroy(pose.mesh);
            if (growthMaterial != null) Destroy(growthMaterial);
        }
    }
}

