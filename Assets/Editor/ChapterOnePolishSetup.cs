using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class ChapterOnePolishSetup
    {
        [MenuItem("NEON VEIL/Project 3/Prepare Level 1 Tutorials and Arrival")]
        public static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            Scene chapterOne = SceneManager.GetActiveScene();
            if (chapterOne.path != "Assets/Scenes/NeonVeilChapter1.unity") throw new InvalidOperationException("Open Chapter 1 first.");
            ChapterGame game = Object.FindAnyObjectByType<ChapterGame>();
            ChapterUI ui = Object.FindAnyObjectByType<ChapterUI>();
            var hud = ui.transform.Find("HUD");
            var hint = CampaignSceneSetup.Panel(hud, "Tutorial signal", false);
            hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0);
            hint.anchoredPosition = new Vector2(0, 64);
            hint.sizeDelta = new Vector2(790, 100);
            Image image = hint.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/UI/IndustrialHudPanel.png").OfType<Sprite>().First();
            image.color = Color.white;
            image.raycastTarget = false;
            Text hintText = CampaignSceneSetup.Text(hint, "Hint", "", 19, Vector2.zero, new Vector2(685, 70));
            CampaignSceneSetup.Reference(ui, "tutorialLabel", hintText);
            hint.gameObject.SetActive(false);

            Transform route = ui.gameObject.scene.GetRootGameObjects().First(o => o.name == "Dead District").transform;
            Transform signals = route.Find("Tutorial Signals");
            if (signals == null)
            {
                signals = new GameObject("Tutorial Signals").transform;
                signals.SetParent(route, false);
            }
            Tutorial(signals, "Jump and cells", 4f, game, ui,
                "HOLD SPACE TO JUMP HIGHER\nJump onto raised routes for optional Energy Cells.");
            Tutorial(signals, "First gap", 18f, game, ui,
                "BROKEN WALKWAY AHEAD\nJump from the solid edge. Dark openings are falls.");
            Tutorial(signals, "Training bot", 29f, game, ui,
                "COMBAT PRACTICE\nLeft click to slash. The tutorial enemy does not count toward extraction.");
            Tutorial(signals, "Phase practice", 44f, game, ui,
                "PHASE STRIKE - LEFT SHIFT\nLunge forward with your blade. Wait for PHASE READY before using it again.");
            Tutorial(signals, "Sentinel warning", 71f, game, ui,
                "SENTINEL AHEAD\nWatch its amber charge, then avoid the attack and counter during recovery.");
            Tutorial(signals, "Laser states", 140f, game, ui,
                "SECURITY LASER AHEAD\nBlue is safe, amber warns, red damages. Wait for a safe crossing.");
            Tutorial(signals, "Mimic warning", 437f, game, ui,
                "MIMIC TERRITORY\nWatch the crouch before its forward lunge. Keep space, then counterattack.");
            Tutorial(signals, "Extraction objective", 581f, game, ui,
                "EXTRACTION TOWER\nDefeat seven real enemies, then climb to the beacon. Energy Cells are optional.");

            CampaignSceneSetup.Text(ui.transform.Find("Level Complete/Extraction card"), "Transit link",
                "District cleared. The transit link is now unlocked.", 18, new Vector2(0, -187), new Vector2(610, 40));
            var story = ui.transform.Find("Story Intro/Story card/Story").GetComponent<Text>();
            story.text = "The quarantine of Veyra-9 has failed.\nAlien Mimics stalk the district. Security Sentinels hunt survivors.\n\nYou are Subject 09, a former security operative rebuilt with cybernetics.\nReach the district extraction tower and open a route beyond the quarantine.";
            EditorSceneManager.MarkSceneDirty(chapterOne);
            EditorSceneManager.SaveScene(chapterOne);

            var definition = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignFoundationEditor.DefinitionPath);
            CreateArrival(chapterOne, ui, definition);
            var data = new SerializedObject(definition);
            data.FindProperty("levels").GetArrayElementAtIndex(1).FindPropertyRelative("arrivalPreview").boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(definition);
            var scenes = EditorBuildSettings.scenes.ToList();
            string arrivalPath = definition.GetLevel(1).ScenePath;
            if (!scenes.Any(s => s.path == arrivalPath)) scenes.Add(new EditorBuildSettingsScene(arrivalPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            EditorApplication.ExecuteMenuItem("File/Save Project");
        }

        private static void Tutorial(Transform parent, string name, float x, ChapterGame game, ChapterUI ui, string text)
        {
            Transform existing = parent.Find(name);
            GameObject obj = existing == null ? new GameObject(name, typeof(BoxCollider2D), typeof(ChapterTutorial)) : existing.gameObject;
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(x, 2f, 0);
            obj.layer = 2;
            var box = obj.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2, 7);
            var tutorial = obj.GetComponent<ChapterTutorial>();
            CampaignSceneSetup.Reference(tutorial, "game", game);
            CampaignSceneSetup.Reference(tutorial, "ui", ui);
            var data = new SerializedObject(tutorial);
            data.FindProperty("message").stringValue = text;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateArrival(Scene chapterOne, ChapterUI sourceUI, CampaignDefinition definition)
        {
            string path = definition.GetLevel(1).ScenePath;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null) return;
            Image art = sourceUI.transform.Find("Title/Title card").GetComponent<Image>();
            Button template = sourceUI.transform.Find("Title/Title card/Start chapter").GetComponent<Button>();
            GameObject sourceEventSystem = chapterOne.GetRootGameObjects().First(o => o.GetComponent<UnityEngine.EventSystems.EventSystem>() != null);
            Scene arrival = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(arrival);
            try
            {
                var camera = new GameObject("Transit Arrival Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.015f, 0.035f, 0.065f);
                var canvas = new GameObject("Transit Arrival Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.matchWidthOrHeight = 0.55f;
                var controller = canvas.gameObject.AddComponent<ChapterTwoArrival>();
                CampaignSceneSetup.Reference(controller, "campaign", definition);
                var card = CampaignSceneSetup.Card(canvas.transform, "Transit briefing", art, new Vector2(860, 620));
                CampaignSceneSetup.Text(card, "Chapter", "CHAPTER 2  /  SKYLINE TRANSIT", 29, new Vector2(0, 180), new Vector2(700, 50));
                CampaignSceneSetup.Text(card, "Heading", "TRANSIT LINK ESTABLISHED", 28, new Vector2(0, 110), new Vector2(700, 50));
                CampaignSceneSetup.Text(card, "Story", "The district extraction gate was only a transfer point.\n\nAbove Veyra-9, broken transit lines lead toward the outbreak's source.\nSubject 09 must climb beyond the quarantine to find a way out.", 22, new Vector2(0, 0), new Vector2(680, 160));
                CampaignSceneSetup.Text(card, "Preview", "CHAPTER ARRIVAL PREVIEW", 17, new Vector2(0, -80), new Vector2(650, 32));
                CampaignSceneSetup.Button(card, template, "Chapter select", "Chapter select", -132, controller.ChapterSelect);
                CampaignSceneSetup.Button(card, template, "Return to title", "Return to title", -186, controller.ReturnToTitle);
                Object.Instantiate(sourceEventSystem).name = "Event System";
                NeonPresentationAssets.ConfigureAudio(new GameObject("Music and Sound"));
                if (!EditorSceneManager.SaveScene(arrival, path)) throw new InvalidOperationException("Could not save Chapter 2 arrival.");
            }
            finally
            {
                EditorSceneManager.CloseScene(arrival, true);
                SceneManager.SetActiveScene(chapterOne);
            }
        }
    }
}
