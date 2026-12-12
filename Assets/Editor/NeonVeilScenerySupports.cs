using System;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class NeonVeilScenerySupports
    {
        private const string Atlas = "Assets/Sprites/Chapter2/TransitProps.png";
        private const string PostName = "PaintedSuspensionPost";

        public static Sprite PostSprite()
        {
            var post = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().FirstOrDefault(s => s.name == PostName);
            if (post != null) return post;
            var importer = (TextureImporter)AssetImporter.GetAtPath(Atlas);
            if (importer == null) throw new InvalidOperationException("The painted transit steel atlas is missing.");
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects().ToList();
            var rect = new SpriteRect { name = PostName, rect = new Rect(965, 150, 60, 120),
                pivot = new Vector2(.5f, 0), alignment = SpriteAlignment.Custom,
                spriteID = new GUID("ed49bd3993fa4dbdb8bc66305be752f4") };
            rects.Add(rect); provider.SetSpriteRects(rects.ToArray());
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            var pairs = names.GetNameFileIdPairs().ToList(); pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
            names.SetNameFileIdPairs(pairs); provider.Apply(); importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().Single(s => s.name == PostName);
        }

        public static void Attach(SpriteRenderer scenery, bool reactor)
        {
            if (scenery == null || scenery.sprite == null) return;
            Sprite post = PostSprite();
            var existing = scenery.transform.Find("Steel suspension hangers");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var root = new GameObject("Steel suspension hangers").transform;
            root.SetParent(scenery.transform, false);
            Vector3 scale = scenery.transform.lossyScale;
            root.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
            Bounds bounds = scenery.bounds;
            float width = reactor ? .35f : .40f;
            float roofY = reactor ? Mathf.Max(bounds.max.y + 1.0f, 9.75f) : bounds.max.y + 1.0f;
            // These positions land inside the painted shoulder cylinders / gantry corner joints.
            // The old bounding-box top anchors landed in transparent air above the sloped roof.
            float inset = reactor ? .14f : .08f;
            float height = reactor ? .71f : .87f;
            foreach (int side in new[] { -1, 1 })
            {
                float x = Mathf.Lerp(bounds.min.x, bounds.max.x, side < 0 ? inset : 1 - inset);
                float y = Mathf.Lerp(bounds.min.y, bounds.max.y, height);
                MetalSpan(root, side < 0 ? "Left attached steel suspension" : "Right attached steel suspension", post,
                    new Vector2(x, y - .18f), new Vector2(x, roofY + .12f), width, scenery.color, scenery.sortingOrder - 1);
                MetalSpan(root, "Bolted shoulder collar", post,
                    new Vector2(x, y - .18f), new Vector2(x, y + .18f), width * 1.55f, scenery.color, scenery.sortingOrder);
            }
            MetalSpan(root, "Continuous roof metal rail", post,
                new Vector2(bounds.min.x - .32f, roofY), new Vector2(bounds.max.x + .32f, roofY),
                width * 1.1f, scenery.color, scenery.sortingOrder - 1);
            EditorUtility.SetDirty(scenery);
        }

        public static SpriteRenderer MetalSpan(Transform parent, string name, Sprite post, Vector2 from, Vector2 to,
            float width, Color color, int order)
        {
            Vector2 delta = to - from;
            var renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = post;
            renderer.color = color;
            renderer.sortingOrder = order;
            renderer.drawMode = SpriteDrawMode.Tiled;
            float scale = width / Mathf.Max(.001f, post.bounds.size.x);
            renderer.transform.localScale = Vector3.one * scale;
            Quaternion rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90);
            renderer.transform.SetPositionAndRotation((Vector3)from - rotation *
                new Vector3(post.bounds.center.x * scale, post.bounds.min.y * scale, 0), rotation);
            renderer.size = new Vector2(post.bounds.size.x, delta.magnitude / scale);
            return renderer;
        }
    }
}
