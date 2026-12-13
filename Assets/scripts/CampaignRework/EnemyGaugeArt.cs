using System.Collections.Generic;
using UnityEngine;

namespace NeonVeil
{
    // One reusable painted gauge per health state. All actors in the chapter
    // share the same small set, including enemies spawned by the Sovereign.
    internal sealed class EnemyGaugeArt : MonoBehaviour
    {
        private readonly Dictionary<(int, int, bool), Sprite> art = new();

        public Sprite Get(int hp, int maximum, bool organic)
        {
            var key = (hp, maximum, organic);
            if (art.TryGetValue(key, out var sprite)) return sprite;
            const int width = 112, height = 20;
            var pixels = new Color32[width * height];
            var dark = new Color32(6, 13, 20, 255);
            var steel = new Color32(73, 94, 111, 255);
            var bevel = new Color32(157, 181, 194, 255);
            var energy = organic ? new Color32(203, 95, 252, 255) : new Color32(255, 150, 36, 255);
            var glint = organic ? new Color32(255, 207, 255, 255) : new Color32(255, 232, 136, 255);

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int side = Mathf.Min(x, width - 1 - x);
                int edge = Mathf.Min(y, height - 1 - y);
                int rim = Mathf.Min(Mathf.Min(edge, side), side + edge - 6);
                if (rim < 0) continue;
                Color32 color = dark;
                if (rim == 1) color = y > 9 ? bevel : steel;
                if (rim == 2) color = y > 9 ? steel : new Color32(32, 46, 63, 255);
                // Brushed end clamps with a tiny illuminated rivet.
                if (side <= 10 && rim >= 3)
                {
                    color = side == 9 ? bevel : side == 10 ? dark : steel;
                    if (side >= 4 && side <= 8 && edge >= 6) color = dark;
                    if (side >= 5 && side <= 7 && edge >= 8) color = glint;
                }
                if (x >= 13 && x < 99 && edge >= 5)
                {
                    int cell = (x - 13) * maximum / 86;
                    int start = (cell * 86 + maximum - 1) / maximum;
                    if (cell == 0 || x - 13 - start >= 2)
                        color = cell >= hp ? new Color32(32, 43, 55, 255) :
                            y >= 12 ? glint : y < 7 ? Color32.Lerp(energy, dark, .39f) : energy;
                }
                pixels[y * width + x] = color;
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = organic ? "Carapace gauge" : "Security gauge",
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, 80, 0, SpriteMeshType.FullRect);
            art.Add(key, sprite);
            return sprite;
        }

        private Sprite alert;
        public Sprite AttackAlert()
        {
            if (alert != null) return alert;
            const int size = 40;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - 19.5f);
                float d = dx + Mathf.Abs(y - 19.5f);
                if (d > 20) continue;
                bool mark = dx < 2.6f && ((y >= 10 && y <= 14) || (y >= 18 && y <= 30));
                pixels[y * size + x] = mark || (d > 14 && d < 19)
                    ? new Color32(255,255,255,255) : new Color32(21,26,33,255);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Attack tell" };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            alert = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 80, 0, SpriteMeshType.FullRect);
            return alert;
        }

        private void OnDestroy()
        {
            if (alert != null)
            {
                Destroy(alert.texture);
                Destroy(alert);
            }
            foreach (var sprite in art.Values)
            {
                Destroy(sprite.texture);
                Destroy(sprite);
            }
        }
    }
}
