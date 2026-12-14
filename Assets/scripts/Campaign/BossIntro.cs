using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace NeonVeil
{
    // A short boss introduction driven by Timeline: letterbox bars slide in, the
    // camera frames the boss and a title card appears. Gameplay time is frozen; the
    // director runs on unscaled time. Jump, Attack or Pause skips it.
    //
    // The TimelineAsset is assembled in code (activation tracks for the bars and the
    // card) so the editor scene builders do not need to know about it.
    public sealed class BossIntro : MonoBehaviour
    {
        private const float Length = 3.4f;
        private PlayableDirector director;
        private RectTransform topBar, bottomBar;
        private CanvasGroup card;
        private Text cardTitle, cardSubtitle;
        private Action finished;
        private bool running;
        private float startedAt;

        public bool Running => running;

        public static BossIntro For(Canvas canvas)
        {
            var intro = canvas.GetComponentInChildren<BossIntro>(true);
            if (intro != null) return intro;
            var root = new GameObject("Boss intro", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)root.transform);
            intro = root.AddComponent<BossIntro>();
            intro.Build(canvas);
            return intro;
        }

        private void Build(Canvas canvas)
        {
            Font font = canvas.GetComponentInChildren<Text>(true)?.font;
            topBar = Bar("Letterbox top", new Vector2(0, 1));
            bottomBar = Bar("Letterbox bottom", new Vector2(0, 0));

            var cardObject = new GameObject("Boss title card", typeof(RectTransform), typeof(CanvasGroup));
            cardObject.transform.SetParent(transform, false);
            var cardRect = (RectTransform)cardObject.transform;
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(.5f, .23f);
            cardRect.sizeDelta = new Vector2(900, 120);
            card = cardObject.GetComponent<CanvasGroup>();
            cardTitle = Line(cardRect, font, 44, 22, new Color(1f, .42f, .5f));
            cardTitle.fontStyle = FontStyle.Bold;
            cardSubtitle = Line(cardRect, font, 18, -26, new Color(.75f, .93f, 1f));

            director = gameObject.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            director.extrapolationMode = DirectorWrapMode.None;

            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            timeline.name = "Boss intro";
            Activate(timeline, "Letterbox", topBar.parent.gameObject, 0, Length);
            Activate(timeline, "Title card", cardObject, .55f, Length - .55f);
            director.playableAsset = timeline;
            director.stopped += _ => Finish();
            topBar.parent.gameObject.SetActive(false);
            cardObject.SetActive(false);
        }

        private void Activate(TimelineAsset timeline, string name, GameObject target, double start, double duration)
        {
            var track = timeline.CreateTrack<ActivationTrack>(null, name);
            var clip = track.CreateDefaultClip();
            clip.start = start;
            clip.duration = duration;
            director.SetGenericBinding(track, target);
        }

        public void Play(Transform focus, string title, string subtitle, Action onFinished)
        {
            finished = onFinished;
            cardTitle.text = title;
            cardSubtitle.text = subtitle;
            running = true;
            startedAt = Time.unscaledTime;
            FollowCamera2D.Focus(focus);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Rumble);
            director.time = 0;
            director.Play();
        }

        // Finishes directly instead of relying on the director's stopped event, so a
        // skip on any frame (even the one the intro starts on) always hands play back.
        public void Skip()
        {
            if (!running) return;
            director.Stop();
            Finish();
        }

        private void Update()
        {
            if (!running) return;
            // Watchdog: never hold the game in the cinematic past the intro's length.
            if (Time.unscaledTime - startedAt > Length + .6f) { director.Stop(); Finish(); return; }
            // Ease the bars and the card; Timeline handles when they exist.
            float t = (float)director.time;
            float bars = PlayOptions.QuietMotion ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Min(t / .35f, (Length - t) / .35f));
            topBar.anchoredPosition = new Vector2(0, (1f - bars) * 90f);
            bottomBar.anchoredPosition = new Vector2(0, -(1f - bars) * 90f);
            card.alpha = Mathf.Clamp01(Mathf.Min((t - .55f) / .3f, (Length - t) / .3f));
        }

        private void Finish()
        {
            if (!running) return;
            running = false;
            topBar.parent.gameObject.SetActive(false);
            card.gameObject.SetActive(false);
            FollowCamera2D.Focus(null);
            var callback = finished;
            finished = null;
            callback?.Invoke();
        }

        private RectTransform Bar(string name, Vector2 anchor)
        {
            Transform holder = transform.Find("Letterbox");
            if (holder == null)
            {
                holder = new GameObject("Letterbox", typeof(RectTransform)).transform;
                holder.SetParent(transform, false);
                Stretch((RectTransform)holder);
            }
            var bar = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bar.transform.SetParent(holder, false);
            bar.color = Color.black;
            bar.raycastTarget = false;
            var rect = bar.rectTransform;
            rect.anchorMin = new Vector2(0, anchor.y);
            rect.anchorMax = new Vector2(1, anchor.y);
            rect.pivot = new Vector2(.5f, anchor.y);
            rect.sizeDelta = new Vector2(0, 90);
            return rect;
        }

        private static Text Line(RectTransform parent, Font font, int size, float y, Color color)
        {
            var text = new GameObject("Line", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(900, size + 16);
            text.rectTransform.anchoredPosition = new Vector2(0, y);
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
