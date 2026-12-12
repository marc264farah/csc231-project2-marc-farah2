using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonVeil.Editor
{
    public static class NeonVeilComboSetup
    {
        [MenuItem("NEON VEIL/Project 3/Use Single Overhead Attack")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode first.");
            foreach (string guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets/Animations" }))
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
                if (controller == null || !controller.name.StartsWith("Subject09")) continue;
                var machine = controller.layers[0].stateMachine;
                foreach (var state in machine.states.Select(item => item.state).Where(state => state.name == "AttackReturn" || state.name == "AttackFinish").ToArray())
                {
                    foreach (var transition in machine.anyStateTransitions.Where(item => item.destinationState == state).ToArray())
                        machine.RemoveAnyStateTransition(transition);
                    machine.RemoveState(state);
                }
                EditorUtility.SetDirty(controller);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
