using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class NeonVeilLevelCardsSetup
    {
        private const string FramePath = "Assets/Sprites/UI/Polish/HudFrame.png";
        private static readonly string[] PreviewPaths = {
            "Assets/Sprites/Backgrounds/DeadDistrictFar.png",
            "Assets/Sprites/Chapter2/TransitSkyline.png",
            "Assets/Sprites/Chapter3/CoreVault.png"
        };

        [MenuItem("NEON VEIL/Project 3/Apply Chapter Preview Cards To Current Scene")]
        public static void ApplyCurrentScene()
        {
            Configure(null);
        }

        // Optional painted sprite inputs allow different crops without changing or processing image pixels.
        public static void ApplyWithPreviews(Sprite[] previews) { Configure(previews); }

        private static void Configure(Sprite[] previewOverrides)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode before changing chapter cards.");
            var menu = Object.FindAnyObjectByType<CampaignMenuUI>();
            if (menu == null) throw new InvalidOperationException("This scene has no campaign menu.");
            var data = new SerializedObject(menu);
            var select = data.FindProperty("levelSelectPanel").objectReferenceValue as GameObject;
            var card = select != null ? select.transform.Find("Chapter select card") as RectTransform : null;
            if (card == null) throw new InvalidOperationException("The existing Chapter Select card is missing.");
            var frame = AssetDatabase.LoadAllAssetsAtPath(FramePath).OfType<Sprite>().FirstOrDefault(s => s.name == "HudFrame");
            if (frame == null) throw new InvalidOperationException("Import the painted gunmetal HudFrame sprite first.");
            var buttonsProperty = data.FindProperty("levelButtons");
            var labelsProperty = data.FindProperty("levelLabels");
            if (buttonsProperty.arraySize < 3 || labelsProperty.arraySize < 3) throw new InvalidOperationException("Three authored chapter buttons are required.");
            var buttons = Enumerable.Range(0, 3).Select(i => buttonsProperty.GetArrayElementAtIndex(i).objectReferenceValue as Button).ToArray();
            var titles = Enumerable.Range(0, 3).Select(i => labelsProperty.GetArrayElementAtIndex(i).objectReferenceValue as Text).ToArray();
            if (buttons.Any(b => b == null) || titles.Any(t => t == null)) throw new InvalidOperationException("Existing chapter callbacks and labels must be assigned.");
            Font font = titles[0].font != null ? titles[0].font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            card.sizeDelta = new Vector2(1050, 650);
            PaintFrame(card.GetComponent<Image>(), frame);
            SetText(card.Find("Heading")?.GetComponent<Text>(), font, 32, TextAnchor.MiddleCenter, new Vector2(0, 268), new Vector2(920, 44));
            SetText(card.Find("Instructions")?.GetComponent<Text>(), font, 19, TextAnchor.MiddleCenter, new Vector2(0, 223), new Vector2(920, 30));
            var previews = new RawImage[3];
            var badges = new Text[3];
            var descriptions = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var button = buttons[i];
                Place(button.GetComponent<RectTransform>(), new Vector2(0, 135 - i * 145), new Vector2(940, 128));
                PaintFrame(button.GetComponent<Image>(), frame);
                button.targetGraphic = button.GetComponent<Image>();
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(.78f, 1f, 1f);
                colors.selectedColor = new Color(.7f, .96f, 1f);
                colors.pressedColor = new Color(.55f, .8f, .9f);
                colors.disabledColor = new Color(.45f, .55f, .62f, 1f);
                colors.colorMultiplier = 1;
                button.colors = colors;
                // Existing persistent callbacks and Navigation are intentionally kept on this exact button.
                var previewBorder = Rect(button.transform, "Preview border", typeof(Image), typeof(RectMask2D));
                Place(previewBorder, new Vector2(-320, 0), new Vector2(250, 104));
                previewBorder.GetComponent<Image>().color = new Color(.18f, .62f, .72f, 1);
                previewBorder.GetComponent<Image>().raycastTarget = false;
                var previewRect = Rect(previewBorder, "Painted chapter preview", typeof(RawImage));
                Stretch(previewRect, 2);
                var preview = previewRect.GetComponent<RawImage>();
                preview.raycastTarget = false;
                Sprite supplied = previewOverrides != null && i < previewOverrides.Length ? previewOverrides[i] : null;
                if (supplied != null)
                {
                    preview.texture = supplied.texture;
                    var r = supplied.rect;
                    preview.uvRect = FillCrop(new Rect(r.x / supplied.texture.width, r.y / supplied.texture.height, r.width / supplied.texture.width, r.height / supplied.texture.height), supplied.rect.width / supplied.rect.height, 246f / 100f);
                }
                else
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(PreviewPaths[i]);
                    if (texture == null) throw new InvalidOperationException("Chapter preview art is missing: " + PreviewPaths[i]);
                    preview.texture = texture;
                    preview.uvRect = FillCrop(new Rect(0, 0, 1, 1), (float)texture.width / texture.height, 246f / 100f);
                }
                previews[i] = preview;
                SetText(titles[i], font, 26, TextAnchor.MiddleLeft, new Vector2(35, 20), new Vector2(400, 42));
                titles[i].fontStyle = FontStyle.Bold;
                titles[i].raycastTarget = false;
                var description = Text(button.transform, "Chapter summary", font);
                SetText(description, font, 17, TextAnchor.MiddleLeft, new Vector2(35, -22), new Vector2(400, 30));
                description.raycastTarget = false;
                descriptions[i] = description;
                var badge = Rect(button.transform, "Status badge", typeof(Image));
                Place(badge, new Vector2(370, 0), new Vector2(142, 42));
                badge.GetComponent<Image>().raycastTarget = false;
                var label = Text(badge, "Status", font);
                SetText(label, font, 18, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(134, 38));
                label.fontStyle = FontStyle.Bold;
                label.raycastTarget = false;
                badges[i] = label;
                EditorUtility.SetDirty(button);
            }
            var back = card.Find("Back") as RectTransform;
            if (back != null)
            {
                Place(back, new Vector2(0, -280), new Vector2(240, 48));
                PaintFrame(back.GetComponent<Image>(), frame);
                var text = back.GetComponentInChildren<Text>(true);
                if (text != null) SetText(text, font, 21, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(210, 40));
            }
            CampaignSceneSetup.ArrayReferences(menu, "levelPreviews", previews);
            CampaignSceneSetup.ArrayReferences(menu, "levelBadges", badges);
            CampaignSceneSetup.ArrayReferences(menu, "levelDescriptions", descriptions);
            menu.Refresh();
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            Debug.Log("Three chapter preview cards prepared; existing chapter callbacks and progress rules retained.");
        }

        private static Rect FillCrop(Rect area, float sourceAspect, float targetAspect)
        {
            if (sourceAspect > targetAspect)
            {
                float width = area.width * targetAspect / sourceAspect;
                return new Rect(area.x + (area.width - width) * .5f, area.y, width, area.height);
            }
            float height = area.height * sourceAspect / targetAspect;
            return new Rect(area.x, area.y + (area.height - height) * .5f, area.width, height);
        }
        private static void PaintFrame(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4;
            image.color = Color.white;
        }
        private static RectTransform Rect(Transform parent, string name, params Type[] components)
        {
            var rect = parent.Find(name) as RectTransform;
            if (rect == null)
            {
                rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(parent, false);
            }
            foreach (var type in components) if (rect.GetComponent(type) == null) rect.gameObject.AddComponent(type);
            return rect;
        }
        private static Text Text(Transform parent, string name, Font font)
        {
            var rect = Rect(parent, name, typeof(CanvasRenderer), typeof(Text));
            var label = rect.GetComponent<Text>();
            label.font = font;
            return label;
        }
        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one * .5f;
            rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
            rect.localScale = Vector3.one;
        }
        private static void SetText(Text label, Font font, int size, TextAnchor alignment, Vector2 position, Vector2 dimensions)
        {
            if (label == null) return;
            label.font = font; label.fontSize = size; label.alignment = alignment;
            label.color = Color.white;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = false;
            label.raycastTarget = false;
            Place(label.rectTransform, position, dimensions);
        }
    }
}
