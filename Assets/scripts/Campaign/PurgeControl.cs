using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonVeil
{
    // "Purge Control": the city's automated public-address voice. Announcements play
    // on story beats (level start, the quarantine and purge, boss intros, the core and
    // the evacuation) and a few ambient bulletins repeat while exploring. During the
    // Chapter 3 escape, evacuation orders repeat until the player is out. Every line
    // is subtitled. Clips live in Resources/NeonVeil/Voice (see the id of each line).
    public sealed class PurgeControl : MonoBehaviour
    {
        private static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            { "c1_start", "Attention. Sector nine is under quarantine order seven. All residents have been evacuated. Any remaining movement will be treated as hostile." },
            { "c1_ambient1", "Reminder. Curfew is in effect. Report unregistered activity to Purge Control." },
            { "c1_ambient2", "Power diversion detected in the dead district. Maintenance crews are not authorized to respond." },
            { "c1_ambient3", "Do not approach the infected. Do not attempt to communicate with the infected." },
            { "c1_quarantine", "Warning. You are entering a sealed quarantine zone. Turn back." },
            { "c1_purge", "Containment failure. Purge protocol engaged. All life signs in this sector will be terminated." },
            { "c2_start", "Skyline transit is suspended. Evacuation trains depart from the outer platforms only. Do not obstruct the line." },
            { "c2_ambient1", "Line integrity alert. Unauthorized passenger detected on the freight route." },
            { "c2_ambient2", "All transit staff, proceed to the evacuation platforms." },
            { "c2_ambient3", "Mind the gap. Live rail. Purge Control is not responsible for injury." },
            { "c2_boss", "Railwarden unit, activate. Line integrity above all." },
            { "c3_start", "Core access restricted. Purge Control has authority over this facility." },
            { "c3_ambient1", "Resonance levels critical. Non-essential personnel must evacuate." },
            { "c3_boss", "Veilheart response engaged. The intruder will be purged." },
            { "c3_coreready", "Core ready. Seal the core to begin evacuation." },
            { "c3_evac1", "Evacuation order in effect. All personnel proceed to the evacuation gate immediately." },
            { "c3_evac2", "This is not a drill. Core collapse is imminent. Evacuate now." },
            { "c3_evac3", "Evacuation window closing. Proceed to the gate." },
            { "c3_lost", "Evacuation window lost. Resetting containment." },
            { "c3_victory", "Veilheart signal lost. The evacuation gate is open." },
        };

        // A phrase in an on-screen message (section titles, objectives, alerts, boss
        // cards) and the announcement it triggers. Each plays once per visit.
        private static readonly (string phrase, string id)[] Beats =
        {
            ("QUARANTINE ZONE", "c1_quarantine"),
            ("PURGE PROTOCOL", "c1_purge"),
            ("THE RAILWARDEN", "c2_boss"),
            ("VEILHEART SOVEREIGN", "c3_boss"),
            ("CORE READY", "c3_coreready"),
            ("EVACUATION ACTIVE", "c3_evac1"),
            ("EVACUATION WINDOW LOST", "c3_lost"),
            ("EVACUATION GATE IS OPEN", "c3_victory"),
        };
        private static readonly string[][] Ambient =
        {
            new[] { "c1_ambient1", "c1_ambient2", "c1_ambient3" },
            new[] { "c2_ambient1", "c2_ambient2", "c2_ambient3" },
            new[] { "c3_ambient1" },
        };
        private static readonly string[] EvacuationOrders = { "c3_evac2", "c3_evac3", "c3_evac1" };

        private static PurgeControl instance;
        private ChapterGame game;
        private AudioSource source;
        private Text subtitle;
        private CanvasGroup subtitleGroup;
        private readonly HashSet<string> spoken = new HashSet<string>();
        private readonly Queue<string> queue = new Queue<string>();
        private float startAt = -1f, nextAmbientAt, nextEvacuationAt, subtitleUntil;
        private int ambientIndex, evacuationIndex;
        private bool evacuating;

        // Called with any message the HUD shows; plays the matching announcement.
        public static void Hear(string message)
        {
            if (instance == null || string.IsNullOrEmpty(message)) return;
            string upper = message.ToUpperInvariant();
            foreach (var beat in Beats)
                if (upper.Contains(beat.phrase)) instance.Say(beat.id, beat.id == "c3_lost");
        }

        private void Awake()
        {
            instance = this;
            game = GetComponent<ChapterGame>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = 32;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (NeonAudio.Instance != null) NeonAudio.Instance.VoiceSpeaking = false;
        }

        private void Say(string id, bool repeatable = false)
        {
            if (!Lines.ContainsKey(id) || (!repeatable && spoken.Contains(id)) || queue.Contains(id)) return;
            spoken.Add(id);
            queue.Enqueue(id);
        }

        private void Update()
        {
            if (game == null) return;
            var state = game.State;
            bool live = state == ChapterGame.GameState.Playing || state == ChapterGame.GameState.Cinematic;
            float now = Time.unscaledTime;

            // Pause with the game; stop when the run ends or the menus return.
            if (state == ChapterGame.GameState.Paused) { if (source.isPlaying) source.Pause(); }
            else if (live) source.UnPause();
            else if (state != ChapterGame.GameState.Dying) { source.Stop(); queue.Clear(); }

            int chapter = Mathf.Clamp(game.LevelIndex, 0, 2);
            if (live && startAt < 0f)
            {
                startAt = now + 1.6f;
                nextAmbientAt = now + 40f;
            }
            if (game.CanPlay && startAt > 0f && now >= startAt) { Say("c" + (chapter + 1) + "_start"); startAt = float.MaxValue; }

            // Evacuation orders repeat for as long as the escape is on.
            if (game.EvacuationSprint && game.CanPlay)
            {
                if (!evacuating) { evacuating = true; Say("c3_evac1"); nextEvacuationAt = now + 16f; }
                else if (now >= nextEvacuationAt && !source.isPlaying && queue.Count == 0)
                {
                    Say(EvacuationOrders[evacuationIndex++ % EvacuationOrders.Length], true);
                    nextEvacuationAt = now + 13f;
                }
            }
            else if (!game.EvacuationSprint) evacuating = false;

            // Ambient bulletins while exploring, never over a fight's own music cues.
            if (game.CanPlay && !evacuating && now >= nextAmbientAt && !source.isPlaying && queue.Count == 0)
            {
                var pool = Ambient[chapter];
                Say(pool[ambientIndex++ % pool.Length], true);
                nextAmbientAt = now + Random.Range(50f, 75f);
            }

            if (live && !source.isPlaying && queue.Count > 0)
            {
                string id = queue.Dequeue();
                var clip = Resources.Load<AudioClip>("NeonVeil/Voice/" + id);
                if (clip != null)
                {
                    source.clip = clip;
                    source.Play();
                    ShowSubtitle(Lines[id], clip.length);
                }
            }

            var audio = NeonAudio.Instance;
            if (audio != null)
            {
                source.volume = audio.EffectsVolume;
                source.mute = audio.Muted;
                audio.VoiceSpeaking = source.isPlaying;
            }
            if (subtitleGroup != null)
                subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, now < subtitleUntil && state != ChapterGame.GameState.Paused ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        }

        private void ShowSubtitle(string text, float seconds)
        {
            if (subtitle == null) BuildSubtitle();
            if (subtitle == null) return;
            subtitle.text = "<color=#ff6a7a><b>PURGE CONTROL</b></color>   " + text;
            subtitleUntil = Time.unscaledTime + Mathf.Max(2.5f, seconds - .6f);
        }

        private void BuildSubtitle()
        {
            var hud = FindAnyObjectByType<CompactHud>();
            var canvas = hud != null ? hud.GetComponentInParent<Canvas>() : FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            var holder = new GameObject("Purge Control subtitle", typeof(RectTransform), typeof(CanvasGroup));
            holder.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)holder.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .115f);
            rect.sizeDelta = new Vector2(1180f, 64f);
            subtitleGroup = holder.GetComponent<CanvasGroup>();
            subtitleGroup.alpha = 0f;
            subtitleGroup.blocksRaycasts = subtitleGroup.interactable = false;
            subtitle = new GameObject("Line", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            subtitle.transform.SetParent(holder.transform, false);
            var line = subtitle.rectTransform;
            line.anchorMin = Vector2.zero; line.anchorMax = Vector2.one; line.offsetMin = line.offsetMax = Vector2.zero;
            Font font = canvas.GetComponentInChildren<Text>(true)?.font;
            subtitle.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            subtitle.fontSize = 21;
            subtitle.alignment = TextAnchor.MiddleCenter;
            subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitle.verticalOverflow = VerticalWrapMode.Overflow;
            subtitle.supportRichText = true;
            subtitle.raycastTarget = false;
            subtitle.color = new Color(.82f, .95f, 1f);
            var outline = subtitle.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, .85f);
            outline.effectDistance = new Vector2(1.6f, -1.6f);
        }
    }
}
