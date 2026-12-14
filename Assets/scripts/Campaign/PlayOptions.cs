using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonVeil
{
    // Secondary keys preserve the chapter prompts and original keyboard/mouse bindings.
    internal static class PlayOptions
    {
        internal static readonly string[] Actions = { "Jump", "Attack", "Phase", "Parry", "Interact", "Shield" };
        private static readonly Key[] extra = new Key[6];
        public static bool QuietMotion { get; private set; }
        public static bool Large { get; private set; }
        // Bloom, colour grade, vignette and grain (NeonPostFX). On by default.
        public static bool ScreenEffects { get; private set; } = true;
        private static string Pref(string suffix) => CampaignProgress.Prefix + "Options." + suffix;
        public static void Read()
        {
            QuietMotion = PlayerPrefs.GetInt(Pref("Still")) != 0;
            Large = PlayerPrefs.GetInt(Pref("Large")) != 0;
            ScreenEffects = PlayerPrefs.GetInt(Pref("NoScreenFx")) == 0;
            for (int i=0;i<extra.Length;i++) extra[i] = (Key)PlayerPrefs.GetInt(Pref(Actions[i]));
        }
        public static void Toggle(bool motion)
        {
            if (motion) QuietMotion = !QuietMotion;
            else Large = !Large;
            PlayerPrefs.SetInt(Pref(motion ? "Still" : "Large"), (motion ? QuietMotion : Large) ? 1 : 0);
            PlayerPrefs.Save();
        }
        public static void ToggleScreenEffects()
        {
            ScreenEffects = !ScreenEffects;
            PlayerPrefs.SetInt(Pref("NoScreenFx"), ScreenEffects ? 0 : 1);
            PlayerPrefs.Save();
        }
        public static string Describe(int i) => Actions[i] + "    /    " + (extra[i] == Key.None ? "–" : extra[i].ToString());
        public static bool Bind(int i,Key key)
        {
            if (key != Key.None && ((int)key < (int)Key.A || (int)key > (int)Key.Z || key == Key.A || key == Key.D ||
                key == Key.Q || key == Key.E || System.Array.IndexOf(extra,key) >= 0)) return false;
            extra[i] = key;
            PlayerPrefs.SetInt(Pref(Actions[i]),(int)key);
            PlayerPrefs.Save();
            return true;
        }
        private static bool Extra(InputAction action, bool held)
        {
            int i = System.Array.IndexOf(Actions, action.name);
            if (i < 0 || extra[i] == Key.None || Keyboard.current == null) return false;
            var key = Keyboard.current[extra[i]];
            return held ? key.isPressed : key.wasPressedThisFrame;
        }
        public static bool Press(this InputAction action) => action.WasPressedThisFrame() || Extra(action,false);
        public static bool Held(this InputAction action) => action.IsPressed() || Extra(action,true);
    }
}
