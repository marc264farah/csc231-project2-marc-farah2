using UnityEngine;

namespace NeonVeil
{
    public class ResponsiveInterface : MonoBehaviour
    {
        [SerializeField] private RectTransform canvas;
        [SerializeField] private RectTransform[] headerPanels;
        [SerializeField] private RectTransform[] menuCards;
        [SerializeField] private RectTransform tutorial;
        private Vector2[] headerPositions;
        private float previousWidth = -1;
        private float previousHeight = -1;

        private void Awake()
        {
            headerPositions = new Vector2[headerPanels.Length];
            for (int i = 0; i < headerPanels.Length; i++) headerPositions[i] = headerPanels[i].anchoredPosition;
        }

        private void LateUpdate()
        {
            float width = canvas.rect.width, height = canvas.rect.height;
            if (width <= 0 || height <= 0 || (width == previousWidth && height == previousHeight)) return;
            previousWidth = width; previousHeight = height;
            float scale = Mathf.Min(1f, width / 1280f);
            for (int i = 0; i < headerPanels.Length; i++)
            {
                var panel = headerPanels[i];
                float anchor = panel.anchorMin.x - .5f;
                panel.anchoredPosition = new Vector2((anchor * 1280f + headerPositions[i].x) * scale - anchor * width, headerPositions[i].y * scale);
                panel.localScale = Vector3.one * scale;
            }
            foreach (var card in menuCards)
                card.localScale = Vector3.one * Mathf.Min(1f, (width - 24f) / card.rect.width, (height - 24f) / card.rect.height);
            if (tutorial != null)
            {
                tutorial.anchorMin = tutorial.anchorMax = new Vector2(.5f, 1);
                tutorial.pivot = new Vector2(.5f, 1);
                tutorial.anchoredPosition = new Vector2(0, -190f * scale);
                tutorial.localScale = Vector3.one * Mathf.Min(scale, (width - 24f) / tutorial.rect.width);
            }
        }
    }
}
