using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NeonVeil
{
    // URP 2D lighting, added when a chapter loads so the scene builders stay untouched.
    // Every world sprite already uses Sprite-Lit-Default. A global light at full
    // intensity keeps the painted art exactly as authored; small coloured point
    // lights then add neon spill from lasers, energy cells, rooftop signals, data
    // logs and the two bosses. Laser lights follow the beam's colour and state.
    public sealed class NeonLighting : MonoBehaviour
    {
        private static readonly FieldInfo SortingLayersField =
            typeof(Light2D).GetField("m_ApplyToSortingLayers", BindingFlags.Instance | BindingFlags.NonPublic);

        private struct LaserGlow { public SecurityLaser laser; public SpriteRenderer beam; public Light2D light; }
        private LaserGlow[] lasers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, _) => Attach();
            Attach();
        }

        private static void Attach()
        {
            var game = FindAnyObjectByType<ChapterGame>();
            if (game == null || game.GetComponent<NeonLighting>() != null) return;
            game.gameObject.AddComponent<NeonLighting>();
        }

        private void Start()
        {
            bool hasGlobal = false;
            foreach (var existing in FindObjectsByType<Light2D>())
                if (existing.lightType == Light2D.LightType.Global) { hasGlobal = true; break; }
            if (!hasGlobal)
            {
                var global = Make(transform, "Global light", Color.white, 1f, 0f);
                global.lightType = Light2D.LightType.Global;
            }

            var found = FindObjectsByType<SecurityLaser>();
            lasers = new LaserGlow[found.Length];
            for (int i = 0; i < found.Length; i++)
            {
                var beam = BeamOf(found[i]);
                var glow = Make(found[i].transform, "Laser glow", Color.red, 0f, 3.2f);
                if (beam != null) glow.transform.position = beam.bounds.center;
                lasers[i] = new LaserGlow { laser = found[i], beam = beam, light = glow };
            }

            foreach (var cell in FindObjectsByType<EnergyCell>())
                Make(cell.transform, "Cell glow", new Color(.25f, .95f, 1f), .55f, 1.6f);
            foreach (var log in FindObjectsByType<DataLog>())
                Make(log.transform, "Log glow", new Color(1f, .75f, .3f), .6f, 1.8f);
            // A soft key light on Subject 09 lifts the dark armour off busy backdrops.
            var subject = FindAnyObjectByType<Subject09Controller>();
            if (subject != null)
            {
                var key = Make(subject.transform, "Subject key light", new Color(.75f, .92f, 1f), .38f, 2.4f);
                key.transform.localPosition = new Vector3(0f, .5f, 0f);
            }
            foreach (var boss in FindObjectsByType<RailwardenBoss>())
                Make(boss.transform, "Railwarden lamp", new Color(1f, .35f, .25f), .7f, 5f);
            foreach (var boss in FindObjectsByType<VeilheartBoss>())
                Make(boss.transform, "Veilheart core light", new Color(.75f, .3f, 1f), 1.1f, 6.5f);
            foreach (var sprite in FindObjectsByType<SpriteRenderer>())
                if (sprite.name.StartsWith("Roof signal") || sprite.name.StartsWith("Boss signal"))
                    Make(sprite.transform, "Signal spill", Neon(sprite.color), .45f, 2.2f);
        }

        private void LateUpdate()
        {
            if (lasers == null) return;
            foreach (var glow in lasers)
            {
                if (glow.light == null || glow.laser == null) continue;
                bool visible = glow.laser.IsPowered && (glow.beam == null || glow.beam.enabled);
                Color tint = glow.beam != null ? glow.beam.color : Color.red;
                glow.light.color = new Color(tint.r, tint.g, tint.b, 1f);
                glow.light.intensity = !visible ? 0f : glow.laser.IsActive ? 1.6f : .7f * tint.a;
            }
        }

        private static SpriteRenderer BeamOf(SecurityLaser laser)
        {
            var field = typeof(SecurityLaser).GetField("beam", BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(laser) as SpriteRenderer;
        }

        // Signals are often authored grey or white; lean them toward the game's cyan.
        private static Color Neon(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out _);
            return s < .2f ? new Color(.3f, .9f, 1f) : Color.HSVToRGB(h, Mathf.Max(s, .6f), 1f);
        }

        private static Light2D Make(Transform parent, string name, Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = radius * .15f;
            light.pointLightOuterRadius = Mathf.Max(.01f, radius);
            light.falloffIntensity = .7f;
            LightAllLayers(light);
            return light;
        }

        // Light every sorting layer, as a light created from the editor menu would.
        internal static void LightAllLayers(Light2D light)
        {
            if (SortingLayersField == null || light == null) return;
            var layers = SortingLayer.layers;
            var ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++) ids[i] = layers[i].id;
            SortingLayersField.SetValue(light, ids);
        }
    }
}
