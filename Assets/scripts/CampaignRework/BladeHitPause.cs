using UnityEngine;

namespace NeonVeil
{
    // A few real-time milliseconds of impact emphasis; menus always retain control of time scale.
    public sealed class BladeHitPause : MonoBehaviour
    {
        private const float ImpactScale = .08f;
        private ChapterGame game;
        private float endsAt;
        private bool active;
        public bool IsActive => active;
        private void Awake() { game = FindAnyObjectByType<ChapterGame>(); }
        public void Request(float duration)
        {
            if (game == null || !game.CanPlay || Time.timeScale <= 0 || duration <= 0) return;
            endsAt = Mathf.Max(endsAt, Time.unscaledTime + Mathf.Min(.065f, duration));
            active = true;
            Time.timeScale = ImpactScale;
        }
        private void Update()
        {
            if (!active) return;
            if (game == null || !game.CanPlay)
            {
                // Pause, death and completion have set their own scale. Never resume them here.
                active = false;
                return;
            }
            if (Time.unscaledTime >= endsAt) Release();
        }
        public void Release()
        {
            if (active && game != null && game.CanPlay && Mathf.Approximately(Time.timeScale, ImpactScale))
                Time.timeScale = 1f;
            active = false;
            endsAt = 0;
        }
        private void OnDisable() { Release(); }
    }
}
