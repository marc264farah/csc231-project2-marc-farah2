using System;
using System.Collections.Generic;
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

        private static Sprite Post()
        {
            var post = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().FirstOrDefault(s => s.name == PostName);
            if (post != null) return post;
            var importer = (TextureImporter)AssetImporter.GetAtPath(Atlas);
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects().ToList();
            // Reuse an unbroken painted steel section, including its cyan inset and bolts.
            var rect = new SpriteRect { name = PostName, rect = new Rect(965, 150, 60, 120),
                pivot = new Vector2(.5f, 0), alignment = SpriteAlignment.Custom, spriteID = GUID.Generate() };
            rects.Add(rect); provider.SetSpriteRects(rects.ToArray());
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            var pairs = names.GetNameFileIdPairs().ToList(); pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
            names.SetNameFileIdPairs(pairs); provider.Apply(); importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().Single(s => s.name == PostName);
        }

        public static void Attach(SpriteRenderer scenery, bool reactor)
        {
            var post = Post();
            var existing = scenery.transform.Find("Steel suspension hangers");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var root = new GameObject("Steel suspension hangers").transform;
            root.SetParent(scenery.transform, false);
            Vector3 scale = scenery.transform.lossyScale;
            root.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
            Bounds bounds = scenery.bounds;
            float width = reactor ? .52f : .68f;
            float rise = post.bounds.size.y * width / post.bounds.size.x;
            float xOffset = bounds.size.x * (reactor ? .32f : .435f);
            float start = bounds.max.y - (reactor ? .8f : .4f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < Mathf.CeilToInt(22 / rise); i++)
                {
                    var section = new GameObject((side < 0 ? "Left" : "Right") + " steel hanger " + i).AddComponent<SpriteRenderer>();
                    section.transform.SetParent(root, false);
                    section.transform.position = new Vector3(bounds.center.x + side * xOffset, start + i * (rise - .015f), scenery.transform.position.z);
                    section.transform.localScale = Vector3.one * width / post.bounds.size.x;
                    section.sprite = post; section.color = scenery.color;
                    section.sortingLayerID = scenery.sortingLayerID; section.sortingOrder = scenery.sortingOrder - 1;
                }
            }
            EditorUtility.SetDirty(scenery);
        }
    }
}
