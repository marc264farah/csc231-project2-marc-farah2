using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace NeonVeil.Editor
{
    public static class NeonVeilSpriteRepairs
    {
        [MenuItem("NEON VEIL/Repair Carapace Sprite Outlines")]
        public static void RepairCarapaceOutlines()
        {
            RepairOutlines("Assets/Sprites/CampaignRework/CarapaceBrute.png");
        }

        [MenuItem("NEON VEIL/Repair Spore Weaver Sprite Outlines")]
        public static void RepairSporeWeaverOutlines()
        {
            RepairOutlines("Assets/Sprites/CampaignRework/SporeWeaver.png");
        }

        public static void RepairVeilheartOutlines()
        {
            RepairOutlines("Assets/Sprites/CampaignRework/VeilheartSovereign.png");
        }

        public static void RepairVeilheartPhaseTwoOutlines()
        {
            RepairOutlines("Assets/Sprites/CampaignRework/VeilheartSovereignPhase2.png");
        }

        private static void RepairOutlines(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var outlines = provider.GetDataProvider<ISpriteOutlineDataProvider>();
            var generate = typeof(UnityEditor.Sprites.SpriteUtility).GetMethod("GenerateOutline", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            var rects = provider.GetSpriteRects();
            foreach (var sprite in rects)
            {
                if (sprite.name == "CarapaceBrute_06")
                {
                    // The slash crosses the atlas cell boundary. Preserve its original world pivot.
                    // A tight body outline excludes the neighboring recovery pose inside this wider crop.
                    float anchorX = sprite.rect.x + sprite.pivot.x * sprite.rect.width;
                    sprite.rect = new Rect(588, 474, 418, 314);
                    sprite.pivot = new Vector2((anchorX - sprite.rect.x) / sprite.rect.width, sprite.pivot.y);
                }
                object[] arguments = { texture, sprite.rect, .4f, (byte)16, false, null, false };
                generate.Invoke(null, arguments);
                var shapes = (Vector2[][])arguments[5];
                if (shapes == null || shapes.Length == 0) throw new InvalidOperationException("No painted body found for " + sprite.name);
                // Nearby atlas drawings can leave detached blades and feet inside a rectangular crop.
                // Keep only this pose's connected silhouette; texture pixels and sprite IDs stay intact.
                var body = shapes.OrderByDescending(Area).First();
                outlines.SetOutlines(sprite.spriteID, new List<Vector2[]> { body });
                if (sprite.name == "CarapaceBrute_09")
                {
                    float centre = (body.Min(p => p.x) + body.Max(p => p.x)) * .5f;
                    sprite.pivot = new Vector2((centre + sprite.rect.width * .5f) / sprite.rect.width, sprite.pivot.y);
                }
            }
            provider.SetSpriteRects(rects);
            provider.Apply();
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static float Area(Vector2[] points)
        {
            float area = 0;
            for (int i = 0; i < points.Length; i++)
            {
                var next = points[(i + 1) % points.Length];
                area += points[i].x * next.y - next.x * points[i].y;
            }
            return Mathf.Abs(area * .5f);
        }
    }
}
