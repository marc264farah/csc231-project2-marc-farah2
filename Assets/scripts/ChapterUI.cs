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
        private bool priorityAlert;
        private float hideHintAt;
        private float hideCheckpointAt;
        private int lastHealth = -1;
        private int lastCells = -1;
        private int lastDefeats = -1;
        private string lastPhaseText;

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
            if (compactHud != null)
            {
                compactHud.Refresh();
                return;
            }
            if (tutorialLabel != null)
            {
                float scale = Mathf.Min(1f, GetComponent<RectTransform>().rect.width / 1280f);
                bool bossVisible = (boss != null && boss.IsActive && !boss.IsDefeated) || (core != null && core.FinalBoss != null && core.FinalBoss.IsActive && !core.FinalBoss.IsDefeated);
                ((RectTransform)tutorialLabel.transform.parent).anchoredPosition = new Vector2(0, -(bossVisible ? 240f : 190f) * scale);
            }
            if (priorityAlert && hideCheckpointAt > Time.time) hideCheckpointAt += Time.deltaTime;
            checkpointLabel.gameObject.SetActive(!priorityAlert && !(core != null && core.FinalBoss != null && core.FinalBoss.IsActive) && Time.time < hideCheckpointAt);
            if (parry != null && parryLabel != null)
                parryLabel.text = parry.Remaining > 0 ? $"PARRY [RMB] {parry.Remaining:0.0}s" : "PARRY [RMB] READY";
            if (core != null) defeatLabel.text = core.StatusLine;
            if (resonance != null && resonanceLabel != null)
                resonanceLabel.text = resonance.Charge > 0 ? $"BREAK {Mathf.RoundToInt(resonance.Charge * 100)}%" : resonance.Remaining > 0 ? $"BREAK {resonance.Remaining:0.0}s" : "BREAK [HOLD E] READY";
            if (boss != null && bossPanel != null)
            {
                bossPanel.SetActive(boss.IsActive && !boss.IsDefeated);
                bossLabel.text = $"RAILWARDEN  {boss.CurrentHealth}/18\n{boss.Status}";
                defeatLabel.text = boss.IsDefeated ? "RAILWARDEN DISABLED" : "OBJECTIVE: DISABLE RAILWARDEN";
            }
            if (core != null && core.FinalBoss != null && bossPanel != null)
            {
                var finalBoss = core.FinalBoss;
                bossPanel.SetActive(finalBoss.IsActive && !finalBoss.IsDefeated);
                bossLabel.text = $"VEILHEART SOVEREIGN - PHASE {finalBoss.Phase}  {finalBoss.CurrentHealth}/12\n{finalBoss.Status}";
            }
            if (tutorialLabel != null && (Time.time >= hideHintAt || (core != null && core.FinalBoss != null && core.FinalBoss.IsActive)))
                tutorialLabel.transform.parent.gameObject.SetActive(false);
            if (lastHealth != player.CurrentHealth)
            {
                lastHealth = player.CurrentHealth;
                healthLabel.text = $"HEALTH  {lastHealth}/{player.MaximumHealth}";
            }

            if (lastCells != game.CellCount)
            {
                lastCells = game.CellCount;
                cellLabel.text = $"ENERGY CELLS  {lastCells}/{game.CellTotal}";
            }

            if (boss == null && core == null && defeatLabel != null && lastDefeats != game.EnemyDefeats)
            {
                lastDefeats = game.EnemyDefeats;
                defeatLabel.text = $"ENEMIES  {lastDefeats}/{game.RequiredDefeats}";
            }

            float remaining = combat.PhaseRemaining;
            string phase = remaining > 0f ? $"PHASE [SHIFT] {remaining:0.0}s" : "PHASE [SHIFT] READY";
            if (lastPhaseText != phase)
            {
                lastPhaseText = phase;
                phaseLabel.text = phase;
            }
            if (checkpointLabel.gameObject.activeSelf && Time.time >= hideCheckpointAt)
                checkpointLabel.gameObject.SetActive(false);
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
                if (parry != null && parry.isActiveAndEnabled) resultLabel.text += $"   /   PERFECT PARRIES {parry.PerfectReflections}";
            }
        }

        public void ShowSection(string section, string instruction)
        {
            if (compactHud != null) { compactHud.ShowSection(section, instruction); return; }
            sectionLabel.text = section;
            instructionLabel.text = instruction;
        }

        public void WarnIncoming(bool left) => compactHud?.WarnIncoming(left);
        public void PickupNotice(string text) { if (compactHud != null) compactHud.Notify(text); else ShowHint(text); }
        public void ShowTarget(EnemyHealth enemy, bool blocked) => compactHud?.ShowTarget(enemy,blocked);
        public void ShowCheckpoint(int number = 0)
        {
            if (compactHud != null) { compactHud.ShowCheckpoint(number); return; }
            checkpointLabel.text = number > 0 ? $"CHECKPOINT {number}  SAVED" : "CHECKPOINT SAVED";
            checkpointLabel.gameObject.SetActive(!priorityAlert);
            hideCheckpointAt = Time.time + 2.2f;
        }

        public void SetPriorityAlert(bool active)
        {
            if (compactHud != null) { compactHud.SetPriority(active); return; }
            priorityAlert = active;
            checkpointLabel.gameObject.SetActive(!active && Time.time < hideCheckpointAt);
        }

        public void ShowHint(string message)
        {
            if (compactHud != null) { compactHud.ShowHint(message); return; }
            if (tutorialLabel == null) return;
            tutorialLabel.text = message;
            tutorialLabel.transform.parent.gameObject.SetActive(true);
            hideHintAt = Time.time + 5f;
        }

        public void ShowCriticalAlert(string title, string message, float duration = 4f)
        {
            if (compactHud != null) { compactHud.ShowCriticalAlert(title, message, duration); return; }
            ShowHint(title + "\n" + message);
        }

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
