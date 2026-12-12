using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonVeil.Editor
{
    public static class NeonVeilApprovedArtSetup
    {
        public const string HudFramePath = "Assets/Sprites/UI/Polish/HudFrame.png";
        public const string AbilityIconsPath = "Assets/Sprites/UI/Polish/AbilityIcons.png";
        public const string PortalPath = "Assets/Sprites/CampaignRework/VeilheartPortal.png";
        private const string ImpactPath = "Assets/Sprites/Effects/ImpactParticlesArt.png";

        [MenuItem("NEON VEIL/Project 3/Import Approved HUD And Portal Art")]
        public static void ImportAssets()
        {
            RequireEditMode();
            Import(HudFramePath, 2172, 724, new[] {
                Slice("HudFrame", new Rect(25, 185, 2122, 355), new Vector2(.5f, .5f),
                    new Vector4(112, 44, 112, 44), "4fd06a7da30e4ab09b1f6cf3dfd7bf50")
            });
            Import(AbilityIconsPath, 2172, 724, new[] {
                Slice("Dash", new Rect(0, 0, 724, 724), new Vector2(.5f, .5f), Vector4.zero, "ef34375e902a4937b739be937b2c6283"),
                Slice("Parry", new Rect(724, 0, 724, 724), new Vector2(.5f, .5f), Vector4.zero, "c8fbba58067e439e9555cf9d74d1a927"),
                Slice("Resonance", new Rect(1448, 0, 724, 724), new Vector2(.5f, .5f), Vector4.zero, "868c88c98a9f409eb534f4c70abe2439")
            });
            Import(PortalPath, 1254, 1254, new[] {
                Slice("VeilheartPortal", new Rect(216, 30, 826, 1222), new Vector2(.5f, 0), Vector4.zero,
                    "9fdf85440859484fb4df814a1ee0019f")
            });
            Debug.Log("Approved HUD and portal sprites imported with stable IDs, source pixels intact, and no texture compression.");
        }

        [MenuItem("NEON VEIL/Project 3/Wire Painted Combat Feedback In Current Scene")]
        private static void ApplyCombatFeedbackMenu() { ApplyCombatFeedbackCurrentScene(); }

        public static int ApplyCombatFeedbackCurrentScene()
        {
            RequireEditMode();
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open a playable chapter scene first.");
            var enemies = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<EnemyHealth>(true)).ToArray();
            if (enemies.Length == 0) throw new InvalidOperationException("The current scene has no enemy health components.");
            Sprite blade = SpriteAt(ImpactPath, "BladeHit");
            Sprite landing = SpriteAt(ImpactPath, "LandingImpact");
            int changed = 0;
            foreach (var enemy in enemies)
            {
                var feedback = enemy.GetComponent<CombatFeedback>();
                bool added = feedback == null;
                if (added) feedback = enemy.gameObject.AddComponent<CombatFeedback>();
                var data = new SerializedObject(feedback);
                SetReference(data, "blockedSparkArt", blade);
                SetReference(data, "robotDefeatArt", blade);
                // The runtime applies a violet tint to this irregular, transparent painted burst.
                SetReference(data, "alienDefeatArt", landing);
                bool modified = data.ApplyModifiedPropertiesWithoutUndo();
                if (added || modified) { EditorUtility.SetDirty(feedback); changed++; }
            }
            if (changed > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Painted combat feedback wired on " + enemies.Length + " enemies (" + changed + " changed).");
            return enemies.Length;
        }

        private static void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before applying approved artwork.");
        }

        private static SpriteRect Slice(string name, Rect rect, Vector2 pivot, Vector4 border, string stableID)
        {
            return new SpriteRect { name = name, rect = rect, pivot = pivot, alignment = SpriteAlignment.Custom,
                border = border, spriteID = new GUID(stableID) };
        }

        private static void Import(string path, int sourceWidth, int sourceHeight, SpriteRect[] rects)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null) throw new InvalidOperationException("Missing approved artwork: " + path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != sourceWidth || height != sourceHeight)
                throw new InvalidOperationException("Approved artwork dimensions changed: " + path + " (" + width + " x " + height + ").");
            int maximum = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Multiple
                || importer.spritePixelsPerUnit != 100 || !importer.alphaIsTransparency || importer.alphaSource != TextureImporterAlphaSource.FromInput
                || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None || importer.filterMode != FilterMode.Bilinear
                || importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != maximum
                || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.crunchedCompression
                || !importer.sRGBTexture || importer.isReadable || settings.spriteMeshType != SpriteMeshType.FullRect;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = maximum;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            foreach (string platform in new[] { "Standalone", "WebGL", "Android", "iPhone" })
            {
                var platformSettings = importer.GetPlatformTextureSettings(platform);
                if (!platformSettings.overridden) continue;
                bool platformChanged = platformSettings.textureCompression != TextureImporterCompression.Uncompressed
                    || platformSettings.format != TextureImporterFormat.RGBA32 || platformSettings.maxTextureSize != maximum
                    || platformSettings.crunchedCompression || platformSettings.allowsAlphaSplitting;
                if (!platformChanged) continue;
                platformSettings.textureCompression = TextureImporterCompression.Uncompressed;
                platformSettings.format = TextureImporterFormat.RGBA32;
                platformSettings.maxTextureSize = maximum;
                platformSettings.crunchedCompression = false;
                platformSettings.allowsAlphaSplitting = false;
                importer.SetPlatformTextureSettings(platformSettings);
                changed = true;
            }
            var factories = new SpriteDataProviderFactories(); factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidOperationException("The Sprite Editor data provider is unavailable for " + path);
            provider.InitSpriteEditorDataProvider();
            SpriteRect[] previous = provider.GetSpriteRects();
            foreach (var rect in rects)
            {
                var existing = previous.FirstOrDefault(item => item.name == rect.name);
                if (existing != null) rect.spriteID = existing.spriteID;
            }
            bool slicesChanged = previous.Length != rects.Length || rects.Any(rect => !previous.Any(old =>
                old.name == rect.name && old.rect == rect.rect && old.pivot == rect.pivot && old.border == rect.border
                && old.alignment == rect.alignment && old.spriteID == rect.spriteID));
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names == null) throw new InvalidOperationException("The sprite name/ID provider is unavailable for " + path);
            var pairs = rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)).ToArray();
            var oldPairs = names.GetNameFileIdPairs().ToArray();
            bool namesChanged = oldPairs.Length != pairs.Length || pairs.Any(pair => !oldPairs.Contains(pair));
            if (slicesChanged) provider.SetSpriteRects(rects);
            if (namesChanged) names.SetNameFileIdPairs(pairs);
            if (slicesChanged || namesChanged) provider.Apply();
            if (changed || slicesChanged || namesChanged) importer.SaveAndReimport();
            foreach (var rect in rects) SpriteAt(path, rect.name);
        }

        private static Sprite SpriteAt(string path, string name)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().SingleOrDefault(item => item.name == name);
            if (sprite == null) throw new InvalidOperationException("Missing painted sprite " + name + " at " + path);
            return sprite;
        }

        private static void SetReference(SerializedObject data, string name, UnityEngine.Object value)
        {
            var property = data.FindProperty(name);
            if (property == null) throw new InvalidOperationException(data.targetObject.GetType().Name + " is missing field " + name);
            property.objectReferenceValue = value;
        }
    }
}

