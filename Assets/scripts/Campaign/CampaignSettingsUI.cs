using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonVeil
{
    public class CampaignSettingsUI : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private ChapterUI ui;
        [SerializeField] private GameObject panel;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Toggle musicMute;
        [SerializeField] private Text musicValue;
        [SerializeField] private Text effectsValue;
        private bool resumeOnClose;
        private GameObject returnSelection;
        public bool IsOpen => panel.activeSelf;

        public void Open()
        {
            bool playing = game.CanPlay;
            returnSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (playing) game.Pause();
            resumeOnClose = playing;
            NeonAudio.Instance?.ResumeMusicAfterInteraction();
            Refresh(); panel.SetActive(true); panel.transform.SetAsLastSibling();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
        }

        public void Close()
        {
            bool resume = resumeOnClose; resumeOnClose = false; panel.SetActive(false);
            if (resume) game.Resume();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(returnSelection != null && returnSelection.activeInHierarchy ? returnSelection : null);
        }

        public bool CloseOnEscape() { if (!IsOpen) return false; Close(); return true; }
        public void HideForStateChange() { panel.SetActive(false); resumeOnClose = false; }
        public void SetMusic(float value) { NeonAudio.Instance?.SetMusicVolume(value); RefreshValues(); }
        public void SetEffects(float value) { NeonAudio.Instance?.SetEffectsVolume(value); RefreshValues(); }
        public void MuteMusic(bool value) { ui.SetMuted(value); }
        public void PreviewEffect() { NeonAudio.Instance?.Play(NeonAudio.Cue.Collect); }

        private void Refresh()
        {
            var audio = NeonAudio.Instance; if (audio == null) return;
            musicSlider.SetValueWithoutNotify(audio.MusicVolume); effectsSlider.SetValueWithoutNotify(audio.EffectsVolume);
            musicMute.SetIsOnWithoutNotify(audio.Muted); RefreshValues();
        }

        private void RefreshValues()
        {
            var audio = NeonAudio.Instance; if (audio == null) return;
            musicValue.text = Mathf.RoundToInt(audio.MusicVolume * 100) + "%";
            effectsValue.text = Mathf.RoundToInt(audio.EffectsVolume * 100) + "%";
        }
    }
}
