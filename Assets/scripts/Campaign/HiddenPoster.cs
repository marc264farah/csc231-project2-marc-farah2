using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NeonVeil
{
    // Easter egg: an "IRON PROTOCOL" propaganda poster of the developer, hung on
    // ropes beside each chapter's optional supply cache. Two short ropes run from its
    // top corners to a hook on a line that disappears up into the ceiling; it sways a
    // little in the draught. A weak, flickering lamp lights it; the first time the
    // player walks past, the HUD acknowledges it.
    public sealed class HiddenPoster : MonoBehaviour
    {
        private struct Spot { public Vector2 centre; public float tilt; }

        // Centre of the poster in world units, per chapter (optional upper caches).
        private static readonly Spot[] Spots =
        {
            new Spot { centre = new Vector2(335.2f, 5.0f), tilt = -2.5f },  // Dead District: industrial dash cache
            new Spot { centre = new Vector2(234.2f, 5.6f), tilt = 1.8f },   // Skyline Transit: upper supply cache
            new Spot { centre = new Vector2(336.2f, 5.4f), tilt = -1.5f },  // Outbreak Core: speed supply ledge
        };

        private const int Order = -8;            // over the section backdrops, behind decks and props
        private const float Drop = .85f;         // hook to the poster's top edge
        private const float LineLength = 16f;    // the line above the hook, up out of view
        private static readonly Color RopeColour = new Color(.4f, .35f, .28f);   // weathered hemp, reads on dark walls
        private static Sprite pixel;

        private SpriteRenderer art;
        private Transform swing;
        private Light2D lamp;
        private Transform player;
        private bool noticed;
        private float baseIntensity, restAngle, angle, angularSpeed;

        public static void Place(int chapter)
        {
            if (chapter < 0 || chapter >= Spots.Length) return;
            var sprite = Resources.Load<Sprite>("NeonVeil/Posters/IronProtocol_" + (chapter + 1));
            if (sprite == null) return;
            var spot = Spots[chapter];
            // The object sits on the hook; the poster hangs below it.
            var root = new GameObject("Iron Protocol poster");
            root.transform.position = spot.centre + Vector2.up * (sprite.bounds.extents.y + Drop);
            var poster = root.AddComponent<HiddenPoster>();
            poster.restAngle = poster.angle = spot.tilt * .5f;
            poster.Build(sprite);
        }

        private void Build(Sprite sprite)
        {
            Vector2 half = sprite.bounds.extents;
            float top = -Drop, middle = -Drop - half.y;

            // The line up into the ceiling and the hook stay put; everything below swings.
            Rope(transform, Vector2.zero, Vector2.up * LineLength, .05f, Order - 1);
            var hook = Piece(transform, "Hook", Vector2.zero, new Vector2(.14f, .14f), new Color(.24f, .22f, .2f), Order + 1);
            hook.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            swing = new GameObject("Swing").transform;
            swing.SetParent(transform, false);

            // Soft shadow on the wall behind, offset a little more than a pasted sheet.
            var shadow = new GameObject("Shadow", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            shadow.transform.SetParent(swing, false);
            shadow.transform.localPosition = new Vector3(.14f, middle - .16f, 0f);
            shadow.sprite = sprite;
            shadow.color = new Color(0f, 0f, 0f, .38f);
            shadow.sortingOrder = Order - 2;

            art = new GameObject("Art", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            art.transform.SetParent(swing, false);
            art.transform.localPosition = new Vector3(0f, middle, 0f);
            art.sprite = sprite;
            art.color = new Color(.88f, .9f, .92f);
            art.sortingOrder = Order;

            // Two ropes from the hook to metal eyelets near the top corners.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 eyelet = new Vector2(side * (half.x - .16f), top - .14f);
                Rope(swing, eyelet, Vector2.zero, .04f, Order - 1);
                Piece(swing, "Eyelet", eyelet, new Vector2(.08f, .08f), new Color(.55f, .58f, .6f), Order + 1);
            }

            lamp = new GameObject("Poster lamp", typeof(Light2D)).GetComponent<Light2D>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3(0f, top + .1f, 0f);
            lamp.lightType = Light2D.LightType.Point;
            lamp.color = new Color(.55f, .92f, 1f);
            lamp.intensity = baseIntensity = .55f;
            lamp.pointLightOuterRadius = 2.8f;
            lamp.pointLightInnerRadius = .2f;
            lamp.falloffIntensity = .6f;
            NeonLighting.LightAllLayers(lamp);

            swing.localRotation = Quaternion.Euler(0f, 0f, angle);
            var found = FindAnyObjectByType<Subject09Controller>();
            player = found != null ? found.transform : null;
        }

        private static Sprite Pixel()
        {
            if (pixel == null)
                pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(.5f, 0f), 4f);
            return pixel;
        }

        // A straight rope between two local points (drawn from `from` towards `to`).
        private static void Rope(Transform parent, Vector2 from, Vector2 to, float thickness, int order)
        {
            var rope = new GameObject("Rope", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            rope.transform.SetParent(parent, false);
            Vector2 span = to - from;
            rope.transform.localPosition = from;
            rope.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg - 90f);
            rope.transform.localScale = new Vector3(thickness, span.magnitude, 1f);
            rope.sprite = Pixel();
            rope.color = RopeColour;
            rope.sortingOrder = order;
        }

        private static SpriteRenderer Piece(Transform parent, string name, Vector2 at, Vector2 size, Color colour, int order)
        {
            var piece = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = at - Vector2.up * size.y * .5f;
            piece.transform.localScale = new Vector3(size.x, size.y, 1f);
            piece.sprite = Pixel();
            piece.color = colour;
            piece.sortingOrder = order;
            return piece;
        }

        private void Update()
        {
            float t = Time.time;
            if (!PlayOptions.QuietMotion)
            {
                // An old tube: steady most of the time, with brief stutters.
                if (lamp != null)
                {
                    float stutter = Mathf.PerlinNoise(t * 7f, 3.1f) > .78f ? .35f + .4f * Mathf.PerlinNoise(t * 40f, 1.7f) : 1f;
                    lamp.intensity = baseIntensity * stutter;
                }
                // A damped pendulum nudged by a slow, uneven draught.
                float draught = restAngle + 2.2f * (Mathf.PerlinNoise(t * .35f, transform.position.x) - .5f) * 2f;
                angularSpeed += (-16f * (angle - draught) - 1.1f * angularSpeed) * Time.deltaTime;
                angle = Mathf.Clamp(angle + angularSpeed * Time.deltaTime, -10f, 10f);
                if (swing != null) swing.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            if (noticed || player == null || art == null) return;
            if (Vector2.Distance(player.position, art.transform.position) < 2.6f)
            {
                noticed = true;
                FindAnyObjectByType<CompactHud>()?.Notify("IRON PROTOCOL  /  THE ARCHITECT WAS HERE");
            }
        }
    }
}
