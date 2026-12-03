using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
namespace NeonVeil.Editor
{
    public static partial class NeonVeilChapterBuilder
    {
        private static Material ReworkMaterial(string name, string shader)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/CampaignRework")) AssetDatabase.CreateFolder("Assets/Materials", "CampaignRework");
            string path = "Assets/Materials/CampaignRework/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(material, path); }
            material.shader = Shader.Find(shader); material.SetColor("_Color", Color.white); EditorUtility.SetDirty(material); return material;
        }
        public static void FixReworkVisuals()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty) throw new Exception("Stop play and save before refining art");
            var energy = ReworkMaterial("PaintedEnergy", "NEON VEIL/Painted Energy Tint");
            var armor = ReworkMaterial("PreservedArmor", "NEON VEIL/Preserved Side Slash Armor");
            var root = PrefabUtility.LoadPrefabContents(ProjectilePath);
            try { root.GetComponentInChildren<SpriteRenderer>().sharedMaterial = energy; PrefabUtility.SaveAsPrefabAsset(root, ProjectilePath); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Chapter1/Subject09_Attack.anim");
            var y = AnimationUtility.GetCurveBindings(clip).First(b => b.path == "Pose" && b.propertyName == "m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(clip, y, AnimationCurve.Constant(0, .32f, .18f)); EditorUtility.SetDirty(clip);
            foreach (string path in new[] { ScenePath, Chapter2Path, Chapter3Path })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var player = Object.FindAnyObjectByType<Subject09Controller>();
                var presentation = new SerializedObject(player.GetComponent<Subject09Presentation>());
                Set(player.GetComponent<SideSwordSlash>(), "armor", presentation.FindProperty("armor").objectReferenceValue, "preservedArmorMaterial", armor);
                if (path != ScenePath)
                {
                    foreach (var beam in Object.FindObjectsByType<SpriteRenderer>().Where(s => s.name == "Barrier beam" || s.name == "Railwarden rail sweep"))
                    {
                        beam.sharedMaterial = energy;
                        if (path == Chapter3Path && beam.name == "Barrier beam")
                        {
                            float height = beam.bounds.size.y; var frames = ReworkFrames("CampaignEffects").Skip(4).Take(4).ToArray();
                            beam.sprite = frames[0]; beam.transform.localRotation = Quaternion.Euler(0, 0, 90); beam.transform.localScale = new Vector3(height / frames[0].bounds.size.x, .25f / frames[0].bounds.size.y, 1);
                            var animation = beam.GetComponent<AnimatedWorldSprite>(); if (animation == null) animation = beam.gameObject.AddComponent<AnimatedWorldSprite>(); CampaignSceneSetup.ArrayReferences(animation, "frames", frames);
                        }
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(Chapter2Path);
        }
    }
}
