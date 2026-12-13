using UnityEngine;
using UnityEngine.UI;

namespace NeonVeil
{
    // One small atlas per HUD. The housing and empty sockets stay fixed while
    // the existing individual health images light up, discharge and recover.
    internal sealed class SuitHealthDisplay
    {
        private const int Scale = 4, Width = 172, Height = 30;
        private const float BankLeft = 30f, BankWidth = 130f, Slope = .29f;
        private readonly Texture2D atlas;
        private readonly Sprite housing, charge;
        private readonly float pitch;

        public SuitHealthDisplay(RectTransform card, Image[] segments)
        {
            pitch = BankWidth / segments.Length;
            int w = Width * Scale;
            int h = Height * Scale;
            int cellWidth = Mathf.CeilToInt((pitch + 6f) * Scale);
            int cellHeight = 16 * Scale;
            atlas = new Texture2D(w, h + cellHeight + 4, TextureFormat.RGBA32, false)
            {
                name = "Subject 09 • suit vitals",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[w * atlas.height];
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                pixels[j*w+i] = HousingPixel((i+.5f)/Scale, (j+.5f)/Scale);

            for (int j = 0; j < cellHeight; j++)
            for (int i = 0; i < cellWidth; i++)
            {
                float y = (j+.5f)/Scale - 8f;
                float x = (i+.5f-cellWidth*.5f)/Scale - y*Slope;
                float edge = pitch*.5f - Mathf.Abs(x);
                if (edge < 1.2f || Mathf.Abs(y) > 7f) continue;
                // White highlights over a tintable glass lens.
                float light = y > 5.5f ? 1f : y > .75f ? .86f : .72f + .18f * (y+7f)/7f;
                if (edge < 2f || y < -5.6f) light *= .62f;
                if (x < -pitch*.12f && x > -pitch*.24f) light += .09f;
                pixels[(h + 3 + j)*w+i] = new Color(light, light, light, 1f);
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(false, true);
            housing = Cut(new Rect(0,0,w,h));
            charge = Cut(new Rect(0,h+3,cellWidth,cellHeight));

            var plate = new GameObject("Suit health housing", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            plate.transform.SetParent(card, false);
            plate.raycastTarget = false;
            plate.sprite = housing;
            plate.rectTransform.sizeDelta = new Vector2(Width,Height);
            Vector2 center = new Vector2(-54f,-8f);
            plate.rectTransform.anchoredPosition = center;
            plate.transform.SetSiblingIndex(segments[0].transform.GetSiblingIndex());
            for (int i = 0; i < segments.Length; i++)
            {
                var socket = card.Find("Health socket " + (i+1));
                if (socket != null) socket.gameObject.SetActive(false);
                var cell = segments[i];
                cell.sprite = charge;
                cell.raycastTarget = false;
                cell.rectTransform.sizeDelta = new Vector2(cellWidth/(float)Scale,16);
                cell.rectTransform.anchoredPosition = center + Vector2.right * (BankLeft + pitch*(i+.5f) - Width*.5f);
            }
        }

        private Sprite Cut(Rect region) => Sprite.Create(atlas, region, Vector2.one*.5f,
            100, 0, SpriteMeshType.FullRect);

        private Color32 HousingPixel(float x, float y)
        {
            float dy = y - 15f;
            float ay = Mathf.Abs(dy);
            float side = Mathf.Min(x, Width-x);
            float rim = Mathf.Min(side, 12f-ay, side + 6f-ay);
            Color32 ink = new Color32(3, 10, 16, 255);
            Color32 steel = new Color32(64, 85, 101, 255);
            Color32 shine = new Color32(155, 183, 193, 255);
            Color32 cyan = new Color32(59, 235, 252, 255);

            // Octagonal recessed medical badge with a machined silver lip.
            float dx = Mathf.Abs(x-14.5f);
            float badge = Mathf.Max(Mathf.Max(dx, ay), (dx+ay)*.707107f);
            if (badge < 14.5f)
            {
                if (badge > 13.5f) return ink;
                if (badge > 12.3f) return dy > 0 ? shine : steel;
                if (badge > 10.4f) return new Color32(35,54,68,255);
                if (badge > 9.6f) return new Color32(26,148,173,255);
                if (Mathf.Min(dx,ay) < 2f && Mathf.Max(dx,ay) < 6.4f)
                    return dy > .5f ? new Color32(186,255,255,255) : cyan;
                return Color32.Lerp(new Color32(16,85,103,255), ink, badge/10);
            }
            if (rim < 0) return default;
            if (rim < 1f) return ink;
            if (rim < 2f) return dy > 0 ? shine : steel;
            if (rim < 3.5f) return dy > 0 ? steel : new Color32(26,45,60,255);
            if (x > 164f)
            {
                if (ay < 3.5f && x < 167f) return new Color32(255,183,71,255);
                return steel;
            }
            float along = x - BankLeft - dy * Slope;
            if (along < 0 || along > BankWidth || ay > 7.3f) return ink;
            float seam = Mathf.Repeat(along,pitch);
            if (seam < 1f || pitch-seam < 1f) return ink;
            // Recessed, unlit cells remain countable against bright skies.
            if (ay > 6.3f) return steel;
            return Mathf.Repeat(x-y*.75f,5f)<1.3f ? new Color32(38,55,68,255) : new Color32(19,35,48,255);
        }

        public void Release()
        {
            Object.Destroy(charge);
            Object.Destroy(housing);
            Object.Destroy(atlas);
        }
    }
}
