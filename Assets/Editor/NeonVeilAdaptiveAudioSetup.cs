using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class NeonVeilAdaptiveAudioSetup
    {
        private const string LoopPath = "Assets/Audio/CampaignRework/Music_CombatPulse.wav";
        public static int ApplyToScene(UnityEngine.SceneManagement.Scene scene)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(LoopPath);
            if (clip == null) throw new InvalidOperationException("Import the combat music loop first.");
            int count = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var audio in root.GetComponentsInChildren<NeonAudio>(true))
                {
                    var data = new SerializedObject(audio);
                    data.FindProperty("intensityLoop").objectReferenceValue = clip;
                    data.FindProperty("intensityGain").floatValue = .18f;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(audio); count++;
                }
            if (count > 0) EditorSceneManager.MarkSceneDirty(scene);
            return count;
        }
    }
}
