using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonVeil.Editor
{
    // Apply explicitly while coordinating the other chapter edits; no automatic migration.
    public static class NeonTransitEnemyCadenceSetup
    {
        private const string ChapterTwoPath = "Assets/Scenes/NeonVeilChapter2_Playable.unity";

        [MenuItem("NEON VEIL/Project 3/Apply Level 2 Turret Cadence")]
        public static void ApplyToOpenChapterTwo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before changing turret timing.");
            var scene = SceneManager.GetSceneByPath(ChapterTwoPath);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException("Open the playable Chapter 2 scene first.");
            ApplyToScene(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static int ApplyToScene(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() ||
                !scene.isLoaded || scene.path != ChapterTwoPath)
                throw new InvalidOperationException("This timing adjustment only applies to the editable Chapter 2 scene.");
            int changed = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var turret in root.GetComponentsInChildren<TransitTurret>(true))
            {
                var data = new SerializedObject(turret);
                if (data.FindProperty("training").boolValue) continue;
                // Fixed targets make rerunning the operation safe. Training pulses
                // and the retained, inactive Chapter 3 turrets keep their timings.
                data.FindProperty("chargeTime").floatValue = .64f;
                data.FindProperty("interval").floatValue = 1.08f;
                data.FindProperty("initialDelay").floatValue = 1.2f;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(turret);
                changed++;
            }
            bool placementsChanged = ApplyEnemySpacing(scene);
            bool walkSpeedsChanged = RestoreGuardWalkSpeeds(scene);
            if (changed > 0 || placementsChanged || walkSpeedsChanged) EditorSceneManager.MarkSceneDirty(scene);
            return changed;
        }

        private static bool RestoreGuardWalkSpeeds(Scene scene)
        {
            bool changed = false;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var enemy in root.GetComponentsInChildren<CampaignEnemy>(true))
            {
                if (enemy.Kind != CampaignEnemy.EnemyKind.RailGuard) continue;
                var data = new SerializedObject(enemy);
                var speed = data.FindProperty("speed");
                if (Mathf.Approximately(speed.floatValue, 1.8f)) continue;
                speed.floatValue = 1.8f;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(enemy);
                changed = true;
            }
            return changed;
        }

        private static bool ApplyEnemySpacing(Scene scene)
        {
            bool changed = false;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var enemy in root.GetComponentsInChildren<CampaignEnemy>(true))
            {
                Vector2 target;
                if (enemy.name == "Interceptor 155" && enemy.Kind == CampaignEnemy.EnemyKind.Interceptor)
                    target = new Vector2(152.5f, 4.5f);
                else if (enemy.name == "RailGuard 392" && enemy.Kind == CampaignEnemy.EnemyKind.RailGuard)
                    target = new Vector2(388.5f, 2.5f);
                else continue;
                var body = enemy.GetComponent<Rigidbody2D>();
                if ((Vector2)enemy.transform.position == target && (body == null || body.position == target)) continue;
                enemy.transform.position = new Vector3(target.x, target.y, enemy.transform.position.z);
                if (body != null)
                {
                    body.position = target;
                    EditorUtility.SetDirty(body);
                }
                EditorUtility.SetDirty(enemy.transform);
                changed = true;
            }
            return changed;
        }
    }
}

