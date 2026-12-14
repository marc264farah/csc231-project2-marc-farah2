using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NeonVeil
{
    // The HUD's visual skin: dark glass panels with chamfered corners and a thin
    // neon edge, drawn once in code as a 9-sliced sprite so every card shares it at
    // any size. Also reports whether the player is on a gamepad so key hints match.
    internal static class HudSkin
    {
        private const int Size = 64, Cut = 12, Border = 18;
        private static Sprite panel;
        private static bool padMode;

        public static Sprite Panel => panel != null ? panel : panel = BuildPanel();

        // True after the latest input came from a gamepad; false after keyboard or mouse.
        public static bool UsingGamepad
        {
            get
            {
                var pad = Gamepad.current;
                if (pad != null && pad.wasUpdatedThisFrame && Active(pad)) padMode = true;
                var keys = Keyboard.current;
                var mouse = Mouse.current;
                if ((keys != null && keys.anyKey.wasPressedThisFrame) ||
                    (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)))
                    padMode = false;
                return padMode;
            }
        }

        private static bool Active(Gamepad pad)
        {
            foreach (var control in pad.allControls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && button.wasPressedThisFrame) return true;
            return pad.leftStick.ReadValue().sqrMagnitude > .3f;
        }

        public static void Style(Image card)
        {
            if (card == null) return;
            card.sprite = Panel;
            card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 1f;
            var backing = card.transform.Find("Smoked glass backing");
            if (backing != null) backing.gameObject.SetActive(false);
        }

        public static void Shade(Text text)
        {
            if (text == null || text.GetComponent<Shadow>() != null) return;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, .02f, .04f, .9f);
            shadow.effectDistance = new Vector2(1f, -1f);
        }

        private static Sprite BuildPanel()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "HUD glass panel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var fill = new Color(.012f, .035f, .06f, .82f);
            var edge = new Color(.3f, .9f, 1f, .62f);
            var accent = new Color(.45f, .97f, 1f, 1f);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // Chamfer the top-left and bottom-right corners (y counts up from the bottom).
                float topLeft = x + (Size - 1 - y);
                float bottomRight = (Size - 1 - x) + y;
                float inside = Mathf.Min(topLeft - Cut, bottomRight - Cut, x, y, Size - 1 - x, Size - 1 - y);
                Color c;
                if (inside < 0f) c = Color.clear;
                else if (inside < 1.2f)
                {
                    // Brighter accent along the top-left chamfer and the top edge's first stretch.
                    bool lit = topLeft - Cut < 1.2f || (y == Size - 1 && x < Border + 4);
                    c = lit ? accent : edge;
                }
                else
                {
                    // Faint vertical gradient: a little lighter at the top like lit glass.
                    float shade = (float)y / Size;
                    c = new Color(fill.r + .02f * shade, fill.g + .03f * shade, fill.b + .04f * shade, fill.a);
                }
                pixels[y * Size + x] = c;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, 100f, 0,
                SpriteMeshType.FullRect, new Vector4(Border, Border, Border, Border));
        }
    }
}
