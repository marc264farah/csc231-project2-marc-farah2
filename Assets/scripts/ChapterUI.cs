using UnityEngine;
using UnityEngine.UI;

namespace NeonVeil
{
    public partial class ChapterUI : MonoBehaviour
    {
        [SerializeField] private CampaignMenuUI campaignMenu;
        [SerializeField] private CampaignSettingsUI settingsMenu;

        [Header("References")]
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private Subject09Combat combat;

        [Header("Screens")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject introPanel;
        [SerializeField] private Text introHeading, introStory, introAction;
        [SerializeField, TextArea(6, 14)] private string briefing;
        private bool briefingShown;

        public void AdvanceIntro()
        {
            if (game.State != ChapterGame.GameState.Intro) return;
            if (briefingShown) { game.BeginLevel(); return; }
            briefingShown = true;
            introHeading.text = "MISSION BRIEFING";
            introStory.supportRichText = true;
            introStory.text = briefing;
            introStory.resizeTextMaxSize = 19;
            introAction.text = "Start chapter";
        }
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject completePanel;

        [Header("HUD")]
        [SerializeField] private CompactHud compactHud;
        [SerializeField] private Text healthLabel;
        [SerializeField] private Text cellLabel;
        [SerializeField] private Text defeatLabel;
        [SerializeField] private Text phaseLabel;
        [SerializeField] private Text sectionLabel;
        [SerializeField] private Text instructionLabel;
        [SerializeField] private Text checkpointLabel;
        [SerializeField] private Text resultLabel;
        [SerializeField] private Slider volume;
        [SerializeField] private Toggle mute;
        [SerializeField] private Text titleAudioLabel;
        [SerializeField] private Text hudAudioLabel;
        [SerializeField] private Text pauseAudioLabel;

        [SerializeField] private Text tutorialLabel;
        [SerializeField] private EnergyParry parry;
        [SerializeField] private Text parryLabel;
        [SerializeField] private RailwardenBoss boss;
        [SerializeField] private CoreEscape core;
        [SerializeField] private ResonanceBreak resonance;
        [SerializeField] private Text resonanceLabel;
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private Text bossLabel;

        private void Start()
        {
            SetupExtras();
            if (NeonAudio.Instance == null) return;
            if (volume != null) volume.SetValueWithoutNotify(NeonAudio.Instance.Volume);
            if (mute != null) mute.SetIsOnWithoutNotify(NeonAudio.Instance.Muted);
            UpdateAudioLabels();
        }

        private void Update()
        {
            UpdateDialog();
            if (!hudPanel.activeSelf) return;
            compactHud?.Refresh();
        }

        public void Show(ChapterGame.GameState state)
        {
            Dismiss();
            settingsMenu?.HideForStateChange();
            campaignMenu?.Show(state);
            titlePanel.SetActive(state == ChapterGame.GameState.Title);
            if (introPanel != null) introPanel.SetActive(state == ChapterGame.GameState.Intro);
            hudPanel.SetActive(state == ChapterGame.GameState.Playing || state == ChapterGame.GameState.Dying);
            pausePanel.SetActive(state == ChapterGame.GameState.Paused);
            gameOverPanel.SetActive(state == ChapterGame.GameState.GameOver);
            completePanel.SetActive(state == ChapterGame.GameState.Complete);
            compactHud?.OnScreenChanged(state);
            if (state == ChapterGame.GameState.Complete)
            {
                if (core != null && !game.Practice) Epilogue();
                int seconds = Mathf.FloorToInt(game.CompletionTime);
                string title = game.Practice ? "PRACTICE" : core != null ? "CORE SEALED" : boss != null ? "RAILWARDEN DOWN" : "EXTRACTED";
                if (!game.Practice && Flow != null)
                {
                    int scoreValue = CampaignProgress.RunScore(Flow.LevelIndex, game.CompletionTime, game.CellCount, game.CellTotal, game.Deaths);
                    title = $"RANK {CampaignProgress.Rank(scoreValue)}   /   {title}";
                }
                string score = game.Practice ? "" : $"   /   CELLS {game.CellCount}/{game.CellTotal}";
                resultLabel.text = $"{title}{score}   /   {seconds / 60}:{seconds % 60:00}\nDEATHS {game.Deaths}";
                if (CampaignFlow.BossRushFinished)
                {
                    int total = Mathf.FloorToInt(CampaignFlow.BossRushTime), best = Mathf.FloorToInt(CampaignFlow.BestBossRush);
                    resultLabel.text = $"BOSS RUSH   /   TOTAL {total / 60}:{total % 60:00}   /   BEST {best / 60}:{best % 60:00}\nDEATHS {game.Deaths}";
                }
                if (parry != null && parry.isActiveAndEnabled) resultLabel.text += $"   /   PERFECT PARRIES {parry.PerfectReflections}";
            }
        }

        // The compact HUD owns every in-game readout. The older label fields above
        // stay serialized only because the editor scene builders still read them.
        public void ShowSection(string section, string instruction) => compactHud?.ShowSection(section, instruction);
        public void WarnIncoming(bool left) => compactHud?.WarnIncoming(left);
        public void PickupNotice(string text) => compactHud?.Notify(text);
        public void ShowTarget(EnemyHealth enemy, bool blocked) => compactHud?.ShowTarget(enemy,blocked);
        public void ShowCheckpoint(int number = 0) => compactHud?.ShowCheckpoint(number);
        public void SetPriorityAlert(bool active) => compactHud?.SetPriority(active);
        public void ShowHint(string message) => compactHud?.ShowHint(message);
        public void ShowCriticalAlert(string title, string message, float duration = 4f) => compactHud?.ShowCriticalAlert(title, message, duration);

        public bool CloseSettingsOnEscape() { if (dialog != null) { Dismiss(); return true; } return settingsMenu != null && settingsMenu.CloseOnEscape(); }

        public void SetVolume(float amount)
        {
            NeonAudio.Instance?.SetVolume(amount);
        }

        public void SetMuted(bool muted)
        {
            NeonAudio.Instance?.SetMuted(muted);
            UpdateAudioLabels();
        }
        public void ToggleAudio()
        {
            if (NeonAudio.Instance == null) return;
            SetMuted(!NeonAudio.Instance.Muted);
            if (mute != null) mute.SetIsOnWithoutNotify(NeonAudio.Instance.Muted);
        }

        private void UpdateAudioLabels()
        {
            string label = NeonAudio.Instance != null && NeonAudio.Instance.Muted ? "MUSIC OFF" : "MUSIC ON";
            if (titleAudioLabel != null) titleAudioLabel.text = label;
            if (hudAudioLabel != null) hudAudioLabel.text = label;
            if (pauseAudioLabel != null) pauseAudioLabel.text = label;
        }    }
}
