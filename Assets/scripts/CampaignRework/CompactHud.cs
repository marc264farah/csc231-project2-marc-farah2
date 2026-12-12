using UnityEngine;
using UnityEngine.UI;

namespace NeonVeil
{
    // Presentation only: ability availability, input and encounter rules remain on their owners.
    public sealed class CompactHud : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private Subject09Combat combat;
        [SerializeField] private EnergyParry parry;
        [SerializeField] private ResonanceBreak resonance;
        [SerializeField] private PlayerShield shield;
        [SerializeField] private RailwardenBoss railBoss;
        [SerializeField] private CoreEscape core;
        [SerializeField] private EnemyHealth railHealth, finalHealth;
        [SerializeField] private RectTransform canvas;
        [SerializeField] private RectTransform vitalsCard, abilityCard, objectiveCard;
        [SerializeField] private Text healthCount, cellCount, section, objective, musicState;
        [SerializeField] private Image[] healthSegments;
        [SerializeField] private RectTransform[] abilitySlots;
        [SerializeField] private Image[] abilityFills;
        [SerializeField] private Text[] abilityStates;
        [SerializeField] private float[] abilityCooldowns;
        [SerializeField] private RectTransform notificationCard, bossCard;
        [SerializeField] private Text notificationLabel, bossName, bossStatus;
        [SerializeField] private Image notificationFrame, bossFill;
        [SerializeField] private Text[] phaseMarkers;
        [SerializeField] private RectTransform railWarningCard;
        [SerializeField] private Text railWarningTitle, railWarningDetail;
        [SerializeField] private Image railWarningFrame;

        private string currentSection = "SUBJECT 09";
        private string activeHint, queuedHint, checkpoint;
        private float hintRemaining, checkpointRemaining;
        private bool priority;
        private string criticalAlert;
        private float criticalRemaining;
        private int lastPhase, lastAbilityMask = -1;
        private float currentScale = 1f;
        private float lastWidth = -1f, lastHeight = -1f;
        private static readonly Color Cyan = new Color(.22f, .92f, 1f);
        private static readonly Color Muted = new Color(.22f, .30f, .35f);

        public void ShowSection(string title, string instruction)
        {
            bool changed = currentSection != title;
            currentSection = title;
            if (changed && !priority && game != null && game.CanPlay && !string.IsNullOrEmpty(instruction))
                ShowHint(instruction);
        }

        public void ShowHint(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (priority || criticalRemaining > 0f || checkpointRemaining > 0f) queuedHint = message;
            else { activeHint = message; queuedHint = null; hintRemaining = 5f; }
        }

        public void ShowCheckpoint(int number)
        {
            checkpoint = number > 0 ? "CHECKPOINT " + number + " SAVED" : "CHECKPOINT SAVED";
            checkpointRemaining = 2.2f;
            DeferHint();
        }

        public void SetPriority(bool value)
        {
            if (priority == value) return;
            priority = value;
            if (value) DeferHint();
        }

        public void ShowCriticalAlert(string title, string message, float duration = 4f)
        {
            if (duration <= 0f || string.IsNullOrEmpty(title) && string.IsNullOrEmpty(message)) return;
            criticalAlert = string.IsNullOrEmpty(message) ? title : string.IsNullOrEmpty(title) ? message : title + "\n" + message;
            criticalRemaining = duration;
            DeferHint();
        }

        private void DeferHint()
        {
            if (!string.IsNullOrEmpty(activeHint) && hintRemaining > 0f && string.IsNullOrEmpty(queuedHint))
                queuedHint = activeHint;
            activeHint = null;
            hintRemaining = 0f;
        }

        public void OnScreenChanged(ChapterGame.GameState state)
        {
            // Pausing preserves notification time; a new run clears old signals.
            if (state == ChapterGame.GameState.Title || state == ChapterGame.GameState.Intro ||
                state == ChapterGame.GameState.Loading || state == ChapterGame.GameState.LevelSelect ||
                state == ChapterGame.GameState.Complete || state == ChapterGame.GameState.GameOver)
            {
                priority = false;
                activeHint = queuedHint = checkpoint = null;
                hintRemaining = checkpointRemaining = 0f;
                criticalAlert = null; criticalRemaining = 0f;
                notificationCard.gameObject.SetActive(false);
                if (railWarningCard != null) railWarningCard.gameObject.SetActive(false);
                lastPhase = 0;
            }
        }

        public void Refresh()
        {
            if (game == null || player == null || combat == null) return;
            Layout();
            healthCount.text = player.CurrentHealth + " / " + player.MaximumHealth;
            cellCount.text = game.CellCount.ToString("00") + " / " + game.CellTotal.ToString("00");
            for (int i = 0; i < healthSegments.Length; i++)
            {
                healthSegments[i].gameObject.SetActive(i < player.MaximumHealth);
                healthSegments[i].color = i < player.CurrentHealth
                    ? Cyan : Muted;
            }
            section.text = currentSection;
            objective.text = ObjectiveText();
            bool musicMuted = NeonAudio.Instance != null && NeonAudio.Instance.Muted;
            musicState.text = musicMuted ? "MUSIC OFF" : "MUSIC ON";
            musicState.color = musicMuted ? new Color(.58f, .65f, .70f) : Cyan;
            bool parryUnlocked = parry != null && parry.isActiveAndEnabled;
            bool resonanceUnlocked = resonance != null && resonance.isActiveAndEnabled;
            bool shieldUnlocked = shield != null && shield.isActiveAndEnabled;
            UpdateAbilityLayout(1 | (parryUnlocked ? 2 : 0) | (resonanceUnlocked ? 4 : 0) | (shieldUnlocked ? 8 : 0));
            UpdateAbility(0, combat.PhaseRemaining, 0f, false, true);
            UpdateAbility(1, parryUnlocked ? parry.Remaining : 0f, 0f, false, parryUnlocked);
            UpdateAbility(2, resonanceUnlocked ? resonance.Remaining : 0f,
                resonanceUnlocked ? resonance.Charge : 0f,
                resonanceUnlocked && resonance.IsCharging, resonanceUnlocked);
            UpdateAbility(3, shieldUnlocked ? shield.Remaining : 0f, 0f, false, shieldUnlocked);
            if (shieldUnlocked && shield.IsActive && abilityFills.Length > 3 && abilityStates.Length > 3)
            {
                abilityFills[3].fillAmount = 1f;
                abilityFills[3].color = Cyan;
                abilityStates[3].text = "ON";
            }
            if (player.IsDead)
            {
                bossCard.gameObject.SetActive(false);
                if (railWarningCard != null) railWarningCard.gameObject.SetActive(false);
                notificationCard.gameObject.SetActive(false);
                return;
            }
            bool bossVisible = UpdateBoss();
            bool railWarningVisible = UpdateRailWarning();
            if (bossVisible && railBoss != null && !priority && criticalRemaining <= 0f)
            {
                notificationCard.gameObject.SetActive(false);
                activeHint = queuedHint = checkpoint = null;
                hintRemaining = checkpointRemaining = 0;
                return;
            }
            notificationCard.anchoredPosition = new Vector2(0, -(railWarningVisible ? 226f : bossVisible ? 184f : 104f) * currentScale);
            UpdateNotification();
        }

        private string ObjectiveText()
        {
            if (core != null)
            {
                if (core.CanExtract) return "Reach the evacuation gate";
                if (core.FinalBoss != null && core.FinalBoss.IsDefeated && !core.FinalBoss.DefeatSequenceComplete)
                    return "Portals collapsing - hold position";
                if (core.FinalBoss != null && core.FinalBoss.ArenaReached) return "Defeat the Sovereign";
                if (core.CanSeal && !core.IsSealed) return "Press E at the core console";
                return core.StatusLine;
            }
            if (railBoss != null)
            {
                if (railBoss.IsActive)
                    return railBoss.WarningStage != RailwardenBoss.SweepWarningStage.None || railBoss.IsSweepActive
                        ? "Rail sweep" : railBoss.Status;
                if (game.EnemyDefeats >= game.RequiredDefeats)
                    return railBoss.IsDefeated ? "Reach the transit gate" : "Disable the Railwarden";
                return "Hostiles " + Mathf.Min(game.EnemyDefeats, game.RequiredDefeats) + "/" + game.RequiredDefeats +
                    (railBoss.IsDefeated ? " | Railwarden down" : " | Disable Railwarden");
            }
            return game.EnemyDefeats >= game.RequiredDefeats ? "Reach the extraction beacon"
                : "Defeat hostiles  " + game.EnemyDefeats + " / " + game.RequiredDefeats;
        }

        private void UpdateAbilityLayout(int mask)
        {
            if (mask == lastAbilityMask) return;
            lastAbilityMask = mask;
            int count = 0;
            for (int i = 0; i < abilitySlots.Length; i++) if ((mask & (1 << i)) != 0) count++;
            abilityCard.sizeDelta = new Vector2(count * 74f + 24f, 76f);
            int slot = 0;
            for (int i = 0; i < abilitySlots.Length; i++)
            {
                bool unlocked = (mask & (1 << i)) != 0;
                abilitySlots[i].gameObject.SetActive(unlocked);
                if (unlocked) abilitySlots[i].anchoredPosition = new Vector2((slot++ - (count - 1) * .5f) * 74f, 0);
            }
        }

        private void UpdateAbility(int index, float remaining, float charge, bool charging, bool unlocked)
        {
            if (!unlocked || index >= abilityFills.Length || index >= abilityStates.Length) return;
            float total = index < abilityCooldowns.Length ? Mathf.Max(.01f, abilityCooldowns[index]) : 1f;
            abilityFills[index].fillAmount = charging ? charge : 1f - Mathf.Clamp01(remaining / total);
            abilityFills[index].color = charging ? new Color(.76f, .70f, 1f) : Color.white;
            abilityStates[index].text = charging ? Mathf.RoundToInt(charge * 100f) + "%"
                : remaining > .05f ? remaining.ToString("0.0") : "";
        }

        private bool UpdateBoss()
        {
            var final = core != null ? core.FinalBoss : null;
            bool isFinal = final != null;
            bool active = isFinal ? final.IsActive && !final.IsDefeated
                : railBoss != null && railBoss.IsActive && !railBoss.IsDefeated;
            bossCard.gameObject.SetActive(active);
            if (!active) { lastPhase = 0; return false; }
            int hp = isFinal ? final.CurrentHealth : railBoss.CurrentHealth;
            EnemyHealth health = isFinal ? finalHealth : railHealth;
            int maximum = health != null ? health.MaximumHealth : Mathf.Max(1, hp);
            int phase = isFinal ? final.Phase : 1;
            bossName.text = (isFinal ? "VEILHEART SOVEREIGN" : "RAILWARDEN") + "   " + hp + " / " + maximum;
            bossStatus.text = isFinal ? final.Status : railBoss.Status;
            float target = Mathf.Clamp01((float)hp / Mathf.Max(1, maximum));
            bossFill.fillAmount = lastPhase != phase ? target
                : Mathf.MoveTowards(bossFill.fillAmount, target, Time.unscaledDeltaTime * 2.8f);
            bossFill.color = isFinal && phase == 2 ? new Color(.80f, .38f, 1f) : Cyan;
            lastPhase = phase;
            for (int i = 0; i < phaseMarkers.Length; i++)
            {
                phaseMarkers[i].gameObject.SetActive(isFinal);
                phaseMarkers[i].color = phase == i + 1 ? bossFill.color : new Color(.40f, .46f, .52f);
            }
            return true;
        }

        private bool UpdateRailWarning()
        {
            if (railWarningCard == null) return false;
            bool visible = railBoss != null && railBoss.IsActive && !railBoss.IsDefeated &&
                (railBoss.WarningStage != RailwardenBoss.SweepWarningStage.None || railBoss.IsSweepActive);
            railWarningCard.gameObject.SetActive(visible);
            if (!visible) return false;
            bool jump = railBoss.WarningStage == RailwardenBoss.SweepWarningStage.Jump;
            railWarningTitle.text = railBoss.IsSweepActive ? "STAY ABOVE THE BEAM" : jump ? "JUMP NOW" :
                railBoss.WarningStage == RailwardenBoss.SweepWarningStage.BlueOne ? "GET READY 1 / 2" : "GET READY 2 / 2";
            railWarningDetail.gameObject.SetActive(false);
            railWarningTitle.fontSize = jump ? 24 : 20;
            Color color = railBoss.IsSweepActive ? new Color(1f, .45f, .45f) : jump ? new Color(1f, .78f, .28f) : Cyan;
            railWarningFrame.color = color; railWarningTitle.color = color;
            return true;
        }

        private void UpdateNotification()
        {
            string message = null;
            bool critical = criticalRemaining > 0f;
            if (priority) message = "PURGE PROTOCOL  /  CONTAINMENT FAILED\nMimics released. Keep moving.";
            else if (critical)
            {
                message = criticalAlert;
                criticalRemaining = Mathf.Max(0f, criticalRemaining - Time.deltaTime);
            }
            else if (checkpointRemaining > 0f)
            {
                message = checkpoint;
                checkpointRemaining = Mathf.Max(0f, checkpointRemaining - Time.deltaTime);
            }
            else
            {
                if (hintRemaining <= 0f && !string.IsNullOrEmpty(queuedHint))
                {
                    activeHint = queuedHint; queuedHint = null; hintRemaining = 5f;
                }
                if (hintRemaining > 0f)
                {
                    message = activeHint;
                    hintRemaining = Mathf.Max(0f, hintRemaining - Time.deltaTime);
                }
            }
            notificationCard.gameObject.SetActive(!string.IsNullOrEmpty(message));
            if (string.IsNullOrEmpty(message)) return;
            notificationLabel.text = message;
            notificationLabel.resizeTextMaxSize = priority || critical ? 18 : 14;
            notificationLabel.resizeTextMinSize = priority || critical ? 14 : 11;
            notificationLabel.fontStyle = priority || critical ? FontStyle.Bold : FontStyle.Normal;
            notificationFrame.color = priority ? new Color(1f, .46f, .49f) : critical ? new Color(1f, .78f, .3f) : Color.white;
            notificationLabel.color = priority ? new Color(1f, .82f, .82f) : critical ? new Color(1f, .93f, .72f) : new Color(.87f, .95f, 1f);
        }

        private void Layout()
        {
            float width = canvas.rect.width, height = canvas.rect.height;
            if (Mathf.Abs(width - lastWidth) < .1f && Mathf.Abs(height - lastHeight) < .1f) return;
            lastWidth = width; lastHeight = height;
            currentScale = Mathf.Clamp(Mathf.Min(1f, width / 1280f, height / 560f), .05f, 1f);
            vitalsCard.localScale = abilityCard.localScale = objectiveCard.localScale =
                bossCard.localScale = notificationCard.localScale = Vector3.one * currentScale;
            if (railWarningCard != null)
            {
                railWarningCard.localScale = Vector3.one * currentScale;
                railWarningCard.anchoredPosition = new Vector2(0f, -166f) * currentScale;
                railWarningCard.sizeDelta = new Vector2(340, 50);
                railWarningTitle.rectTransform.anchoredPosition = Vector2.zero;
                railWarningTitle.rectTransform.sizeDelta = new Vector2(312, 34);
                if (railBoss != null)
                {
                    bossCard.sizeDelta = new Vector2(580, 54);
                    bossName.rectTransform.anchoredPosition = new Vector2(0, 9);
                    bossName.alignment = TextAnchor.MiddleCenter;
                    bossStatus.gameObject.SetActive(false);
                    bossFill.rectTransform.anchoredPosition = new Vector2(0, -10);
                    ((RectTransform)bossCard.Find("Health track")).anchoredPosition = new Vector2(0, -10);
                }
            }
            vitalsCard.anchoredPosition = new Vector2(18f, -16f) * currentScale;
            abilityCard.anchoredPosition = new Vector2(0f, -16f) * currentScale;
            objectiveCard.anchoredPosition = new Vector2(-18f, -16f) * currentScale;
            bossCard.anchoredPosition = new Vector2(0f, -104f) * currentScale;
        }
    }
}

