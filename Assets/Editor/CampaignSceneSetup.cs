using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class CampaignSceneSetup
    {
        [MenuItem("NEON VEIL/Project 3/Prepare Chapter 1 Campaign Menus")]
        public static void PrepareMenus()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/NeonVeilChapter1.unity") throw new InvalidOperationException("Open Chapter 1 first.");
            ChapterGame game = Object.FindAnyObjectByType<ChapterGame>();
            ChapterUI ui = Object.FindAnyObjectByType<ChapterUI>();
            CampaignFlow flow = game.GetComponent<CampaignFlow>();
            if (flow == null) flow = Undo.AddComponent<CampaignFlow>(game.gameObject);
            CampaignMenuUI menus = ui.GetComponent<CampaignMenuUI>();
            if (menus == null) menus = Undo.AddComponent<CampaignMenuUI>(ui.gameObject);
            Reference(flow, "campaign", AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignFoundationEditor.DefinitionPath));
            Reference(menus, "game", game);
            Reference(menus, "flow", flow);
            Reference(ui, "campaignMenu", menus);

            Transform root = ui.transform;
            RectTransform title = root.Find("Title/Title card") as RectTransform;
            Button template = title.Find("Start chapter").GetComponent<Button>();
            title.sizeDelta = new Vector2(652, 620);
            Move(title.Find("Chapter"), 190);
            Move(title.Find("Title"), 130);
            Move(title.Find("Objective"), 58);
            SetButton(template, menus.NewGame, "New game", -12);
            Button continueButton = Button(title, template, "Continue campaign", "Continue", -68, menus.ContinueGame);
            Button(title, template, "Chapter select", "Chapter select", -124, menus.SelectLevels);
            SetButton(title.Find("Quit").GetComponent<Button>(), game.Quit, "Quit", -180);

            RectTransform select = Panel(root, "Chapter Select", true);
            RectTransform card = Card(select, "Chapter select card", title.GetComponent<Image>(), new Vector2(860, 600));
            Text(card, "Heading", "CHAPTER SELECT", 35, new Vector2(0, 188), new Vector2(700, 52));
            Text(card, "Instructions", "Complete a chapter to unlock the next.", 20, new Vector2(0, 127), new Vector2(700, 38));
            Button[] levels = new Button[3];
            UnityAction[] actions = { menus.LevelOne, menus.LevelTwo, menus.LevelThree };
            for (int i = 0; i < 3; i++)
            {
                levels[i] = Button(card, template, "Chapter " + (i + 1), "", 58 - i * 72, actions[i]);
                var rect = levels[i].GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(700, 54);
                var label = levels[i].GetComponentInChildren<Text>();
                label.rectTransform.sizeDelta = new Vector2(670, 52);
                label.fontSize = 20;
                label.resizeTextMaxSize = 20;
            }
            Button(card, template, "Back", "Back", -180, menus.Back);
            Reference(menus, "levelSelectPanel", select.gameObject);
            ArrayReferences(menus, "levelButtons", levels);
            ArrayReferences(menus, "levelLabels", levels.Select(b => b.GetComponentInChildren<Text>()).ToArray());
            select.gameObject.SetActive(false);

            RectTransform confirm = Panel(root, "New Game Confirmation", true);
            RectTransform confirmCard = Card(confirm, "Confirmation card", title.GetComponent<Image>(), new Vector2(640, 440));
            Text(confirmCard, "Heading", "START A NEW GAME?", 29, new Vector2(0, 115), new Vector2(520, 52));
            Text(confirmCard, "Warning", "This resets chapter unlocks and completion.\nYour audio settings will be kept.", 20, new Vector2(0, 35), new Vector2(510, 76));
            Button(confirmCard, template, "Confirm", "Start new game", -55, menus.ConfirmNewGame);
            Button(confirmCard, template, "Cancel", "Keep my progress", -112, menus.CancelNewGame);
            Reference(menus, "newGameConfirmation", confirm.gameObject);
            confirm.gameObject.SetActive(false);
            Reference(menus, "continueButton", continueButton);

            RectTransform pause = root.Find("Pause/Pause card") as RectTransform;
            pause.sizeDelta = new Vector2(550, 650);
            Move(pause.Find("Heading"), 205);
            Move(pause.Find("Resume"), 120);
            Move(pause.Find("Restart chapter"), 65);
            Button(pause, template, "Return to title", "Return to title", 10, menus.ReturnToTitle);
            Move(pause.Find("Quit"), -45);

            RectTransform over = root.Find("Game Over/Game over card") as RectTransform;
            over.sizeDelta = new Vector2(620, 540);
            Move(over.Find("Heading"), 150);
            Move(over.Find("Respawn at checkpoint"), 60);
            Move(over.Find("Restart chapter"), 5);
            Button(over, template, "Return to title", "Return to title", -50, menus.ReturnToTitle);
            Move(over.Find("Quit"), -105);

            RectTransform complete = root.Find("Level Complete/Extraction card") as RectTransform;
            complete.sizeDelta = new Vector2(760, 620);
            Move(complete.Find("Heading"), 185);
            Move(complete.Find("Run results"), 120);
            Button next = Button(complete, template, "Next chapter", "Continue to next chapter", 40, menus.NextLevel);
            Button(complete, template, "Chapter select", "Chapter select", -15, menus.SelectLevels);
            Move(complete.Find("Play again"), -70);
            Move(complete.Find("Quit"), -125);
            Reference(menus, "nextLevelButton", next);

            // Preserve existing valid entries and remove only the stale missing-scene entry.
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Where(s => AssetDatabase.LoadAssetAtPath<SceneAsset>(s.path) != null).ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(menus);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void Reference(Object target, string name, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(name).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ArrayReferences(Object target, string name, Object[] values)
        {
            var data = new SerializedObject(target);
            var array = data.FindProperty(name);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static RectTransform Panel(Transform parent, string name, bool stretch)
        {
            RectTransform rect = parent.Find(name) as RectTransform;
            if (rect != null) return rect;
            rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            if (stretch)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                rect.GetComponent<Image>().color = new Color(0.015f, 0.035f, 0.07f, 0.93f);
            }
            else rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            return rect;
        }

        public static RectTransform Card(Transform parent, string name, Image art, Vector2 size)
        {
            RectTransform card = Panel(parent, name, false);
            card.sizeDelta = size;
            Image image = card.GetComponent<Image>();
            image.sprite = art.sprite;
            image.type = art.type;
            image.color = Color.white;
            return card;
        }

        public static Text Text(Transform parent, string name, string content, int fontSize, Vector2 position, Vector2 size)
        {
            Transform existing = parent.Find(name);
            Text text = existing == null ? new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>() : existing.GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.one * 0.5f;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.8f, 0.96f, 1f);
            text.raycastTarget = false;
            return text;
        }

        public static Button Button(Transform parent, Button template, string name, string label, float y, UnityAction callback)
        {
            Transform existing = parent.Find(name);
            Button button = existing == null ? Object.Instantiate(template, parent) : existing.GetComponent<Button>();
            button.name = name;
            button.gameObject.SetActive(true);
            SetButton(button, callback, label, y);
            return button;
        }

        private static void SetButton(Button button, UnityAction callback, string label, float y)
        {
            while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
            UnityEventTools.AddPersistentListener(button.onClick, callback);
            Move(button.transform, y);
            button.GetComponentInChildren<Text>(true).text = label;
        }

        private static void Move(Transform target, float y)
        {
            if (target is RectTransform rect) rect.anchoredPosition = new Vector2(0, y);
        }
    }
}
