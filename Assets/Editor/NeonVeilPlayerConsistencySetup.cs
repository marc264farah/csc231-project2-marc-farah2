using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace NeonVeil.Editor
{
    // Changes the costume on the original animation frames, never their poses or timing.
    public static class NeonVeilPlayerConsistencySetup
    {
        private const string Folder = "Assets/Sprites/Characters/";
        [MenuItem("NEON VEIL/Project 3/Match Original Animations To Idle Art")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode first.");
            var replacements = new Dictionary<string, Sprite>();
            ImportMatched("Subject09_Sprint", "Subject09_SprintIdleMatched", replacements);
            ImportMatched("Subject09_AirHurtDeathMatched", "Subject09_AirHurtDeathIdleMatched", replacements);
            ImportMatched("Subject09_FallClear", "Subject09_FallIdleMatched", replacements);
            foreach (string name in new[] { "Run", "Jump", "Fall", "Hurt", "Death", "Phase" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Chapter1/Subject09_" + name + ".anim");
                if (clip == null) throw new InvalidOperationException("Missing original clip: " + name);
                foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    bool changed = false;
                    for (int i = 0; i < keys.Length; i++)
                    {
                        if (!(keys[i].value is Sprite source)) continue;
                        string original = source.name.EndsWith("_IdleStyle", StringComparison.Ordinal)
                            ? source.name.Substring(0, source.name.Length - "_IdleStyle".Length) : source.name;
                        if (!replacements.TryGetValue(original, out Sprite target))
                            throw new InvalidOperationException("No matching idle-design frame for " + source.name);
                        if (source == target) continue;
                        keys[i].value = target;
                        changed = true;
                    }
                    if (changed) AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
                }
                EditorUtility.SetDirty(clip);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Original Run, Jump, Fall, Hurt, Death and Phase poses and timelines retained; artwork matched to Idle. Overhead attack and parry preserved.");
        }
        private static void ImportMatched(string sourceName, string targetName, Dictionary<string, Sprite> replacements)
        {
            string sourcePath = Folder + sourceName + ".png", targetPath = Folder + targetName + ".png";
            AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
            var source = (TextureImporter)AssetImporter.GetAtPath(sourcePath);
            var target = (TextureImporter)AssetImporter.GetAtPath(targetPath);
            if (source == null || target == null) throw new InvalidOperationException("Missing matched atlas: " + targetPath);
            source.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            target.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != sourceWidth || height != sourceHeight)
                throw new InvalidOperationException("The matched atlas must preserve the original pixel layout: " + targetPath);
            var settings = new TextureImporterSettings(); source.ReadTextureSettings(settings);
            target.SetTextureSettings(settings);
            target.textureType = TextureImporterType.Sprite;
            target.spriteImportMode = SpriteImportMode.Multiple;
            target.spritePixelsPerUnit = source.spritePixelsPerUnit;
            target.alphaIsTransparency = true;
            target.mipmapEnabled = false;
            target.npotScale = TextureImporterNPOTScale.None;
            target.filterMode = FilterMode.Bilinear;
            target.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
            target.textureCompression = TextureImporterCompression.Uncompressed;
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var original = factory.GetSpriteEditorDataProviderFromObject(source); original.InitSpriteEditorDataProvider();
            var provider = factory.GetSpriteEditorDataProviderFromObject(target); provider.InitSpriteEditorDataProvider();
            var previous = provider.GetSpriteRects().ToDictionary(rect => rect.name, rect => rect.spriteID);
            var rects = original.GetSpriteRects().Select(rect => new SpriteRect
            {
                name = rect.name + "_IdleStyle", rect = rect.rect, pivot = rect.pivot, alignment = rect.alignment,
                spriteID = previous.TryGetValue(rect.name + "_IdleStyle", out var id) ? id : GUID.Generate()
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply(); target.SaveAndReimport();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(targetPath).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            foreach (var rect in original.GetSpriteRects()) replacements.Add(rect.name, sprites[rect.name + "_IdleStyle"]);
        }
    }
}
