using UnityEngine;

namespace NeonVeil
{
    // Feedback is separate from the enemy state machine, so a blocked hit cannot restart an attack.
    public class CombatFeedback : MonoBehaviour
    {
        public enum FeedbackTheme { Automatic, Metal, Alien }
        [SerializeField] private FeedbackTheme theme;
        [SerializeField] private Sprite blockedSparkArt;
        [SerializeField] private Sprite robotDefeatArt;
        [SerializeField] private Sprite alienDefeatArt;
        [SerializeField] private AudioClip blockedSound;
        [SerializeField] private AudioClip robotDefeatSound;
        [SerializeField] private AudioClip alienDefeatSound;
        private ChapterGame game;
        private Subject09Controller player;
        private float nextBlockedAt;
        private bool suppressDefeat;
        public bool DefeatEffectsSuppressed => suppressDefeat;

        private void Awake()
        {
            game = FindAnyObjectByType<ChapterGame>();
            player = FindAnyObjectByType<Subject09Controller>();
        }

        public void SuppressDefeatEffects(bool suppress = true) { suppressDefeat = suppress; }

        public bool UsesAlienTheme(SpriteRenderer source)
        {
            if (theme != FeedbackTheme.Automatic) return theme == FeedbackTheme.Alien;
            var enemy = GetComponent<CampaignEnemy>();
            if (enemy != null) return enemy.Kind == CampaignEnemy.EnemyKind.CarapaceBrute || enemy.Kind == CampaignEnemy.EnemyKind.SporeWeaver;
            if (GetComponent<VeilheartBoss>() != null) return true;
            if (source == null || source.sprite == null) return false;
            string artName = source.sprite.texture.name.ToLowerInvariant();
            return artName.Contains("mimic") || artName.Contains("crawler") || artName.Contains("alien");
        }

        public void PlayBlocked(SpriteRenderer source)
        {
            if ((game != null && !game.CanPlay) || Time.time < nextBlockedAt || source == null) return;
            nextBlockedAt = Time.time + .11f;
            Vector2 contact = source.bounds.center;
            Vector2 towardPlayer = Vector2.left;
            var target = GetComponent<Collider2D>();
            if (player != null)
            {
                Vector2 from = player.transform.position;
                var sword = player.GetComponent<SideSwordSlash>();
                if (sword != null && sword.TryGetBladeSegment(out Vector2 grip, out _)) from = grip;
                contact = target != null ? target.ClosestPoint(from) : (Vector2)source.bounds.ClosestPoint(from);
                towardPlayer = (from - contact).normalized;
                if (towardPlayer.sqrMagnitude < .01f) towardPlayer = Vector2.right * -player.Facing;
            }
            SpawnArt(blockedSparkArt, source, contact, .65f, .19f, new Color(.75f, .9f, 1f, .95f), towardPlayer * .45f, .2f);
            // Without a wired flash, two tiny pieces still use the enemy's painted armor rather than a square fallback.
            if (blockedSparkArt == null) SpawnPieces(source, false, true, contact, towardPlayer);
            if (blockedSound != null) SpawnSound(blockedSound, contact, .42f, 1.18f);
            else NeonAudio.Instance?.PlayBladeImpact(false);
        }

        public void PlayDefeat(SpriteRenderer source)
        {
            if (suppressDefeat || (game != null && !game.CanPlay) || source == null || source.sprite == null) return;
            bool alien = UsesAlienTheme(source);
            Vector2 center = source.bounds.center;
            SpawnArt(alien ? alienDefeatArt : robotDefeatArt, source, center, alien ? 1.35f : 1.5f,
                alien ? .42f : .30f, alien ? new Color(.72f, .42f, 1f, .85f) : new Color(1f, .8f, .5f, .95f),
                alien ? Vector2.down * .18f : Vector2.up * .18f, alien ? .35f : .6f);
            SpawnPieces(source, alien, false, center, Vector2.zero);
            var sound = alien ? alienDefeatSound : robotDefeatSound;
            if (sound != null) SpawnSound(sound, center, alien ? .38f : .45f, alien ? .85f : .92f);
        }

        private static void SpawnArt(Sprite art, SpriteRenderer source, Vector2 position, float width, float duration, Color color, Vector2 velocity, float growth)
        {
            if (art == null) return;
            var effect = NewEffect("Painted combat flash", source, art);
            effect.transform.position = position;
            effect.transform.localScale = Vector3.one * width / Mathf.Max(.01f, art.bounds.size.x);
            effect.GetComponent<CombatFeedbackBurst>().Initialize(effect, velocity, 0, duration, 0, growth, color, null);
        }

        private static SpriteRenderer NewEffect(string name, SpriteRenderer source, Sprite sprite)
        {
            var effect = new GameObject(name, typeof(SpriteRenderer), typeof(CombatFeedbackBurst)).GetComponent<SpriteRenderer>();
            effect.sprite = sprite;
            effect.sortingLayerID = source.sortingLayerID;
            effect.sortingOrder = source.sortingOrder + 7;
            return effect;
        }

        private static void SpawnPieces(SpriteRenderer source, bool alien, bool blocked, Vector2 contact, Vector2 direction)
        {
            if (source.sprite == null) return;
            var original = source.sprite;
            Rect rect = original.rect;
            int count = blocked ? 2 : 6;
            for (int i = 0; i < count; i++)
            {
                Rect piece;
                if (blocked)
                    piece = new Rect(rect.x + rect.width * (.38f + i * .08f), rect.y + rect.height * .5f, rect.width * .07f, rect.height * .07f);
                else
                    piece = new Rect(rect.x + i % 3 * rect.width / 3, rect.y + i / 3 * rect.height / 2, rect.width / 3, rect.height / 2);
                var fragment = Sprite.Create(original.texture, piece, new Vector2(.5f, .5f), original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                fragment.name = blocked ? "Painted armor chip" : alien ? "Painted carapace fragment" : "Painted metal fragment";
                var effect = NewEffect(fragment.name, source, fragment);
                Vector2 offset = (piece.center - rect.position - original.pivot) / original.pixelsPerUnit;
                if (source.flipX) offset.x *= -1;
                if (source.flipY) offset.y *= -1;
                effect.transform.SetPositionAndRotation(blocked ? (Vector3)contact : source.transform.TransformPoint(offset), source.transform.rotation);
                effect.transform.localScale = source.transform.lossyScale;
                effect.flipX = source.flipX;
                effect.flipY = source.flipY;
                float x = i % 3 - 1;
                Vector2 velocity = blocked ? direction * (1.5f + i * .35f) + Vector2.up * (.6f + i * .2f)
                    : alien ? new Vector2(x * .6f, -.3f + i / 3 * .2f)
                    : new Vector2(x * (1.25f + i / 3 * .25f), 1.1f + (i % 2) * .8f);
                var tint = alien ? new Color(.8f, .5f, 1f, .95f) : new Color(1f, .92f, .8f, .95f);
                effect.GetComponent<CombatFeedbackBurst>().Initialize(effect, velocity, (i % 2 == 0 ? -1 : 1) * (alien ? 55 : 140),
                    blocked ? .22f : alien ? .48f : .42f, blocked ? -6f : alien ? -5f : -8f, alien ? -.35f : -.12f, tint, fragment);
            }
        }

        private static void SpawnSound(AudioClip clip, Vector2 position, float gain, float pitch)
        {
            var effect = new GameObject("Combat feedback sound", typeof(AudioSource));
            effect.transform.position = position;
            var audio = effect.GetComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            audio.pitch = pitch;
            audio.volume = (NeonAudio.Instance != null ? NeonAudio.Instance.EffectsVolume * .8f : .576f) * gain;
            audio.PlayOneShot(clip);
            Destroy(effect, clip.length / Mathf.Max(.1f, pitch) + .05f);
        }
    }

    // Detached fragments finish even after the defeated actor has been disabled.
    public sealed class CombatFeedbackBurst : MonoBehaviour
    {
        private SpriteRenderer visual;
        private Sprite ownedSprite;
        private Vector2 velocity;
        private Vector3 initialScale;
        private Color tint;
        private float spin, duration, gravity, growth, elapsed;
        public void Initialize(SpriteRenderer renderer, Vector2 motion, float angularSpeed, float lifetime, float acceleration, float scaleGrowth, Color color, Sprite temporarySprite)
        {
            visual = renderer; ownedSprite = temporarySprite; velocity = motion; spin = angularSpeed;
            duration = lifetime; gravity = acceleration; growth = scaleGrowth; tint = color;
            initialScale = transform.localScale;
            visual.color = tint;
            Destroy(gameObject, lifetime + .02f);
        }
        private void Update()
        {
            if (visual == null || duration <= 0) return;
            float step = Time.deltaTime;
            elapsed += step;
            velocity.y += gravity * step;
            transform.position += (Vector3)(velocity * step);
            transform.Rotate(0, 0, spin * step);
            float progress = Mathf.Clamp01(elapsed / duration);
            transform.localScale = initialScale * Mathf.Max(.05f, 1 + growth * progress);
            var color = tint;
            color.a *= 1 - progress * progress;
            visual.color = color;
        }
        private void OnDestroy() { if (ownedSprite != null) Destroy(ownedSprite); }
    }
}
