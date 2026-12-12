using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NeonVeil.Editor
{
    public static class NeonVeilDefenseSetup
    {
        private const string EffectsPath = "Assets/Sprites/CampaignRework/CampaignEffects.png";
        private const string MaterialPath = "Assets/Materials/CampaignRework/ResonanceRing.mat";
        private const string VisualName = "Q shield painted ring";

        [MenuItem("NEON VEIL/Project 3/Wire Q Shield In Current Scene")]
        public static void ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before wiring the Q shield.");
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded ||
                (scene.path != "Assets/Scenes/NeonVeilChapter1.unity" &&
                 scene.path != "Assets/Scenes/NeonVeilChapter2_Playable.unity" &&
                 scene.path != "Assets/Scenes/NeonVeilChapter3.unity"))
                throw new InvalidOperationException("Open a playable campaign chapter first.");
            var roots = scene.GetRootGameObjects();
            var player = roots.SelectMany(root => root.GetComponentsInChildren<Subject09Controller>(true)).Single();
            var game = roots.SelectMany(root => root.GetComponentsInChildren<ChapterGame>(true)).Single();
            var playerData = new SerializedObject(player);
            var source = playerData.FindProperty("inputActions").objectReferenceValue as InputActionAsset;
            if (source == null) throw new InvalidOperationException("The player needs its existing input action asset.");
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(EffectsPath).OfType<Sprite>()
                .Where(sprite => Enumerable.Range(12, 4).Any(index => sprite.name == "Effect_" + index))
                .OrderBy(sprite => int.Parse(sprite.name.Substring("Effect_".Length))).ToArray();
            if (frames.Length != 4) throw new InvalidOperationException("Import the existing painted ring frames Effect_12 through Effect_15 first.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) throw new InvalidOperationException("The existing radial masked ResonanceRing material is missing.");
            var inputs = EnsureShieldInputAction(AssetDatabase.GetAssetPath(source));

            var shield = player.GetComponent<PlayerShield>();
            bool changed = shield == null;
            if (shield == null) shield = player.gameObject.AddComponent<PlayerShield>();
            var visual = player.transform.Find(VisualName);
            if (visual == null)
            {
                visual = new GameObject(VisualName, typeof(SpriteRenderer)).transform;
                visual.SetParent(player.transform, false); changed = true;
            }
            var ring = visual.GetComponent<SpriteRenderer>();
            if (ring == null) { ring = visual.gameObject.AddComponent<SpriteRenderer>(); changed = true; }
            var body = player.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(renderer => renderer != ring && renderer.name == "Armor");
            if (body == null) body = player.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(renderer => renderer != ring);
            int layer = body != null ? body.sortingLayerID : ring.sortingLayerID;
            int order = body != null ? body.sortingOrder + 4 : 20;
            changed |= ring.sprite != frames[0] || ring.sharedMaterial != material || ring.enabled ||
                ring.sortingLayerID != layer || ring.sortingOrder != order || visual.gameObject.layer != 2 ||
                visual.localPosition != Vector3.zero || visual.localRotation != Quaternion.identity || visual.localScale != Vector3.one;
            ring.sprite = frames[0]; ring.sharedMaterial = material; ring.enabled = false;
            ring.sortingLayerID = layer; ring.sortingOrder = order;
            visual.gameObject.layer = 2;
            visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
            var data = new SerializedObject(shield);
            Reference(data, "game", game); Reference(data, "inputActions", inputs);
            Reference(data, "shieldArt", ring); Reference(data, "ringMaterial", material);
            var serializedFrames = data.FindProperty("ringFrames"); serializedFrames.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) serializedFrames.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            data.FindProperty("duration").floatValue = .5f;
            data.FindProperty("cooldown").floatValue = 1f;
            changed |= data.ApplyModifiedPropertiesWithoutUndo();
            var combat = player.GetComponent<Subject09Combat>();
            if (combat != null)
            {
                var combatData = new SerializedObject(combat);
                combatData.FindProperty("bladeDelay").floatValue = .36f;
                changed |= combatData.ApplyModifiedPropertiesWithoutUndo();
            }
            // No scene is saved here; the caller owns review and persistence.
            if (changed)
            {
                EditorUtility.SetDirty(ring); EditorUtility.SetDirty(shield);
                EditorSceneManager.MarkSceneDirty(scene);
            }
            Debug.Log("Q shield wired in " + scene.name + ": 0.5 seconds active, then 1 second cooldown; overhead sword interval 0.36 seconds.");
        }

        public static InputActionAsset EnsureShieldInputAction(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".inputactions", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use the player's existing .inputactions asset.");
            var editable = InputActionAsset.FromJson(File.ReadAllText(path));
            try
            {
                var map = editable.FindActionMap("Player", true);
                var action = map.FindAction("Shield", false);
                bool changed = action == null;
                if (action == null) action = map.AddAction("Shield", InputActionType.Button, expectedControlLayout: "Button");
                if (action.type != InputActionType.Button) throw new InvalidOperationException("Player/Shield must be a Button action.");
                if (!action.bindings.Any(binding => string.Equals(binding.path, "<Keyboard>/q", StringComparison.OrdinalIgnoreCase)))
                {
                    action.AddBinding("<Keyboard>/q"); changed = true;
                }
                if (changed)
                {
                    File.WriteAllText(path, editable.ToJson());
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(editable); }
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        }

        private static void Reference(SerializedObject data, string field, UnityEngine.Object value)
        {
            var property = data.FindProperty(field);
            if (property == null) throw new InvalidOperationException(data.targetObject.GetType().Name + " is missing " + field);
            property.objectReferenceValue = value;
        }
    }
}
