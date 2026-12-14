using UnityEngine;

namespace NeonVeil
{
    // A collectible terminal in the level. Placed by the editor tool "Place Story Logs".
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class DataLog : MonoBehaviour
    {
        [SerializeField] private int logId;
        [SerializeField] private SpriteRenderer visual;
        private ChapterGame game;
        private Vector3 rest;

        private void Awake()
        {
            game = FindAnyObjectByType<ChapterGame>();
            if (visual != null) rest = visual.transform.localPosition;
        }

        private void Start()
        {
            if (StoryLogs.IsFound(logId)) gameObject.SetActive(false);
        }

        private void Update()
        {
            if (visual == null) return;
            float bob = PlayOptions.QuietMotion ? 0f : Mathf.Sin(Time.time * 2.4f + transform.position.x) * .08f;
            visual.transform.localPosition = rest + Vector3.up * bob;
            visual.color = Color.Lerp(new Color(1f, .78f, .35f), new Color(1f, .95f, .7f), .5f + .5f * Mathf.Sin(Time.time * 3f));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (game == null || !game.CanPlay || other.GetComponent<Subject09Controller>() == null) return;
            if (logId < 0 || logId >= StoryLogs.All.Length) return;
            StoryLogs.MarkFound(logId);
            var entry = StoryLogs.All[logId];
            int found = StoryLogs.FoundInChapter(entry.Chapter);
            game.ShowCriticalAlert($"DATA LOG {found}/{StoryLogs.PerChapter}  /  {entry.Title}", entry.Text, 7f);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Scan);
            gameObject.SetActive(false);
        }
    }
}
