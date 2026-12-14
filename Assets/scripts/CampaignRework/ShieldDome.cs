using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NeonVeil
{
    // The visual of the Q shield: a curved hexagonal energy dome drawn in code so it
    // stays crisp at any size. It opens with a flash and a shockwave, breathes while
    // held, flares when it absorbs a hit and bursts outward as it collapses.
    // PlayerShield owns timing and rules; this class only draws.
    internal sealed class ShieldDome
    {
        private static Sprite domeSprite, waveSprite;
        private static readonly Color Energy = new Color(.38f, .9f, 1f);

        private readonly SpriteRenderer dome, rim, wave;
        private readonly Light2D glow;
        private float waveStarted = -10f, impactStarted = -10f, closeStarted = -10f;
        private float waveScale;

        public ShieldDome(Transform owner, SpriteRenderer reference)
        {
            BuildSprites();
            dome = Layer(owner, "Shield dome", domeSprite, reference, 0);
            rim = Layer(owner, "Shield dome rim", domeSprite, reference, 1);
            wave = Layer(owner, "Shield shockwave", waveSprite, reference, 2);
            var lightObject = new GameObject("Shield glow");
            lightObject.transform.SetParent(owner, false);
            glow = lightObject.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = Energy;
            glow.pointLightOuterRadius = 3.2f;
            glow.pointLightInnerRadius = .6f;
            glow.falloffIntensity = .6f;
            NeonLighting.LightAllLayers(glow);
            glow.intensity = 0f;
            Hide();
        }

        public void Open(float now) { waveStarted = now; waveScale = 1f; closeStarted = -10f; }
        public void Impact(float now) { impactStarted = now; waveStarted = now; waveScale = .75f; }

        public void Hide()
        {
            dome.enabled = rim.enabled = wave.enabled = false;
            glow.intensity = 0f;
        }

        // age: seconds since opening; remaining: seconds until the field drops.
        public void Draw(Bounds body, float age, float remaining, float now)
        {
            bool quiet = PlayOptions.QuietMotion;
            // The collider stops at the shoulders; the painted head sits above it.
            float height = body.size.y + 1.05f;
            float width = Mathf.Max(body.size.x + .9f, height * .78f);
            Vector3 center = body.center + Vector3.up * .2f;

            // Opening: a fast overshoot ("ease out back"), then a gentle breath.
            float open = Mathf.Clamp01(age / .14f);
            float grow = quiet ? Mathf.SmoothStep(.85f, 1f, open) : EaseOutBack(open, .6f + .4f * open);
            float breathe = quiet ? 1f : 1f + Mathf.Sin(age * 9f) * .012f;
            float impact = Mathf.Clamp01(1f - (now - impactStarted) / .2f);
            float punch = quiet ? 0f : impact * impact * .07f;

            // Closing: swell outward, flicker and fade in the last 0.14 s.
            float close = Mathf.Clamp01(1f - remaining / .14f);
            if (close > 0f && closeStarted < 0f) closeStarted = now;
            float swell = quiet ? 0f : close * .14f;
            float flicker = close > 0f && !quiet ? (Mathf.Sin(now * 90f) > 0f ? 1f : .45f) : 1f;
            float fade = 1f - close * close;

            float scale = grow * breathe + punch + swell;
            Place(dome, center, width, height, scale, 0f);
            Place(rim, center, width, height, scale * 1.015f, quiet ? 0f : age * 14f);

            float flash = Mathf.Clamp01(1f - age / .08f) + impact;
            float alpha = Mathf.Clamp01(open * 3f) * fade * flicker;
            dome.color = Tint(Color.Lerp(Energy, Color.white, flash * .7f), alpha * (.78f + .1f * Mathf.Sin(age * 6f)));
            rim.color = Tint(Color.Lerp(Energy, Color.white, .35f + flash * .5f), alpha * .28f);
            dome.enabled = rim.enabled = alpha > .01f;

            // A single shockwave ring when the dome opens or takes a hit.
            float waveAge = (now - waveStarted) / .32f;
            wave.enabled = waveAge >= 0f && waveAge < 1f;
            if (wave.enabled)
            {
                float ring = quiet ? 1.05f : Mathf.Lerp(.9f, 1.55f, 1f - (1f - waveAge) * (1f - waveAge)) * waveScale + (1f - waveScale) * 1.1f;
                Place(wave, center, width, height, ring, 0f);
                wave.color = Tint(Color.Lerp(Color.white, Energy, waveAge), (1f - waveAge) * .85f);
            }

            glow.transform.position = center;
            glow.intensity = (1.1f + flash * 1.4f) * fade * flicker;
        }

        private static void Place(SpriteRenderer layer, Vector3 center, float width, float height, float scale, float spin)
        {
            layer.transform.position = center;
            Vector2 size = layer.sprite.bounds.size;
            layer.transform.localScale = new Vector3(width / size.x, height / size.y, 1f) * scale;
            layer.transform.rotation = Quaternion.Euler(0f, 0f, spin);
        }

        private static Color Tint(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        private static float EaseOutBack(float t, float amount)
        {
            float s = 1.70158f * amount;
            t -= 1f;
            return 1f + t * t * ((s + 1f) * t + s);
        }

        private static SpriteRenderer Layer(Transform owner, string name, Sprite sprite, SpriteRenderer reference, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(owner, false);
            var layer = go.AddComponent<SpriteRenderer>();
            layer.sprite = sprite;
            if (reference != null)
            {
                layer.sortingLayerID = reference.sortingLayerID;
                layer.sortingOrder = reference.sortingOrder + order;
            }
            return layer;
        }

        // ---- Generated art --------------------------------------------------

        private static void BuildSprites()
        {
            if (domeSprite != null) return;
            domeSprite = Make("Shield dome", 256, DomePixel);
            waveSprite = Make("Shield shockwave", 192, WavePixel);
        }

        private static Sprite Make(string name, int size, System.Func<float, float, float> alphaAt)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2f - 1f, v = (y + .5f) / size * 2f - 1f;
                byte a = (byte)(Mathf.Clamp01(alphaAt(u, v)) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size / 2f);
        }

        // A sphere seen head-on: hexagons bend and crowd toward the rim, which glows.
        private static float DomePixel(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r >= 1f) return 0f;
            float depth = Mathf.Sqrt(1f - r * r);
            float bend = 1f / Mathf.Max(.28f, depth);
            float hex = HexLine(u * bend * 2.5f, v * bend * 2.5f);
            float fresnel = Mathf.Pow(1f - depth, 2.6f);
            float edge = 1f - Step(.965f, 1f, r);
            float rimLine = Mathf.Exp(-Mathf.Pow((r - .955f) / .022f, 2f));
            float body = .025f + fresnel * .7f;
            float lattice = hex * (.2f + .65f * fresnel);
            return (body + lattice) * edge + rimLine * .9f;
        }

        private static float WavePixel(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            return Mathf.Exp(-Mathf.Pow((r - .9f) / .045f, 2f)) + Mathf.Exp(-Mathf.Pow((r - .9f) / .12f, 2f)) * .25f;
        }

        // 1 on the edges of a pointy hexagon grid, 0 inside the cells.
        private static float HexLine(float x, float y)
        {
            const float rx = 1f, ry = 1.7320508f;
            Vector2 a = new Vector2(Mod(x, rx) - rx * .5f, Mod(y, ry) - ry * .5f);
            Vector2 b = new Vector2(Mod(x - rx * .5f, rx) - rx * .5f, Mod(y - ry * .5f, ry) - ry * .5f);
            Vector2 g = a.sqrMagnitude < b.sqrMagnitude ? a : b;
            g = new Vector2(Mathf.Abs(g.x), Mathf.Abs(g.y));
            float d = Mathf.Max(g.x * .5f + g.y * .8660254f, g.x);
            return Step(.44f, .48f, d);
        }

        // GLSL-style smoothstep: 0 below e0, 1 above e1. (Mathf.SmoothStep interpolates values instead.)
        private static float Step(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static float Mod(float a, float b) => a - b * Mathf.Floor(a / b);
    }
}
