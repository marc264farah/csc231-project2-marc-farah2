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
    public static class CampaignReleaseSetup
    {
        [MenuItem("NEON VEIL/Project 3/Finish Campaign Interface")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Exit Play Mode and save the current scene first.");
            string original = SceneManager.GetActiveScene().path;
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/Settings/NeonVeilCampaign.asset");
            for (int i = 0; i < campaign.LevelCount; i++)
            {
                var scene = EditorSceneManager.OpenScene(campaign.GetLevel(i).ScenePath, OpenSceneMode.Single);
                Configure(Object.FindAnyObjectByType<ChapterUI>(), Object.FindAnyObjectByType<ChapterGame>());
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
        }

        private static void Configure(ChapterUI ui, ChapterGame game)
        {
            Transform root = ui.transform;
            var settings = ui.GetComponent<CampaignSettingsUI>(); if (settings == null) settings = ui.gameObject.AddComponent<CampaignSettingsUI>();
            var title = (RectTransform)root.Find("Title/Title card");
            var pause = (RectTransform)root.Find("Pause/Pause card");
            var template = title.Find("Start chapter").GetComponent<Button>();
            var panel = CampaignSceneSetup.Panel(root, "Settings", true);
            var card = CampaignSceneSetup.Card(panel, "Settings card", title.GetComponent<Image>(), new Vector2(760, 650));
            CampaignSceneSetup.Text(card, "Heading", "SETTINGS", 36, new Vector2(0, 245), new Vector2(600, 52));
            CampaignSceneSetup.Text(card, "Saved notice", "Changes are saved automatically.", 17, new Vector2(0, 200), new Vector2(600, 30));
            CampaignSceneSetup.Text(card, "Music label", "MUSIC", 20, new Vector2(-220, 132), new Vector2(180, 35));
            CampaignSceneSetup.Text(card, "Effects label", "SOUND EFFECTS", 20, new Vector2(-220, 72), new Vector2(180, 35));
            var oldSlider = pause.Find("Volume").GetComponent<Slider>();
            var music = SliderCopy(card, oldSlider, "Music volume", new Vector2(30, 132), settings.SetMusic);
            var effects = SliderCopy(card, oldSlider, "Effects volume", new Vector2(30, 72), settings.SetEffects);
            var musicValue = CampaignSceneSetup.Text(card, "Music value", "72%", 20, new Vector2(245, 132), new Vector2(100, 35));
            var effectsValue = CampaignSceneSetup.Text(card, "Effects value", "72%", 20, new Vector2(245, 72), new Vector2(100, 35));
            var mute = card.Find("Mute music")?.GetComponent<Toggle>();
            if (mute == null) { mute = Object.Instantiate(pause.Find("Mute").GetComponent<Toggle>(), card); mute.name = "Mute music"; }
            mute.gameObject.SetActive(true); mute.GetComponent<RectTransform>().anchoredPosition = new Vector2(-130, 12);
            mute.onValueChanged = new Toggle.ToggleEvent(); UnityEventTools.AddPersistentListener(mute.onValueChanged, settings.MuteMusic);
            mute.GetComponentInChildren<Text>(true).text = "Mute music";
            var preview = CampaignSceneSetup.Button(card, template, "Preview sound", "Test SFX", 12, settings.PreviewEffect);
            preview.GetComponent<RectTransform>().anchoredPosition = new Vector2(160, 12); preview.GetComponent<RectTransform>().sizeDelta = new Vector2(220, 43);
            preview.GetComponentInChildren<Text>().rectTransform.sizeDelta = new Vector2(210, 40); preview.GetComponentInChildren<Text>().fontSize = 18;
            CampaignSceneSetup.Text(card, "Controls heading", "CONTROLS", 19, new Vector2(0, -54), new Vector2(620, 30));
            CampaignSceneSetup.Text(card, "Controls", "Move: A/D or arrows    Jump: Space    Attack: Left click\nPhase Strike: Left Shift    Parry: Right click (Chapters 2-3)\nResonance Break: hold E, then release (Chapter 3)\nSeal core: E near console    Pause: Esc", 16, new Vector2(0, -113), new Vector2(650, 100));
            CampaignSceneSetup.Button(card, template, "Back", "Back", -222, settings.Close);
            CampaignSceneSetup.Reference(settings, "ui", ui); CampaignSceneSetup.Reference(settings, "game", game); CampaignSceneSetup.Reference(settings, "panel", panel.gameObject);
            CampaignSceneSetup.Reference(settings, "musicSlider", music); CampaignSceneSetup.Reference(settings, "effectsSlider", effects);
            CampaignSceneSetup.Reference(settings, "musicMute", mute); CampaignSceneSetup.Reference(settings, "musicValue", musicValue); CampaignSceneSetup.Reference(settings, "effectsValue", effectsValue);
            CampaignSceneSetup.Reference(ui, "settingsMenu", settings);
            title.sizeDelta = new Vector2(652, 690);
            Position(title, "Chapter", 225); Position(title, "Title", 158); Position(title, "Objective", 78);
            Position(title, "Start chapter", 0); Position(title, "Continue campaign", -56); Position(title, "Chapter select", -112);
            CampaignSceneSetup.Button(title, template, "Settings", "Settings", -168, settings.Open); Position(title, "Quit", -224);
            pause.sizeDelta = new Vector2(550, 650);
            Position(pause, "Heading", 220); Position(pause, "Resume", 130); Position(pause, "Restart chapter", 74); Position(pause, "Return to title", 18);
            CampaignSceneSetup.Button(pause, template, "Settings", "Settings", -38, settings.Open); Position(pause, "Quit", -94); Position(pause, "Pause music toggle", -164);
            pause.Find("Volume")?.gameObject.SetActive(false); pause.Find("Volume label")?.gameObject.SetActive(false); pause.Find("Mute")?.gameObject.SetActive(false);
            CampaignSceneSetup.Text(pause, "Pause controls", "Esc resumes the chapter.", 17, new Vector2(0, -220), new Vector2(420, 35));
            panel.gameObject.SetActive(false);
            var checkpoint = (RectTransform)root.Find("HUD/Checkpoint saved");
            checkpoint.anchorMin = checkpoint.anchorMax = new Vector2(.5f, 1);
            checkpoint.anchoredPosition = new Vector2(0, -244);
            var shadow = checkpoint.GetComponent<Shadow>(); if (shadow == null) shadow = checkpoint.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .9f); shadow.effectDistance = new Vector2(1, -2);
            var responsive = ui.GetComponent<ResponsiveInterface>(); if (responsive == null) responsive = ui.gameObject.AddComponent<ResponsiveInterface>();
            var header = new[] { "HUD/Health panel", "HUD/Vitals", "HUD/Location and controls", "HUD/HUD music toggle", "HUD/Parry status", "HUD/Railwarden status", "HUD/Checkpoint saved" }
                .Select(path => root.Find(path) as RectTransform).Where(r => r != null).ToArray();
            var cards = new[] { "Title/Title card", "Story Intro/Story card", "Pause/Pause card", "Game Over/Game over card", "Level Complete/Extraction card", "Chapter Select/Chapter select card", "New Game Confirmation/Confirmation card", "Settings/Settings card" }
                .Select(path => root.Find(path) as RectTransform).Where(r => r != null).ToArray();
            CampaignSceneSetup.Reference(responsive, "canvas", ui.GetComponent<RectTransform>()); CampaignSceneSetup.Reference(responsive, "tutorial", root.Find("HUD/Tutorial signal"));
            CampaignSceneSetup.ArrayReferences(responsive, "headerPanels", header); CampaignSceneSetup.ArrayReferences(responsive, "menuCards", cards);
        }

        private static Slider SliderCopy(Transform parent, Slider template, string name, Vector2 position, UnityAction<float> callback)
        {
            var slider = parent.Find(name)?.GetComponent<Slider>();
            if (slider == null) { slider = Object.Instantiate(template, parent); slider.name = name; }
            slider.gameObject.SetActive(true); slider.GetComponent<RectTransform>().anchoredPosition = position;
            slider.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 35);
            slider.transform.Find("Track").GetComponent<RectTransform>().sizeDelta = new Vector2(280, 7);
            slider.transform.Find("Handle area").GetComponent<RectTransform>().sizeDelta = new Vector2(260, 30);
            slider.onValueChanged = new Slider.SliderEvent(); UnityEventTools.AddPersistentListener(slider.onValueChanged, callback);
            return slider;
        }

        private static void Position(Transform parent, string name, float y)
        {
            var rect = parent.Find(name) as RectTransform; if (rect != null) rect.anchoredPosition = new Vector2(0, y);
        }
    }
}
