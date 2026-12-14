using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonVeil.EditorTools
{
    // Keeps every Subject 09 clip on the same painted character (the gold-shouldered
    // side-view model used by Idle, Run, Jump and Attack):
    //  * Fall (the panicked flail from the FallClear sheet) loops; it plays only on a
    //    fall off the map. Survivable drops use Drop, the Jump sheet's descending frame.
    //  * Death plays the full four-frame collapse (recoil, buckle, kneel, prone).
    //  * A new Land clip uses the matching Landing sheet for a crouch on hard landings.
    // Safe to run more than once.
    public static class PlayerAnimationPolish
    {
        private const string Art = "Pose/Subject 09 animated art";
        private const string Air = "Assets/Sprites/Characters/Subject09_AirHurtDeathIdleMatched.png";
        private const string Landing = "Assets/Sprites/Characters/Subject09_Landing.png";
        private const string LandClip = "Assets/Animations/Chapter1/Subject09_Land.anim";
        private const string RollClip = "Assets/Animations/Chapter1/Subject09_Roll.anim";
        private const string DropClip = "Assets/Animations/Chapter1/Subject09_Drop.anim";
        private const string FallSheet = "Assets/Sprites/Characters/Subject09_FallIdleMatched.png";
        private static readonly string[] Controllers =
        {
            "Assets/Animations/Chapter1/Subject09Placeholder.controller",
            "Assets/Animations/Chapter2/Subject09Chapter2.controller"
        };

        [MenuItem("Neon Veil/Polish Player Animations")]
        public static void Apply()
        {
            var air = Sprites(Air, "Subject09_AirHurtDeathMatched_", "_IdleStyle");
            var land = Sprites(Landing, "Subject09_Landing_", "");

            var flail = Sprites(FallSheet, "Subject09_FallClear_", "_IdleStyle");
            SetFrames(Clip("Subject09_Fall"), true, (0f, flail[0]), (.1f, flail[1]), (.2f, flail[2]), (.3f, flail[1]), (.4f, flail[1]));
            var dropClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DropClip);
            if (dropClip == null)
            {
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(Clip("Subject09_Idle")), DropClip);
                dropClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DropClip);
            }
            SetFrames(dropClip, false, (0f, air[3]), (.1f, air[3]));
            SetFrames(Clip("Subject09_Death"), false, (0f, air[4]), (.08f, air[5]), (.18f, air[6]), (.32f, air[7]), (.5f, air[7]));

            var landClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(LandClip);
            if (landClip == null)
            {
                // Copy Idle so the transform curves that pin the art in place come along.
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(Clip("Subject09_Idle")), LandClip);
                landClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(LandClip);
            }
            SetFrames(landClip, false, (0f, land[0]), (.12f, land[1]), (.24f, land[2]), (.33f, land[3]), (.42f, land[3]));

            // Roll: touch down in the Landing crouch, the tucked jump frame (which
            // Subject09Presentation turns along the deck), then up through the crouch.
            var rollClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RollClip);
            if (rollClip == null)
            {
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(Clip("Subject09_Idle")), RollClip);
                rollClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RollClip);
            }
            // Keep these times in step with RollSpinStart/RollSpinEnd/RollDuration.
            SetFrames(rollClip, false, (0f, land[0]), (.08f, air[2]), (.48f, land[1]), (.55f, land[2]), (.62f, land[2]));

            foreach (var path in Controllers)
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                AddState(controller, "Land", landClip, Subject09Presentation.Pose.Land);
                AddState(controller, "Roll", rollClip, Subject09Presentation.Pose.Roll);
                AddState(controller, "Drop", dropClip, Subject09Presentation.Pose.Drop);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Player animations polished: Fall, Drop, Death, Land and Roll updated.");
        }

        private static AnimationClip Clip(string name) =>
            AssetDatabase.FindAssets(name + " t:AnimationClip", new[] { "Assets/Animations" })
                .Select(g => AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g)))
                .First(c => c.name == name);

        private static Sprite[] Sprites(string path, string prefix, string suffix)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            return Enumerable.Range(0, all.Length)
                .Select(i => all.FirstOrDefault(s => s.name == prefix + i + suffix))
                .TakeWhile(s => s != null).ToArray();
        }

        private static void SetFrames(AnimationClip clip, bool loop, params (float time, Sprite sprite)[] frames)
        {
            var binding = EditorCurveBinding.PPtrCurve(Art, typeof(SpriteRenderer), "m_Sprite");
            var keys = frames.Select(f => new ObjectReferenceKeyframe { time = f.time, value = f.sprite }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            float end = frames[frames.Length - 1].time;
            // Stretch the pinning transform curves to the clip's new length.
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                var curve = AnimationUtility.GetEditorCurve(clip, b);
                float value = curve.length > 0 ? curve.keys[0].value : 0f;
                AnimationUtility.SetEditorCurve(clip, b, AnimationCurve.Constant(0f, end, value));
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = end;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }

        private static void AddState(AnimatorController controller, string name, AnimationClip clip, Subject09Presentation.Pose pose)
        {
            var machine = controller.layers[0].stateMachine;
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name)
                        ?? machine.AddState(name, new Vector3(520, 420 + 60 * (int)pose, 0));
            state.motion = clip;
            if (machine.anyStateTransitions.Any(t => t.destinationState == state)) return;
            var transition = machine.AddAnyStateTransition(state);
            transition.AddCondition(AnimatorConditionMode.Equals, (int)pose, "Pose");
            transition.duration = 0f;
            transition.hasExitTime = false;
            transition.canTransitionToSelf = false;
            EditorUtility.SetDirty(controller);
        }
    }
}
