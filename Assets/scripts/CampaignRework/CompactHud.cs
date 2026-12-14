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
        private string activeHint, queuedHint, checkpoint, lastNotice, formattedNotice;
        private float hintRemaining, checkpointRemaining;
        private bool priority;
        private string criticalAlert;
        private float criticalRemaining;
        private int lastPhase, lastAbilityMask = -1, lastBossHp = -1;
        private int changedHeart = -1;
        private float heartFeedbackUntil, bossHitUntil;
        private bool healed;
        private readonly int[] lastReadout = { -1, -1, -1, -1 };
        private float currentScale = 1f;
        private float lastWidth = -1f, lastHeight = -1f;
        private static readonly Color Cyan = new Color(.22f, .92f, 1f);
        private SuitHealthDisplay suitHealth;

        public void ShowSection(string title, string instruction)
        {
            PurgeControl.Hear(title);
            bool changed = currentSection != title;
            if (changed)
            {
                // A delayed tutorial from the previous sector no longer applies here.
                activeHint = queuedHint = null;
                hintRemaining = 0;
            }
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
            PurgeControl.Hear(title + " " + message);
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
                leftUntil = rightUntil = toastUntil = targetUntil = 0;
                activeHint = queuedHint = checkpoint = null;
                hintRemaining = checkpointRemaining = 0f;
                criticalAlert = null; criticalRemaining = 0f;
                notificationCard.gameObject.SetActive(false);
                if (railWarningCard != null) railWarningCard.gameObject.SetActive(false);
                lastPhase = 0;
                changedHeart = -1;
                shownHealth = -1;
                bossHitUntil = 0f;
            }
        }

        private Text leftWarning, rightWarning;
        private float leftUntil, rightUntil;
        public void WarnIncoming(bool left)
        {
            if (leftWarning == null)
            {
                leftWarning = Chip("Left warning",vitalsCard.parent,88);
                rightWarning = Chip("Right warning",vitalsCard.parent,88);
                leftWarning.text = "<< SHOT";
                rightWarning.text = "SHOT >>";
                leftWarning.color = rightWarning.color = new Color(1f,.74f,.32f);
                var l = (RectTransform)leftWarning.transform.parent;
                var r = (RectTransform)rightWarning.transform.parent;
                l.anchorMax = l.anchorMin = new Vector2(0,.5f);
                r.anchorMax = r.anchorMin = new Vector2(1,.5f);
                l.anchoredPosition = Vector2.right * 50;
                r.anchoredPosition = Vector2.left * 50;
                l.gameObject.SetActive(false);
                r.gameObject.SetActive(false);
            }
            if (left) leftUntil = Time.time + .65f;
            else rightUntil = Time.time + .65f;
        }
        private float toastUntil;
        private float lastPerfect;
        private int shownHealth = -1, shownMax = -1, shownCells = -1, shownTotal = -1;
        private Text toast, target;
        private float targetUntil;
        private EnemyHealth targetEnemy;
        private Camera view;
        private readonly float[] previousCooldown = new float[4], readyUntil = new float[4];
        private bool largeHud;
        private Text Chip(string title, Transform parent, int width)
        {
            var panel = new GameObject(title, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(parent,false);
            panel.raycastTarget = false;
            panel.sprite = HudSkin.Panel;
            panel.type = Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = 2.4f;
            panel.rectTransform.sizeDelta = new Vector2(width,26);
            var t = new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(panel.transform,false);
            t.rectTransform.sizeDelta = new Vector2(width-8,26);
            t.font = objective.font; t.fontSize = 13; t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.color = Cyan;
            return t;
        }
        public void Notify(string message)
        {
            if (toast == null)
            {
                toast = Chip("Suit feedback", vitalsCard,228);
                var rect = (RectTransform)toast.transform.parent;
                rect.anchorMin = rect.anchorMax = new Vector2(0,0);
                rect.anchoredPosition = new Vector2(115,-17);
            }
            toast.text = message;
            toastUntil = Time.time + 1.7f;
        }
        public void ShowTarget(EnemyHealth enemy, bool blocked)
        {
            if (enemy.IsMajorBoss || enemy.IsDefeated) return;
            if (!blocked)
            {
                if (targetEnemy == enemy) targetUntil = 0;
                return;
            }
            targetEnemy = enemy;
            if (target == null) target = Chip("Target",vitalsCard.parent,96);
            target.text = "ARMORED";
            target.color = new Color(1,.75f,.26f);
            targetUntil = Time.time + 1.05f;
        }
        private void TrackFeedback()
        {
            if (toast != null) toast.transform.parent.gameObject.SetActive(Time.time < toastUntil && !player.IsDead);
            if (leftWarning != null)
            {
                leftWarning.transform.parent.gameObject.SetActive(Time.time < leftUntil && !player.IsDead);
                rightWarning.transform.parent.gameObject.SetActive(Time.time < rightUntil && !player.IsDead);
            }
            if (target == null) return;
            var rect = (RectTransform)target.transform.parent;
            if (view == null) view = Camera.main;
            bool show = view != null && targetEnemy != null && !targetEnemy.IsDefeated &&
                Time.time < targetUntil && !player.IsDead;
            if (show)
            {
                var point = view.WorldToViewportPoint(targetEnemy.HudAnchor);
                show = point.x > .04f && point.x < .96f && point.y > .05f && point.y < .74f;
                rect.anchorMin = rect.anchorMax = new Vector2(point.x,point.y);
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one * currentScale;
            }
            rect.gameObject.SetActive(show);
        }
        public void Refresh()
        {
            if (game == null || player == null || combat == null) return;
            Layout();
            TrackFeedback();
            var hpTint = player.CurrentHealth <= Mathf.Max(1, player.MaximumHealth/4) ? new Color(1,.44f,.26f) : Cyan;
            healthCount.color = hpTint;
            if (shownHealth != player.CurrentHealth || shownMax != player.MaximumHealth)
            {
                if (shownHealth > 0 && shownMax == player.MaximumHealth && !player.IsDead)
                {
                    healed = player.CurrentHealth > shownHealth;
                    changedHeart = healed ? shownHealth : player.CurrentHealth;
                    heartFeedbackUntil = Time.time + .42f;
                }
                shownHealth = player.CurrentHealth;
                shownMax = player.MaximumHealth;
                healthCount.text = shownHealth + " / " + shownMax;
            }
            if (shownCells != game.CellCount || shownTotal != game.CellTotal)
            {
                shownCells = game.CellCount;
                shownTotal = game.CellTotal;
                cellCount.text = shownCells.ToString("00") + " / " + shownTotal.ToString("00");
            }
            for (int i = 0; i < healthSegments.Length; i++)
            {
                healthSegments[i].gameObject.SetActive(i < player.MaximumHealth);
                Color tint = i < player.CurrentHealth ? hpTint : Color.clear;
                if (i == changedHeart && Time.time < heartFeedbackUntil && !PlayOptions.QuietMotion)
                    tint = Color.Lerp(tint, healed ? new Color(.5f, 1f, .52f) : new Color(1f,.38f,.18f),
                        Mathf.Clamp01((heartFeedbackUntil - Time.time) / .32f));
                healthSegments[i].color = tint;
            }
            section.text = currentSection;
            objective.text = ObjectiveText();
            objective.color = core != null && core.InEvacuation && core.Remaining <= 20f
                ? new Color(1f, .68f, .31f) : new Color(.88f, .95f, 1f);
            bool pad = HudSkin.UsingGamepad;
            if (keyLabels != null && pad != shownPad) ApplyInputHints(pad);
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
            if (parryUnlocked && parry.PerfectUntil > Time.time)
            {
                if (lastPerfect != parry.PerfectUntil)
                {
                    lastPerfect = parry.PerfectUntil;
                    Notify("PERFECT PARRY   /   PHASE -0.6s");
                }
                abilityFills[0].color = new Color(1f, .8f, .24f);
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
            if (bossVisible && !priority)
            {
                criticalAlert = null;
                criticalRemaining = 0;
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

        private void OnDestroy() => suitHealth?.Release();

        private void Awake()
        {
            if (healthSegments != null && healthSegments.Length > 0)
            {
                // Reinforced Plating adds health cells; the suit display spaces them evenly.
                int extra = SuitUpgrades.Level(SuitUpgrades.Kind.Armor);
                if (extra > 0)
                {
                    var grown = new Image[healthSegments.Length + extra];
                    healthSegments.CopyTo(grown, 0);
                    var template = healthSegments[healthSegments.Length - 1];
                    for (int i = healthSegments.Length; i < grown.Length; i++)
                    {
                        grown[i] = Instantiate(template, template.transform.parent);
                        grown[i].name = "Health segment " + (i + 1);
                    }
                    healthSegments = grown;
                }
                suitHealth = new SuitHealthDisplay(vitalsCard, healthSegments);
                healthCount.alignment = TextAnchor.MiddleRight;
                healthCount.rectTransform.anchoredPosition = new Vector2(1f, 17f);
                var heading = vitalsCard.Find("Health heading");
                if (heading != null) ((RectTransform)heading).anchoredPosition = new Vector2(-94f,17f); // clear of the frame border
            }
            // A darker inset keeps white type legible over both the sky and the vault.
            foreach (var card in new[] { vitalsCard, abilityCard, objectiveCard, notificationCard, bossCard, railWarningCard })
            {
                if (card == null) continue;
                var backing = card.Find("Smoked glass backing");
                if (backing != null && backing.TryGetComponent<Image>(out var panel))
                    panel.color = new Color(.015f, .035f, .055f, .87f);
            }
            foreach (var slot in abilitySlots)
            {
                foreach (var text in slot.GetComponentsInChildren<Text>(true))
                {
                    if (text.name == "Ability name") text.fontSize = 10;
                    if (text.name == "Key") text.fontSize = 11;
                    if (text.name == "Cooldown value")
                    {
                        text.fontSize = 12;
                        var outline = text.gameObject.AddComponent<Outline>();
                        outline.effectColor = new Color(0f,.035f,.06f,.95f);
                        outline.effectDistance = new Vector2(1f,-1f);
                    }
                }
            }
            if (bossStatus != null) bossStatus.fontSize = 13;
            Restyle();
        }

        // ---- Visual skin -------------------------------------------------------
        // Glass panels replace the riveted metal frames; ability names match the
        // game's own terms; key hints follow the device the player is using.
        private static readonly string[] PadKeys = { "RT", "LB", "HOLD Y", "RB" };
        private string[] keyboardKeys;
        private Text[] keyLabels;
        private Text pauseLabel;
        private bool shownPad;

        private void Restyle()
        {
            foreach (var card in new[] { vitalsCard, abilityCard, objectiveCard, notificationCard, bossCard, railWarningCard })
                if (card != null) HudSkin.Style(card.GetComponent<Image>());
            foreach (var text in GetComponentsInChildren<Text>(true)) HudSkin.Shade(text);
            if (section != null) { section.color = Cyan; section.fontStyle = FontStyle.Bold; }
            if (objective != null) objective.fontStyle = FontStyle.Bold;

            keyLabels = new Text[abilitySlots.Length];
            keyboardKeys = new string[abilitySlots.Length];
            for (int i = 0; i < abilitySlots.Length; i++)
                foreach (var text in abilitySlots[i].GetComponentsInChildren<Text>(true))
                {
                    if (text.name == "Key") { keyLabels[i] = text; keyboardKeys[i] = text.text; text.color = new Color(.62f, .74f, .82f); }
                    if (text.name == "Ability name") { if (text.text == "DASH") text.text = "PHASE"; text.color = Cyan; }
                }

            // The music and pause chips become quiet text buttons.
            foreach (var chipName in new[] { "Music only mute", "Pause" })
            {
                var chip = objectiveCard.Find(chipName);
                if (chip == null) continue;
                if (chip.TryGetComponent<Image>(out var plate)) plate.color = new Color(.3f, .9f, 1f, .08f);
                var label = chip.GetComponentInChildren<Text>(true);
                if (label != null) { label.fontSize = 9; if (chipName == "Pause") pauseLabel = label; }
            }
            ApplyInputHints(false);
        }

        private void ApplyInputHints(bool pad)
        {
            shownPad = pad;
            for (int i = 0; i < keyLabels.Length; i++)
                if (keyLabels[i] != null) keyLabels[i].text = pad && i < PadKeys.Length ? PadKeys[i] : keyboardKeys[i];
            if (pauseLabel != null) pauseLabel.text = pad ? "II START" : "II ESC";
        }

        private bool builtTrack;
        private void BuildHealthTrack(int maximum)
        {
            // The default rounded UI sprite has transparent margins. Fill the full
            // track instead and mark one division per damage point.
            builtTrack = true;
            bossFill.sprite = null;
            bossFill.type = Image.Type.Simple;
            var fill = bossFill.rectTransform;
            for (int i = 1; i < maximum; i++)
            {
                var tick = new GameObject("Health division", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                tick.raycastTarget = false;
                tick.color = new Color(.03f,.09f,.13f, .87f);
                var rect = tick.rectTransform;
                rect.SetParent(bossCard, false);
                rect.anchoredPosition = fill.anchoredPosition + Vector2.right * (fill.rect.width * ((float)i / maximum - .5f));
                rect.sizeDelta = new Vector2(2f, fill.rect.height);
            }
            fill.pivot = new Vector2(0f,.5f);
            fill.anchoredPosition -= Vector2.right * (fill.rect.width * .5f);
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
            if (previousCooldown[index] > 0 && remaining <= 0 && !PlayOptions.QuietMotion)
                readyUntil[index] = Time.time + .18f;
            previousCooldown[index] = remaining;
            abilitySlots[index].localScale = Vector3.one * (1f + .08f * Mathf.Clamp01((readyUntil[index] - Time.time) / .18f));
            float total = index < abilityCooldowns.Length ? Mathf.Max(.01f, abilityCooldowns[index]) : 1f;
            bool guarding = index == 3 && shield.IsActive;
            abilityFills[index].fillAmount = guarding ? 1f : charging ? charge : 1f - Mathf.Clamp01(remaining / total);
            abilityFills[index].color = guarding ? Cyan : charging ? new Color(.76f, .70f, 1f) : Color.white;
            // Never round a live cooldown to "ready" or a partial charge to 100%.
            int value = guarding ? -2 : charging ? 1000 + Mathf.FloorToInt(Mathf.Clamp01(charge) * 100f)
                : Mathf.CeilToInt(remaining * 10f);
            if (lastReadout[index] == value) return;
            lastReadout[index] = value;
            abilityStates[index].text = guarding ? "ON" : charging ? (value - 1000) + "%"
                : value > 0 ? (value * .1f).ToString("0.0") : "";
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
            if (lastPhase != phase || hp != lastBossHp)
            {
                if (lastPhase == phase && hp < lastBossHp) bossHitUntil = Time.time + .2f;
                bossName.text = (isFinal ? "VEILHEART SOVEREIGN" : "RAILWARDEN") + "   " + hp + " / " + maximum;
                lastBossHp = hp;
            }
            if (isFinal) bossStatus.text = final.Status;
            float target = Mathf.Clamp01((float)hp / Mathf.Max(1, maximum));
            if (!builtTrack) BuildHealthTrack(maximum);
            bossFill.fillAmount = lastPhase != phase || PlayOptions.QuietMotion ? target
                : Mathf.MoveTowards(bossFill.fillAmount, target, Time.unscaledDeltaTime * 2.8f);
            bossFill.rectTransform.localScale = new Vector3(bossFill.fillAmount, 1, 1);
            bossFill.color = isFinal && phase == 2 ? new Color(.80f, .38f, 1f) : Cyan;
            if (!PlayOptions.QuietMotion && bossHitUntil > Time.time)
                bossFill.color = Color.Lerp(bossFill.color, Color.white, (bossHitUntil - Time.time) / .2f);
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
            // Long messages (data logs) get a taller card instead of being clipped.
            int lines = 0;
            foreach (var part in message.Split('\n')) lines += Mathf.Max(1, Mathf.CeilToInt(part.Length / 80f));
            float labelHeight = lines > 2 ? 70f : 46f;
            if (!Mathf.Approximately(notificationLabel.rectTransform.sizeDelta.y, labelHeight))
            {
                notificationLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                notificationLabel.rectTransform.sizeDelta = new Vector2(notificationLabel.rectTransform.sizeDelta.x, labelHeight);
                notificationCard.sizeDelta = new Vector2(notificationCard.sizeDelta.x, labelHeight + 22f);
            }
            int split = message.IndexOf('\n');
            if (notificationLabel.supportRichText && split > 0 && split < 46)
            {
                if (lastNotice != message)
                {
                    lastNotice = message;
                    formattedNotice = "<b>" + message.Substring(0, split) + "</b>" + message.Substring(split);
                }
                message = formattedNotice;
            }
            notificationLabel.text = message;
            notificationLabel.resizeTextMaxSize = priority || critical ? 18 : largeHud ? 17 : 15;
            notificationLabel.resizeTextMinSize = priority || critical ? 14 : 11;
            notificationLabel.fontStyle = priority || critical ? FontStyle.Bold : FontStyle.Normal;
            notificationFrame.color = priority ? new Color(1f, .46f, .49f) : critical ? new Color(1f, .78f, .3f) : Color.white;
            notificationLabel.color = priority ? new Color(1f, .82f, .82f) : critical ? new Color(1f, .93f, .72f) : new Color(.87f, .95f, 1f);
        }

        private void Layout()
        {
            float width = canvas.rect.width, height = canvas.rect.height;
            if (largeHud == PlayOptions.Large && Mathf.Abs(width - lastWidth) < .1f && Mathf.Abs(height - lastHeight) < .1f) return;
            lastWidth = width; lastHeight = height;
            largeHud = PlayOptions.Large;
            currentScale = Mathf.Clamp(Mathf.Min(largeHud ? 1.10f : 1f, width / (largeHud ? 1150f : 1280f), height / 560f), .05f, 1.10f);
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
                    bossFill.rectTransform.anchoredPosition = new Vector2(builtTrack ? -bossFill.rectTransform.rect.width * .5f : 0f, -10);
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

