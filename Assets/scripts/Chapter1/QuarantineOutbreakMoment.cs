using UnityEngine;

namespace NeonVeil
{
    public class QuarantineOutbreakMoment : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private ChapterUI ui;
        [SerializeField] private Transform player;
        [SerializeField] private AudioSource alarm;
        [SerializeField] private SpriteRenderer[] warningLights;
        [SerializeField] private CanvasGroup purgeAlert;
        [SerializeField] private float triggerX = 438f;
        [SerializeField] private float warningDuration = 4.2f;

        private Color[] normalColors;
        private float warningEndsAt;
        private bool triggered;
        private bool armed = true;

        private void Awake()
        {
            normalColors = new Color[warningLights.Length];
            for (int i = 0; i < warningLights.Length; i++)
                normalColors[i] = warningLights[i].color;
            if (purgeAlert != null)
                purgeAlert.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (alarm != null && NeonAudio.Instance != null)
                alarm.volume = NeonAudio.Instance.EffectsVolume * 0.45f;
            if (game.CheckpointNumber >= 4 || player.position.x > triggerX + 60f)
            {
                if (triggered) ClearWarning();
                triggered = armed = false;
                return;
            }
            if (!armed && player.position.x < triggerX - 4f)
                armed = true;

            if (!triggered && armed && game.CanPlay && player.position.x >= triggerX)
                TriggerOutbreak();

            if (!triggered)
                return;

            if (!game.CanPlay)
            {
                if (game.State == ChapterGame.GameState.Paused)
                {
                    if (alarm != null && alarm.isPlaying) alarm.Pause();
                    return;
                }
                ClearWarning();
                triggered = false;
                return;
            }

            if (alarm != null && NeonAudio.Instance != null)
                alarm.volume = NeonAudio.Instance.EffectsVolume * 0.45f;

            if (Time.time < warningEndsAt)
            {
                if (alarm != null && !alarm.isPlaying) alarm.UnPause();
                ui.SetPriorityAlert(true);
                float flash = PlayOptions.QuietMotion ? .7f : Mathf.PingPong(Time.time * 5f, 1f);
                for (int i = 0; i < warningLights.Length; i++)
                    warningLights[i].color = Color.Lerp(normalColors[i],
                        new Color(1f, 0.18f, 0.25f, normalColors[i].a), flash);
                if (purgeAlert != null)
                {
                    purgeAlert.gameObject.SetActive(true);
                    purgeAlert.alpha = 0.85f + 0.15f * flash;
                }
            }
            else
            {
                ClearWarning();
                ui.ShowSection("04  QUARANTINE ZONE",
                    "Watch for amber eyes. Shield the lunge with Q, then counterattack.");
                triggered = false;
            }
        }

        private void ClearWarning()
        {
            if (alarm != null) alarm.Stop();
            ui.SetPriorityAlert(false);
            for (int i = 0; i < warningLights.Length; i++)
                warningLights[i].color = normalColors[i];
            if (purgeAlert != null)
                purgeAlert.gameObject.SetActive(false);
        }

        private void TriggerOutbreak()
        {
            ui.SetPriorityAlert(true);
            triggered = true;
            armed = false;
            warningEndsAt = Time.time + warningDuration;
            ui.ShowSection("PURGE PROTOCOL",
                "Containment failed. Mimics released.");
            if (purgeAlert != null)
            {
                purgeAlert.gameObject.SetActive(true);
                purgeAlert.alpha = 1f;
            }
            if (alarm == null || alarm.clip == null) NeonAudio.Instance?.Play(NeonAudio.Cue.Alarm);
            else
            {
                if (NeonAudio.Instance != null)
                    alarm.volume = NeonAudio.Instance.EffectsVolume * 0.45f;
                alarm.Play();
            }
        }
    }
}