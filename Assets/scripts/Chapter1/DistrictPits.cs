using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NeonVeil
{
    // The Dead District's painted backdrop continues behind its pits, so a gap in
    // the deck could read as more floor. At start this finds every stretch with no
    // ground beneath it and gives it depth: the opening darkens as it drops, a dull
    // furnace glow and rising embers sit at the bottom, and a red light catches the
    // deck edges. Floating parkour decks and walkways draw over the effect.
    public sealed class DistrictPits : MonoBehaviour
    {
        private const float Bottom = -12f, MinimumWidth = .4f;
        // Above the painted deck faces and girders (orders 3 and below) so nothing in
        // the opening reads as floor; floating decks sit above the lip and stay clear.
        private const int Order = 4;
        private static Sprite fade, glow;

        private void Start()
        {
            var player = FindAnyObjectByType<Subject09Controller>();
            int mask = player != null ? (int)player.GroundLayers : Physics2D.DefaultRaycastLayers;
            var root = new GameObject("District pits").transform;
            foreach (var (left, right, lip) in FindPits(mask)) Build(root, left, right, lip);
        }

        // Ground is any solid collider that reaches well below the deck surface;
        // thin floating platforms do not count.
        private static IEnumerable<(float, float, float)> FindPits(int mask)
        {
            var ground = new List<Bounds>();
            foreach (var c in FindObjectsByType<Collider2D>())
                if (!c.isTrigger && (mask & (1 << c.gameObject.layer)) != 0 && c.attachedRigidbody == null &&
                    c.bounds.min.y < -2f && c.bounds.max.y < 4f && c.bounds.size.x > 1f)
                    ground.Add(c.bounds);
            ground.Sort((a, b) => a.min.x.CompareTo(b.min.x));
            for (int i = 0; i + 1 < ground.Count; i++)
            {
                float reach = ground[i].max.x;
                float lip = ground[i].max.y;
                // Merge overlapping ground pieces before looking for the next opening.
                while (i + 1 < ground.Count && ground[i + 1].min.x <= reach + .05f)
                {
                    i++;
                    if (ground[i].max.x > reach) { reach = ground[i].max.x; lip = ground[i].max.y; }
                }
                if (i + 1 >= ground.Count) break;
                float next = ground[i + 1].min.x;
                if (next - reach >= MinimumWidth)
                    yield return (reach, next, Mathf.Min(lip, ground[i + 1].max.y));
            }
        }

        private static void Build(Transform root, float left, float right, float lip)
        {
            float width = right - left;
            float centre = (left + right) * .5f;
            var pit = new GameObject("Pit " + left.ToString("0")).transform;
            pit.SetParent(root, false);
            pit.position = new Vector3(centre, 0f, 0f);

            // Darkness: clear at the lip, near-black two units down.
            var dark = Strip(pit, "Depth", Fade, new Color(.008f, .012f, .025f, .97f), width + .1f, lip, Bottom);
            dark.sortingOrder = Order;

            // Furnace glow sitting at the bottom of the visible drop.
            var heat = Strip(pit, "Furnace glow", Glow, new Color(1f, .28f, .1f, .3f), width, -1.2f, Bottom);
            heat.sortingOrder = Order + 1;

            if (width >= 1.2f)
            {
                var light = new GameObject("Pit light", typeof(Light2D)).GetComponent<Light2D>();
                light.transform.SetParent(pit, false);
                light.transform.position = new Vector3(centre, -3.6f, 0f);
                light.lightType = Light2D.LightType.Point;
                light.color = new Color(1f, .34f, .16f);
                light.intensity = .75f;
                light.pointLightOuterRadius = width * .6f + 2.2f;
                light.pointLightInnerRadius = .3f;
                light.falloffIntensity = .7f;
                NeonLighting.LightAllLayers(light);
            }
            Embers(pit, centre, width);
        }

        private static SpriteRenderer Strip(Transform parent, string name, Sprite sprite, Color color, float width, float top, float bottom)
        {
            var art = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            art.transform.SetParent(parent, false);
            art.sprite = sprite;
            art.color = color;
            art.drawMode = SpriteDrawMode.Simple;
            art.transform.position = new Vector3(parent.position.x, (top + bottom) * .5f, 0f);
            art.transform.localScale = new Vector3(width / sprite.bounds.size.x, (top - bottom) / sprite.bounds.size.y, 1f);
            return art;
        }

        private static void Embers(Transform parent, float centre, float width)
        {
            var go = new GameObject("Embers", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(centre, -5f, 0f);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.7f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(.05f, .12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .62f, .25f), new Color(1f, .32f, .1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            var emission = ps.emission;
            emission.rateOverTime = Mathf.Clamp(width * 1.6f, 1f, 8f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(.3f, width - .3f), .2f, .1f);
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .35f;
            noise.frequency = .6f;
            noise.scrollSpeed = .4f;
            var fadeOut = ps.colorOverLifetime;
            fadeOut.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .15f), new GradientAlphaKey(.8f, .6f), new GradientAlphaKey(0f, 1f) });
            fadeOut.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = NeonAtmosphere.ParticleMaterial;
            renderer.sortingOrder = Order + 2;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }

        // Vertical alpha ramps, built once.
        private static Sprite Fade => fade != null ? fade : fade = Ramp("Pit depth", y => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - y) / .1f)));
        private static Sprite Glow => glow != null ? glow : glow = Ramp("Pit glow", y => Mathf.Pow(Mathf.Clamp01((1f - y) / .4f), 1.8f));

        private static Sprite Ramp(string name, System.Func<float, float> alphaAtHeight)
        {
            const int height = 64;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false)
            { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < height; y++)
                texture.SetPixel(0, y, new Color(1f, 1f, 1f, alphaAtHeight((float)y / (height - 1))));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 1, height), new Vector2(.5f, .5f), height);
        }
    }
}
