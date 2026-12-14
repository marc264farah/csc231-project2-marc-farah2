using UnityEngine;

namespace NeonVeil
{
    // Air for each chapter: layers of particles that ride with the camera but live
    // in the world, so they drift past with parallax as the player moves.
    // The Dead District gets dust and falling ash behind the decks; every chapter
    // gets a few large, faint out-of-focus motes in front for depth.
    // Chapters 2 and 3 already have their own rain and spores in the scenes.
    public sealed class NeonAtmosphere : MonoBehaviour
    {
        private static Material material;
        private static Texture2D dot;

        // Shared soft round particle material (built-in sprite shader, always in builds).
        internal static Material ParticleMaterial
        {
            get
            {
                if (material != null) return material;
                material = new Material(Shader.Find("Sprites/Default")) { name = "Neon Veil soft particle", mainTexture = Dot };
                return material;
            }
        }

        private static Texture2D Dot
        {
            get
            {
                if (dot != null) return dot;
                const int size = 64;
                dot = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "Soft dot", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * size * .5f) / (size * .5f);
                    float a = Mathf.Clamp01(1f - d);
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
                dot.Apply(false, true);
                return dot;
            }
        }

        private void Start()
        {
            var camera = Camera.main;
            if (camera == null) return;
            var game = GetComponent<ChapterGame>();
            int chapter = game != null ? game.LevelIndex : 0;
            Transform anchor = camera.transform;

            if (chapter == 0)
            {
                // Dust hanging in the air between the skyline and the decks.
                Layer(anchor, "Dust motes", -12, rate: 22f, life: (7f, 11f), size: (.035f, .09f),
                    a: new Color(.72f, .84f, .92f, .4f), b: new Color(.95f, .86f, .7f, .3f),
                    velocity: new Vector3(.18f, .02f, 0f), noise: .18f);
                // Ash slowly settling through the lamplight.
                Layer(anchor, "Falling ash", -11, rate: 7f, life: (6f, 9f), size: (.05f, .12f),
                    a: new Color(.55f, .58f, .62f, .45f), b: new Color(.4f, .42f, .46f, .35f),
                    velocity: new Vector3(.35f, -.45f, 0f), noise: .35f);
            }

            // Out-of-focus motes close to the lens, tinted to the chapter's light.
            Color near = chapter == 2 ? new Color(.78f, .6f, 1f, .07f) : chapter == 1 ? new Color(.55f, .9f, 1f, .06f) : new Color(.7f, .85f, 1f, .06f);
            Layer(anchor, "Near motes", 30, rate: 1.4f, life: (8f, 12f), size: (.7f, 1.6f),
                a: near, b: near * new Color(1f, 1f, 1f, .6f), velocity: new Vector3(.25f, .05f, 0f), noise: .2f);
        }

        private static void Layer(Transform camera, string name, int order, float rate, (float, float) life, (float, float) size,
            Color a, Color b, Vector3 velocity, float noise)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(camera, false);
            go.transform.localPosition = new Vector3(0f, 0f, 10f);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.Item1, life.Item2);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.Item1, size.Item2);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            // A box a little larger than the view, so drift never shows an empty edge.
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32f, 17f, .1f);

            var motion = ps.velocityOverLifetime;
            motion.enabled = true;
            motion.space = ParticleSystemSimulationSpace.World;
            motion.x = new ParticleSystem.MinMaxCurve(velocity.x * .6f, velocity.x * 1.4f);
            motion.y = new ParticleSystem.MinMaxCurve(velocity.y - .05f, velocity.y + .05f);
            motion.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var drift = ps.noise;
            drift.enabled = true;
            drift.strength = noise;
            drift.frequency = .25f;
            drift.scrollSpeed = .15f;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(1f, .75f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleMaterial;
            renderer.sortingOrder = order;
            ps.Play();
        }
    }
}
