using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    // Rebuilds only its own HUD subtree. Existing screens, fields and callbacks are retained.
    public static class NeonVeilCompactHudSetup
    {
        private const string RootName = "Compact industrial HUD";
        private const string FramePath = "Assets/Sprites/UI/Polish/HudFrame.png";
        private const string IconsPath = "Assets/Sprites/UI/Polish/AbilityIcons.png";
        private const string ShieldPath = "Assets/Sprites/UI/Polish/ShieldIcon.png";
        private static readonly Color Cyan = new Color(.22f, .92f, 1f);
        private static readonly Color White = new Color(.87f, .95f, 1f);

        [MenuItem("NEON VEIL/Project 3/Apply Compact HUD")]
        public static void ApplyCompactHud() { ApplyCurrentScene(); }

        public static int ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before applying the compact HUD.");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/NeonVeilChapter1.unity" &&
                scene.path != "Assets/Scenes/NeonVeilChapter2_Playable.unity" &&
                scene.path != "Assets/Scenes/NeonVeilChapter3.unity")
                throw new InvalidOperationException("Open a playable Neon Veil chapter first.");
            var ui = SceneComponent<ChapterUI>(scene);
            var uiData = new SerializedObject(ui);
            var game = Read<ChapterGame>(uiData, "game");
            var player = Read<Subject09Controller>(uiData, "player");
            var combat = Read<Subject09Combat>(uiData, "combat");
            var parry = Read<EnergyParry>(uiData, "parry");
            var resonance = Read<ResonanceBreak>(uiData, "resonance");
            var rail = Read<RailwardenBoss>(uiData, "boss");
            var core = Read<CoreEscape>(uiData, "core");
            var hud = Read<GameObject>(uiData, "hudPanel");
            if (game == null || player == null || combat == null || hud == null)
                throw new InvalidOperationException("The chapter interface needs its game, player, combat and HUD references.");
            var shield = player.GetComponent<PlayerShield>();
            if (shield == null) throw new InvalidOperationException("Wire the player's Q shield before applying its HUD.");
            Sprite frame = SpriteAt(FramePath, "HudFrame");
            Sprite[] icons = { SpriteAt(IconsPath, "Dash"), SpriteAt(IconsPath, "Parry"), SpriteAt(IconsPath, "Resonance"), SpriteAt(ShieldPath, "ShieldIcon") };
            Sprite barSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if (barSprite == null) throw new InvalidOperationException("The built-in UI fill sprite is unavailable.");
            var oldLabel = Read<Text>(uiData, "healthLabel");
            Font font = oldLabel != null && oldLabel.font != null ? oldLabel.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var oldRoot = hud.transform.Find(RootName);
            if (oldRoot != null) Object.DestroyImmediate(oldRoot.gameObject);
            var root = FullRect(hud.transform, RootName);
            foreach (Transform child in hud.transform)
                if (child != root) child.gameObject.SetActive(false);
            var compact = root.gameObject.AddComponent<CompactHud>();
            var data = new SerializedObject(compact);
            Ref(data, "game", game); Ref(data, "player", player); Ref(data, "combat", combat);
            Ref(data, "parry", parry); Ref(data, "resonance", resonance); Ref(data, "railBoss", rail); Ref(data, "core", core);
            Ref(data, "shield", shield);
            Ref(data, "railHealth", rail != null ? rail.GetComponent<EnemyHealth>() : null);
            Ref(data, "finalHealth", core != null && core.FinalBoss != null ? core.FinalBoss.GetComponent<EnemyHealth>() : null);
            Ref(data, "canvas", ui.GetComponent<RectTransform>());

            var vitals = Frame(root, "Vitals", frame, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -16), new Vector2(300, 76));
            Label(vitals, "Health heading", "HEALTH", font, 11, new Vector2(-99, 20), new Vector2(72, 18), TextAnchor.MiddleLeft, Cyan);
            Ref(data, "healthCount", Label(vitals, "Health value", player.MaximumHealth + " / " + player.MaximumHealth, font, 13, new Vector2(-26, 20), new Vector2(54, 20), TextAnchor.MiddleLeft, White));
            Label(vitals, "Cells heading", "CELLS", font, 10, new Vector2(99, 20), new Vector2(76, 18), TextAnchor.MiddleCenter, Cyan);
            Ref(data, "cellCount", Label(vitals, "Cell value", "00 / 00", font, 16, new Vector2(99, -8), new Vector2(80, 24), TextAnchor.MiddleCenter, White));
            Solid(vitals, "Cell divider", new Vector2(40, 0), new Vector2(1, 42), new Color(.20f, .38f, .43f, .7f));
            var segments = new Image[Mathf.Max(1, player.MaximumHealth)];
            float segmentSpace = 166f / segments.Length;
            for (int i = 0; i < segments.Length; i++)
            {
                Vector2 size = new Vector2(segmentSpace - (segments.Length > 4 ? 4f : 6f), 14);
                Vector2 position = new Vector2(-141f + segmentSpace * (i + .5f), -8);
                Solid(vitals, "Health socket " + (i + 1), position, size + new Vector2(2, 2), new Color(.06f, .12f, .17f));
                segments[i] = Solid(vitals, "Health segment " + (i + 1), position, size, Cyan);
            }
            Ref(data, "vitalsCard", vitals); Refs(data, "healthSegments", segments);

            var abilities = Frame(root, "Abilities", frame, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(246, 76));
            var slots = new RectTransform[4]; var fills = new Image[4]; var states = new Text[4];
            string[] names = { "PHASE", "PARRY", "BREAK", "SHIELD" }; string[] keys = { "SHIFT", "RMB", "HOLD E", "Q" };
            bool[] unlocked = { true, parry != null && parry.enabled, resonance != null && resonance.enabled, true };
            int slotCount = unlocked.Count(value => value), nextSlot = 0;
            abilities.sizeDelta = new Vector2(slotCount * 74f + 24f, 76f);
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = CenterRect(abilities, names[i] + " slot", new Vector2((nextSlot - (slotCount - 1) * .5f) * 74f, 0), new Vector2(70, 68));
                if (unlocked[i]) nextSlot++;
                Label(slots[i], "Ability name", names[i], font, 9, new Vector2(0, 26), new Vector2(66, 14), TextAnchor.MiddleCenter, Cyan);
                Image dim = Solid(slots[i], "Dim icon", new Vector2(0, 3), new Vector2(30, 30), new Color(.24f, .31f, .37f));
                dim.sprite = icons[i]; dim.preserveAspect = true;
                fills[i] = Solid(slots[i], "Ready icon and cooldown", new Vector2(0, 3), new Vector2(30, 30), Color.white);
                fills[i].sprite = icons[i]; fills[i].preserveAspect = true; fills[i].type = Image.Type.Filled;
                fills[i].fillMethod = Image.FillMethod.Radial360; fills[i].fillOrigin = (int)Image.Origin360.Top; fills[i].fillClockwise = true;
                states[i] = Label(slots[i], "Cooldown value", "", font, 11, new Vector2(0, 3), new Vector2(64, 24), TextAnchor.MiddleCenter, Color.white);
                var shadow = states[i].gameObject.AddComponent<Shadow>(); shadow.effectColor = Color.black; shadow.effectDistance = new Vector2(1, -1);
                Label(slots[i], "Key", keys[i], font, 10, new Vector2(0, -22), new Vector2(66, 17), TextAnchor.MiddleCenter, White);
                slots[i].gameObject.SetActive(unlocked[i]);
            }
            Ref(data, "abilityCard", abilities); Refs(data, "abilitySlots", slots); Refs(data, "abilityFills", fills); Refs(data, "abilityStates", states);
            var cooldowns = data.FindProperty("abilityCooldowns"); cooldowns.arraySize = 4;
            cooldowns.GetArrayElementAtIndex(0).floatValue = new SerializedObject(combat).FindProperty("phaseCooldown").floatValue;
            cooldowns.GetArrayElementAtIndex(1).floatValue = parry != null ? new SerializedObject(parry).FindProperty("cooldown").floatValue : .85f;
            cooldowns.GetArrayElementAtIndex(2).floatValue = 1.2f; // ResonanceBreak.Release uses this cooldown.
            cooldowns.GetArrayElementAtIndex(3).floatValue = shield.Cooldown;

            var objective = Frame(root, "Objective and controls", frame, Vector2.one, Vector2.one, new Vector2(-18, -16), new Vector2(360, 76));
            var oldSection = Read<Text>(uiData, "sectionLabel");
            Ref(data, "section", Label(objective, "Section", oldSection != null ? oldSection.text : "SUBJECT 09", font, 11, new Vector2(-70, 21), new Vector2(186, 20), TextAnchor.MiddleLeft, Cyan));
            var objectiveText = Label(objective, "Objective", "Reach the extraction beacon", font, 15, new Vector2(0, -11), new Vector2(328, 34), TextAnchor.MiddleLeft, White);
            objectiveText.resizeTextForBestFit = true; objectiveText.resizeTextMinSize = 12; objectiveText.resizeTextMaxSize = 15;
            Ref(data, "objective", objectiveText); Ref(data, "objectiveCard", objective);
            var music = Button(objective, "Music only mute", "MUSIC ON", font, new Vector2(82, 21), new Vector2(74, 23), ui.ToggleAudio);
            Ref(data, "musicState", music.GetComponentInChildren<Text>(true));
            Button(objective, "Pause", "II ESC", font, new Vector2(143, 21), new Vector2(42, 23), game.Pause);

            var boss = Frame(root, "Boss health", frame, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -104), new Vector2(580, 68));
            Ref(data, "bossCard", boss);
            Ref(data, "bossName", Label(boss, "Boss name and health", "RAILWARDEN", font, 13, new Vector2(-73, 19), new Vector2(392, 20), TextAnchor.MiddleLeft, White));
            var bossStatus = Label(boss, "Boss signal", "", font, 11, new Vector2(0, -19), new Vector2(540, 18), TextAnchor.MiddleCenter, White);
            bossStatus.resizeTextForBestFit = true; bossStatus.resizeTextMinSize = 9; bossStatus.resizeTextMaxSize = 11;
            Ref(data, "bossStatus", bossStatus);
            Solid(boss, "Health track", Vector2.zero, new Vector2(540, 8), new Color(.07f, .13f, .18f));
            var bossFill = Solid(boss, "Health fill", Vector2.zero, new Vector2(540, 8), Cyan);
            bossFill.sprite = barSprite; bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal; bossFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            Ref(data, "bossFill", bossFill);
            Text[] phases = {
                Label(boss, "Phase I", "PHASE 1", font, 11, new Vector2(166, 19), new Vector2(66, 20), TextAnchor.MiddleCenter, Cyan),
                Label(boss, "Phase II", "PHASE 2", font, 11, new Vector2(238, 19), new Vector2(66, 20), TextAnchor.MiddleCenter, new Color(.4f, .46f, .52f))
            };
            foreach (var marker in phases) marker.fontStyle = FontStyle.Bold;
            Refs(data, "phaseMarkers", phases); boss.gameObject.SetActive(false);

            var railWarning = Frame(root, "Railwarden jump warning", frame, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -184), new Vector2(540, 64));
            var railTitle = Label(railWarning, "Sweep warning", "JUMP NOW", font, 24, new Vector2(0, 12), new Vector2(492, 30), TextAnchor.MiddleCenter, Cyan);
            railTitle.fontStyle = FontStyle.Bold;
            Ref(data, "railWarningCard", railWarning); Ref(data, "railWarningTitle", railTitle);
            Ref(data, "railWarningDetail", Label(railWarning, "Sweep instruction", "Clear the red sweep.", font, 13, new Vector2(0, -17), new Vector2(492, 20), TextAnchor.MiddleCenter, White));
            Ref(data, "railWarningFrame", railWarning.GetComponent<Image>()); railWarning.gameObject.SetActive(false);

            var notice = Frame(root, "Shared notification", frame, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -104), new Vector2(680, 68));
            var message = Label(notice, "Notification", "", font, 14, Vector2.zero, new Vector2(632, 46), TextAnchor.MiddleCenter, White);
            message.resizeTextForBestFit = true; message.resizeTextMinSize = 11; message.resizeTextMaxSize = 14;
            Ref(data, "notificationCard", notice); Ref(data, "notificationLabel", message); Ref(data, "notificationFrame", notice.GetComponent<Image>());
            notice.gameObject.SetActive(false);
            data.ApplyModifiedPropertiesWithoutUndo();
            uiData.Update(); Ref(uiData, "compactHud", compact); uiData.ApplyModifiedPropertiesWithoutUndo();

            foreach (var rootObject in scene.GetRootGameObjects())
                foreach (var outbreak in rootObject.GetComponentsInChildren<QuarantineOutbreakMoment>(true))
                {
                    var outbreakData = new SerializedObject(outbreak);
                    var legacyAlert = Read<CanvasGroup>(outbreakData, "purgeAlert");
                    if (legacyAlert != null) legacyAlert.gameObject.SetActive(false);
                    Ref(outbreakData, "purgeAlert", null); outbreakData.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(outbreak);
                }
            var responsive = ui.GetComponent<ResponsiveInterface>();
            if (responsive != null)
            {
                var responsiveData = new SerializedObject(responsive);
                responsiveData.FindProperty("headerPanels").arraySize = 0;
                Ref(responsiveData, "tutorial", null);
                responsiveData.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(responsive);
            }
            EditorUtility.SetDirty(compact); EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            return 1;
        }

        private static T SceneComponent<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
        }

        private static Sprite SpriteAt(string path, string name)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().SingleOrDefault(item => item.name == name);
            if (sprite == null) throw new InvalidOperationException("Import the compact HUD sprite first: " + name);
            return sprite;
        }

        private static T Read<T>(SerializedObject data, string field) where T : Object
        {
            return data.FindProperty(field).objectReferenceValue as T;
        }
        private static void Ref(SerializedObject data, string field, Object value) { data.FindProperty(field).objectReferenceValue = value; }
        private static void Refs(SerializedObject data, string field, Object[] values)
        {
            var property = data.FindProperty(field); property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static RectTransform FullRect(Transform parent, string name)
        {
            var rect = Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = anchor; rect.pivot = pivot;
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        private static RectTransform CenterRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return Rect(parent, name, new Vector2(.5f, .5f), new Vector2(.5f, .5f), position, size);
        }
        private static RectTransform Frame(Transform parent, string name, Sprite frame, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, pivot, position, size);
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = frame; image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4f; image.raycastTarget = false; image.color = Color.white;
            var glass = FullRect(rect, "Smoked glass backing");
            glass.offsetMin = new Vector2(20f, 10f); glass.offsetMax = new Vector2(-20f, -10f);
            var backing = glass.gameObject.AddComponent<Image>();
            backing.color = new Color(.015f, .035f, .055f, .72f); backing.raycastTarget = false;
            glass.SetAsFirstSibling();
            return rect;
        }
        private static Image Solid(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var image = CenterRect(parent, name, position, size).gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false; return image;
        }
        private static Text Label(Transform parent, string name, string text, Font font, int size, Vector2 position, Vector2 bounds, TextAnchor alignment, Color color)
        {
            var label = CenterRect(parent, name, position, bounds).gameObject.AddComponent<Text>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color; label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false; return label;
        }
        private static Button Button(Transform parent, string name, string text, Font font, Vector2 position, Vector2 size, UnityAction action)
        {
            var image = Solid(parent, name, position, size, new Color(.06f, .15f, .20f, .9f)); image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(.68f, 1f, 1f);
            colors.pressedColor = new Color(.32f, .65f, .74f); colors.selectedColor = Color.white; button.colors = colors;
            Label(button.transform, "Label", text, font, 10, Vector2.zero, size, TextAnchor.MiddleCenter, Cyan);
            UnityEventTools.AddPersistentListener(button.onClick, action); return button;
        }
    }
}
