using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonVeil.Editor
{
    // Updates authored instructions in place; the existing screens and callbacks retain ownership.
    public static class NeonVeilRevisionUISetup
    {
        [MenuItem("NEON VEIL/Project 3/Update Shield And Chapter Guidance")]
        public static void ApplyGuidance() { ApplyCurrentScene(); }

        public static int ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before updating chapter guidance.");
            Scene scene = SceneManager.GetActiveScene();
            string[] paths = { "Assets/Scenes/NeonVeilChapter1.unity", "Assets/Scenes/NeonVeilChapter2_Playable.unity", "Assets/Scenes/NeonVeilChapter3.unity" };
            int chapter = Array.IndexOf(paths, scene.path);
            if (chapter < 0) throw new InvalidOperationException("Open a playable Neon Veil chapter.");
            var ui = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ChapterUI>(true)).Single();
            var data = new SerializedObject(ui);
            var game = data.FindProperty("game").objectReferenceValue as ChapterGame;
            var core = data.FindProperty("core").objectReferenceValue as CoreEscape;
            var story = ui.transform.Find("Story Intro/Story card/Story")?.GetComponent<Text>();
            var controls = ui.transform.Find("Settings/Settings card/Controls")?.GetComponent<Text>();
            if (game == null || story == null || controls == null)
                throw new InvalidOperationException("Retain the existing chapter story and Settings controls before updating guidance.");
            int seconds = core != null ? Mathf.CeilToInt(new SerializedObject(core).FindProperty("escapeTime").floatValue) : 115;
            string clock = seconds / 60 + ":" + (seconds % 60).ToString("00");
            string[] stories = {
                "The quarantine on Veyra-9 has failed. Mimics stalk the streets, and the Sentinels still hunt anyone who moves.\n\nYou are Subject 09, an operative rebuilt with cybernetics. The extraction tower is transmitting a signal. It may be your only way out.",
                "The extraction tower leads to a freight line high above the district. Its last train is gone, but the signal is stronger here.\n\nThe Railwarden has sealed the terminal. Beyond it lies the source of the outbreak.",
                "The signal comes from inside the reactor. Alien tissue has grown through its cables and sealed the evacuation route.\n\nSomething inside is keeping the core alive. Seal it, then outrun the collapse before the Sovereign wakes."
            };
            string Tip(string title, string tip) => "<color=#50E7FF><b>" + title + "</b></color>\n" + tip;
            string[] guides = {
                Tip("MOVE   /   ATTACK", "A/D or arrows to move. Space to jump. Left click to slash. You get one slash per jump.") +
                    "\n\n" + Tip("SHIFT   /   PHASE STRIKE      +      Q   /   SHIELD", "Phase through threats with Shift. Tap Q to block damage for half a second. Shield recharges in one second.") +
                    "\n\n" + Tip("EXTRACTION", $"Defeat {game.RequiredDefeats} enemies and reach the beacon. Green kits heal, boots boost speed and energy cells are optional."),
                Tip("NEW   /   ENERGY PARRY", "Face a pulse and right-click just before impact to send it back. Q blocks damage without reflecting it.") +
                    "\n\n" + Tip("TRANSIT GATE", $"Ride the freight lifts and phase across wide gaps. Defeat {game.RequiredDefeats} hostiles and disable the Railwarden.") +
                    "\n\n" + Tip("RAILWARDEN", "Parry an amber pulse, then slash twice. For the sweep, jump as the second blue flash fades. Red deals damage."),
                Tip("NEW   /   RESONANCE BREAK", "Hold E, then release at full charge to break locks or Brute armor. Protection ends at full charge and shares Q's cooldown.") +
                    "\n\n" + Tip("CORE CONSOLE", $"Break three locks and defeat {CoreEscape.RequiredKills} aliens. Tap E to seal the core. You have {clock} to sprint past enemies and break the exit lock.") +
                    "\n\n" + Tip("SOVEREIGN   /   NO TIME LIMIT", "Parry violet shots (cyan on return), release Resonance by the cracked shield, then slash the core. Watch for portal reinforcements.")
            };
            var card = story.transform.parent;
            var button = card.GetComponentInChildren<Button>(true);
            var action = button.GetComponentInChildren<Text>(true);
            var heading = card.Find("Heading").GetComponent<Text>();
            data.FindProperty("introHeading").objectReferenceValue = heading;
            data.FindProperty("introStory").objectReferenceValue = story;
            data.FindProperty("introAction").objectReferenceValue = action;
            data.FindProperty("briefing").stringValue = guides[chapter];
            data.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentMethodName(i) == nameof(ChapterGame.BeginLevel))
                    UnityEditor.Events.UnityEventTools.RegisterPersistentListener(button.onClick, i, ui.AdvanceIntro);
            action.text = "Mission briefing";
            EditorUtility.SetDirty(button);
            EditorUtility.SetDirty(action);
            story.text = stories[chapter];
            story.fontSize = 22; story.resizeTextForBestFit = true;
            story.resizeTextMinSize = 16; story.resizeTextMaxSize = 22;
            story.alignment = TextAnchor.MiddleCenter;
            story.rectTransform.anchoredPosition = new Vector2(0, -4);
            story.rectTransform.sizeDelta = new Vector2(506, 282);
            controls.text = "Move: A/D or arrows    Jump: Space    Attack: Left click\nPhase Strike: Left Shift\nShield: Q - 0.5s active, then 1s recharge\nParry: Right click (Chapters 2-3)\nResonance Break: hold E, then release (Chapter 3)\nSeal core: E near its console    Pause: Esc";
            controls.fontSize = 15; controls.resizeTextForBestFit = false;
            controls.rectTransform.anchoredPosition = new Vector2(0, -132);
            controls.rectTransform.sizeDelta = new Vector2(650, 124);
            EditorUtility.SetDirty(story); EditorUtility.SetDirty(controls);
            EditorSceneManager.MarkSceneDirty(scene);
            return 1;
        }
    }
}
