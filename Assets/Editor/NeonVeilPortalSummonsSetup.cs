using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonVeil.Editor
{
    public static class NeonVeilPortalSummonsSetup
    {
        private const string Chapter3Path = "Assets/Scenes/NeonVeilChapter3.unity";
        private const string EffectsPath = "Assets/Sprites/CampaignRework/CampaignEffects.png";
        private const string GlowMaterialPath = "Assets/Materials/CampaignRework/ResonanceRing.mat";

        [MenuItem("NEON VEIL/Project 3/Wire Veilheart Portal Summons In Current Scene")]
        public static void ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before wiring portal summons.");
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != Chapter3Path)
                throw new InvalidOperationException("Open playable Chapter 3 before wiring portal summons.");
            GameObject[] roots = scene.GetRootGameObjects();
            var game = roots.SelectMany(root => root.GetComponentsInChildren<ChapterGame>(true)).Single();
            var player = roots.SelectMany(root => root.GetComponentsInChildren<Subject09Controller>(true)).Single();
            var boss = roots.SelectMany(root => root.GetComponentsInChildren<VeilheartBoss>(true)).Single();
            var template = roots.SelectMany(root => root.GetComponentsInChildren<CampaignEnemy>(true))
                .Where(enemy => enemy.Kind == CampaignEnemy.EnemyKind.CarapaceBrute && !enemy.RequiresBladeFinisher)
                .OrderBy(enemy => enemy.transform.position.x).FirstOrDefault();
            if (template == null) throw new InvalidOperationException("Chapter 3 needs an ordinary Carapace Brute to use as its summon template.");
            Sprite portal = SpriteAt(NeonVeilApprovedArtSetup.PortalPath, "VeilheartPortal");
            Sprite glow = SpriteAt(EffectsPath, "Effect_12");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);
            if (material == null) throw new InvalidOperationException("The existing ResonanceRing material is missing.");
            var summons = boss.GetComponent<VeilheartSummons>();
            bool added = summons == null;
            if (added) summons = boss.gameObject.AddComponent<VeilheartSummons>();
            var data = new SerializedObject(summons);
            SetReference(data, "game", game);
            SetReference(data, "player", player);
            SetReference(data, "boss", boss);
            SetReference(data, "template", template);
            SetReference(data, "portalArt", portal);
            SetReference(data, "glowArt", glow);
            SetReference(data, "glowMaterial", material);
            bool changed = data.ApplyModifiedPropertiesWithoutUndo();
            var bossData = new SerializedObject(boss);
            SetReference(bossData, "summons", summons);
            bool bossChanged = bossData.ApplyModifiedPropertiesWithoutUndo();
            if (added || changed || bossChanged)
            {
                EditorUtility.SetDirty(summons);
                EditorUtility.SetDirty(boss);
                EditorSceneManager.MarkSceneDirty(scene);
            }
            Debug.Log("Veilheart portal summons wired to " + template.name + " with painted portal art and the existing masked ring material.");
        }

        private static Sprite SpriteAt(string path, string name)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().SingleOrDefault(item => item.name == name);
            if (sprite == null) throw new InvalidOperationException("Import the painted sprite " + name + " at " + path + " first.");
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
