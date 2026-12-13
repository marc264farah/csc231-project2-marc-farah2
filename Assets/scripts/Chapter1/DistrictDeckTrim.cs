using UnityEngine;

namespace NeonVeil
{
    // One shared strip of recessed running lights and a shadowed lower sill.
    // All coordinates follow the rendered deck, leaving the collision geometry alone.
    internal sealed class DistrictDeckTrim : MonoBehaviour
    {
        private Texture2D trim;
        private Sprite edge, basePlate;

        private void Awake()
        {
            const int width = 128, height = 64;
            trim = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "District service lights", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float distance = Mathf.Max(0, Mathf.Abs(x - 63.5f) - 32f);
                float bloom = Mathf.Exp(-.24f * (distance + Mathf.Abs(y - 54)));
                Color c = y < 39 ? new Color(.025f, .065f, .095f, .52f * (1f - y / 39f)) :
                    new Color(.12f, .84f, 1f, bloom * .48f);
                if (y >= 53 && y <= 55 && distance < 1f) c = new Color(.48f, .96f, 1f, .82f);
                if (y == 0 || y == 2) c = new Color(.19f, .27f, .32f);
                pixels[y * width + x] = c;
            }
            trim.SetPixels32(pixels);
            trim.Apply(false, true);
            edge = Strip(40, 24);
            basePlate = Strip(0, 39);
            foreach (var face in FindObjectsByType<SpriteRenderer>())
            {
                if (face.name != "Painted deck face" || !face.enabled) continue;
                Bounds b = face.bounds;
                Place(face, edge, b.max.y - .11f, .22f, true);
                if (b.size.y < 2.7f) continue;
                Place(face, basePlate, b.min.y + .55f, 1.1f, false);
            }
        }

        private Sprite Strip(int y, int height) =>
            Sprite.Create(trim, new Rect(0, y, 128, height), Vector2.one * .5f, 64, 0, SpriteMeshType.FullRect);

        private SpriteRenderer MakeChild(SpriteRenderer face, Sprite art, int layer)
        {
            var part = new GameObject("Deck trim").AddComponent<SpriteRenderer>();
            part.transform.SetParent(face.transform, false);
            part.sprite = art;
            part.sharedMaterial = face.sharedMaterial;
            part.sortingLayerID = face.sortingLayerID;
            part.sortingOrder = face.sortingOrder + layer;
            return part;
        }

        private void Place(SpriteRenderer face, Sprite art, float y, float height, bool repeat)
        {
            var strip = MakeChild(face, art, 1);
            float span = face.bounds.size.x;
            strip.transform.position = new Vector3(face.bounds.center.x, y, face.transform.position.z);
            int count = repeat ? Mathf.Max(1, Mathf.RoundToInt(span / 3.8f)) : 1;
            if (count > 1)
            {
                strip.drawMode = SpriteDrawMode.Tiled;
                strip.size = new Vector2(count * art.bounds.size.x, art.bounds.size.y);
            }
            strip.transform.localScale = new Vector3(span / (count * art.bounds.size.x * Mathf.Abs(face.transform.lossyScale.x)),
                height / (art.bounds.size.y * Mathf.Abs(face.transform.lossyScale.y)), 1f);
        }

        private void OnDestroy()
        {
            Destroy(edge);
            Destroy(basePlate);
            Destroy(trim);
        }
    }
}
