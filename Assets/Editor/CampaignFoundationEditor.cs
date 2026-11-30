using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace NeonVeil.Editor
{
    // Editor-only tools. These do not load levels or modify Build Settings.
    public static class CampaignFoundationEditor
    {
        public const string DefinitionPath = "Assets/Settings/NeonVeilCampaign.asset";

        [MenuItem("NEON VEIL/Project 3/Prepare Campaign Definition")]
        public static void PrepareDefinition()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Prepare the campaign outside Play Mode.");
                return;
            }

            CampaignDefinition definition = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(DefinitionPath);
            if (definition == null)
            {
                if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(DefinitionPath)))
                {
                    Debug.LogError("The campaign path is already occupied. No asset was replaced.");
                    return;
                }
                definition = ScriptableObject.CreateInstance<CampaignDefinition>();
                AssetDatabase.CreateAsset(definition, DefinitionPath);
                AssetDatabase.SaveAssetIfDirty(definition);
            }
            Selection.activeObject = definition;
            EditorGUIUtility.PingObject(definition);
        }

        [MenuItem("NEON VEIL/Project 3/Validate Campaign Foundation")]
        public static void ValidateFoundation()
        {
            string report = GetValidationReport(out int errors);
            if (errors > 0) Debug.LogError(report);
            else Debug.Log(report);
        }

        public static string GetValidationReport(out int errors)
        {
            errors = 0;
            StringBuilder report = new StringBuilder("NEON VEIL - Campaign foundation\n");
            CampaignDefinition definition = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(DefinitionPath);
            if (definition == null)
            {
                errors++;
                return report.Append("ERROR: Prepare the campaign definition first.").ToString();
            }

            if (definition.LevelCount != 3)
            {
                errors++;
                report.AppendLine("ERROR: Project 3 requires exactly three levels.");
            }

            HashSet<string> ids = new HashSet<string>();
            HashSet<string> paths = new HashSet<string>();
            for (int i = 0; i < definition.LevelCount; i++)
            {
                CampaignDefinition.LevelDefinition level = definition.GetLevel(i);
                if (level == null || string.IsNullOrWhiteSpace(level.Id) || !ids.Add(level.Id) ||
                    string.IsNullOrWhiteSpace(level.Title) || string.IsNullOrWhiteSpace(level.Mechanic) ||
                    string.IsNullOrWhiteSpace(level.ScenePath) || !level.ScenePath.StartsWith("Assets/") ||
                    !level.ScenePath.EndsWith(".unity") || !paths.Add(level.ScenePath))
                {
                    errors++;
                    report.AppendLine($"ERROR: Level {i + 1} needs a title, mechanic, unique ID and unique scene path.");
                    continue;
                }

                SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(level.ScenePath);
                if (scene == null && i == 0)
                {
                    errors++;
                    report.AppendLine("ERROR: The existing Chapter 1 scene is missing.");
                }
                else report.AppendLine($"Level {i + 1}: {level.Title} - {(scene == null ? "PENDING: scene not created" : "scene found")}");
            }

            report.AppendLine("Pending chapters are expected during Part 1. This validates configuration, not gameplay or release readiness.");
            return report.Append($"Configuration errors: {errors}").ToString();
        }
    }
}
