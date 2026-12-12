using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class TransitProjectile : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite[] animationFrames;
        private CampaignEnemy campaignEnemy;
        private Color baseTint = new Color(1f, .7f, .25f);
        private ChapterGame game;
        private Rigidbody2D body;
        private Collider2D ownCollider;
        private Collider2D sourceCollider;
        private TransitTurret turret;
        private RailwardenBoss boss;
        private VeilheartBoss coreBoss;
        private float expiresAt;
        private float speed;
        private int damage;
        private Vector3 visualScale;
        private MaterialPropertyBlock spriteProperties;
        private bool fadeSpriteEdges;
        private Sprite lastEdgeSprite;
        public bool FromRailwarden => boss != null;
        public bool FromSovereign => coreBoss != null;
        public bool IsReflected { get; private set; }
        public Vector2 Direction { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            ownCollider = GetComponent<Collider2D>();
            visualScale = visual.transform.localScale;
        }

        public void Launch(ChapterGame chapter, Vector2 direction, float shotSpeed, int shotDamage,
            TransitTurret sourceTurret, RailwardenBoss sourceBoss)
        {
            game = chapter;
            turret = sourceTurret;
            boss = sourceBoss;
            coreBoss = null;
            campaignEnemy = null;
            BeginFlight(chapter, direction, shotSpeed, shotDamage);
        }

        public void LaunchFromEnemy(ChapterGame chapter, Vector2 direction, float shotSpeed, CampaignEnemy source)
        {
            turret = null; boss = null; coreBoss = null; campaignEnemy = source;
            BeginFlight(chapter, direction, shotSpeed, 1);
        }

        public void LaunchFromCoreBoss(ChapterGame chapter, Vector2 direction, float shotSpeed, VeilheartBoss source)
        {
            turret = null; boss = null; campaignEnemy = null; coreBoss = source;
            BeginFlight(chapter, direction, shotSpeed, 1);
        }

        private void BeginFlight(ChapterGame chapter, Vector2 direction, float shotSpeed, int shotDamage)
        {
            game = chapter;
            sourceCollider = coreBoss != null ? coreBoss.GetComponent<Collider2D>() : turret != null ? turret.GetComponent<Collider2D>() : boss != null ? boss.GetComponent<Collider2D>() : campaignEnemy.GetComponent<Collider2D>();
            Physics2D.IgnoreCollision(ownCollider, sourceCollider);
            speed = shotSpeed;
            damage = shotDamage;
            if (damage > 0 && Camera.main != null)
            {
                float x = Camera.main.WorldToViewportPoint(transform.position).x;
                if ((x < 0 && direction.x > 0) || (x > 1 && direction.x < 0)) game.WarnIncoming(x < 0);
            }
            expiresAt = Time.time + 6f;
            SetDirection(direction);
        }

        public void SetAppearance(Sprite[] frames, float width, float height, Color tint, Material edgeMaterial = null)
        {
            if (frames == null || frames.Length == 0) return;
            baseTint = visual.color = tint; animationFrames = frames; visual.sprite = frames[0];
            if (edgeMaterial != null)
            {
                visual.sharedMaterial = edgeMaterial;
                fadeSpriteEdges = true;
                spriteProperties = new MaterialPropertyBlock();
                UpdateSpriteEdges();
            }
            visualScale = new Vector3(width / frames[0].bounds.size.x, height / frames[0].bounds.size.y, 1);
            visual.transform.localScale = visualScale;
        }

        private void Update()
        {
            if (game == null || !game.CanPlay) return;
            if (Time.time >= expiresAt || (IsReflected && (sourceCollider == null || !sourceCollider.isActiveAndEnabled))) { Destroy(gameObject); return; }
            if (animationFrames != null && animationFrames.Length > 0) visual.sprite = animationFrames[(int)(Time.time * 16) % animationFrames.Length];
            if (fadeSpriteEdges && lastEdgeSprite != visual.sprite) UpdateSpriteEdges();
            visual.color = IsReflected ? new Color(0.45f, 1f, 1f) : baseTint;
            visual.transform.localScale = visualScale * (1f + 0.1f * Mathf.Sin(Time.time * 35f));
        }

        private void UpdateSpriteEdges()
        {
            // Every animated atlas cell has its own UV rectangle. Keep the soft
            // outline inside that cell so no rectangular haze is visible in flight.
            lastEdgeSprite = visual.sprite;
            var rect = visual.sprite.textureRect;
            var texture = visual.sprite.texture;
            visual.GetPropertyBlock(spriteProperties);
            spriteProperties.SetFloat("_TintEnergy", 1f);
            spriteProperties.SetVector("_UVRect", new Vector4(rect.x / texture.width, rect.y / texture.height,
                rect.width / texture.width, rect.height / texture.height));
            visual.SetPropertyBlock(spriteProperties);
        }

        public void Reflect(Collider2D playerCollider)
        {
            IsReflected = true;
            // Recolour luminance, since multiplying amber or green pixels by cyan loses the blue channel.
            var energy = playerCollider.GetComponent<PlayerShield>()?.EnergyMaterial;
            if (energy != null && !fadeSpriteEdges && visual.sprite != null && !visual.sprite.packed)
            {
                visual.sharedMaterial = energy;
                fadeSpriteEdges = true;
                spriteProperties = new MaterialPropertyBlock();
                UpdateSpriteEdges();
            }
            visual.color = new Color(.32f, 1f, 1f);
            var echo = new GameObject("Return streak").AddComponent<SpriteRenderer>();
            echo.transform.SetParent(visual.transform, false);
            echo.transform.localPosition = Vector3.left * visual.sprite.bounds.size.x * .45f;
            echo.transform.localScale = new Vector3(.8f, .55f, 1);
            echo.sprite = visual.sprite;
            echo.sharedMaterial = visual.sharedMaterial;
            if (fadeSpriteEdges) echo.SetPropertyBlock(spriteProperties);
            echo.color = new Color(.18f, .9f, 1, .4f);
            echo.sortingLayerID = visual.sortingLayerID;
            echo.sortingOrder = visual.sortingOrder - 1;
            if (sourceCollider == null || !sourceCollider.isActiveAndEnabled)
            {
                Destroy(gameObject);
                return;
            }
            Physics2D.IgnoreCollision(ownCollider, sourceCollider, false);
            Physics2D.IgnoreCollision(ownCollider, playerCollider, true);
            Vector2 target = coreBoss != null ? coreBoss.CorePosition : boss != null ? boss.CorePosition : turret != null ? (Vector2)turret.transform.position + Vector2.up * .7f : campaignEnemy.ReflectionTarget;
            expiresAt = Time.time + 5f;
            speed *= 1.3f;
            SetDirection(target - body.position);
        }

        // A reflected shot tracks the shooter during its return, including strafing flyers.
        private void FixedUpdate()
        {
            if (!IsReflected || game == null || !game.CanPlay || campaignEnemy == null ||
                sourceCollider == null || !sourceCollider.isActiveAndEnabled) return;
            Vector2 delta = campaignEnemy.ReflectionTarget - body.position;
            if (delta.sqrMagnitude > .01f) SetDirection(delta);
        }

        private void SetDirection(Vector2 direction)
        {
            Direction = direction.normalized;
            body.linearVelocity = Direction * speed;
            visual.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (game == null || !game.CanPlay) return;
            var player = other.GetComponent<Subject09Controller>();
            if (!IsReflected && player != null)
            {
                var parry = player.GetComponent<EnergyParry>();
                if (parry != null && parry.TryReflect(this)) return;
                player.TakeDamage(damage, transform.position);
                Destroy(gameObject);
            }
            else if (IsReflected && other == sourceCollider)
            {
                if (coreBoss != null) coreBoss.ReceiveReflection();
                else if (boss != null) boss.ReceiveReflection();
                else if (turret != null) turret.ReceiveReflection();
                else campaignEnemy.ReceiveReflection();
                Destroy(gameObject);
            }
            else if (other.gameObject.layer == 0 && !other.isTrigger) Destroy(gameObject);
        }
    }
}
