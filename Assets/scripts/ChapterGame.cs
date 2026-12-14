using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NeonVeil
{
    public partial class ChapterGame : MonoBehaviour
    {
        public enum GameState { Title, Intro, Playing, Paused, Dying, GameOver, Complete, Loading, LevelSelect, Cinematic }

        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private FollowCamera2D cameraFollow;
        [SerializeField] private ChapterUI ui;
        [SerializeField] private Transform startPoint;
        [SerializeField, Min(0)] private int requiredDefeats = 7;
        [SerializeField] private RailwardenBoss requiredBoss;
        [SerializeField] private CoreEscape requiredCore;
        [SerializeField] private string initialSectionName = "01  AWAKENING";
        [SerializeField] private string initialInstruction = "A / D or arrows - Space jump - Left click attack";

        private CampaignFlow campaignFlow;
        private readonly HashSet<EnemyHealth> countedEnemies = new HashSet<EnemyHealth>();
        private InputAction pauseAction;
        private ChapterEnemy[] enemies;
        private SecurityLaser[] lasers;
        private Vector2 checkpoint;
        private int currentSection = 1;
        private int checkpointSection = 1;
        private string currentSectionName = "01  AWAKENING";
        private string currentInstruction = "A / D or arrows  •  Space jump  •  Left click attack";
        private string checkpointSectionName = "01  AWAKENING";
        private string checkpointInstruction = "A / D or arrows  •  Space jump  •  Left click attack";
        private float runStartedAt;
        private float pausedAt;
        private float totalPausedTime;
        private float completedTime;
        private string lastBlockedExtractionHint;
        private float repeatBlockedHintAt;
        private bool warnedAboutMissingCells;
        private BladeHitPause hitPause;
        private Coroutine slowMotion;
        private BossIntro bossIntro;
        private InputAction skipJump, skipAttack;
        private float cinematicStartedAt;

        public GameState State { get; private set; }
        public bool CanPlay => State == GameState.Playing;
        public int CellCount { get; private set; }
        public int CellTotal { get; private set; }
        public int EnemyDefeats { get; private set; }
        public int RequiredDefeats => requiredDefeats;
        public bool EvacuationSprint => requiredCore != null && requiredCore.InEvacuation;
        public bool CanExtract => EnemyDefeats >= requiredDefeats && (requiredBoss == null || requiredBoss.IsDefeated) && (requiredCore == null || requiredCore.CanExtract);
        public int CurrentSection => currentSection;
        public int CheckpointNumber { get; private set; }
        public float CompletionTime => completedTime;
        public int LevelIndex => campaignFlow != null ? campaignFlow.LevelIndex : 0;

        private void Awake()
        {
            PlayOptions.Read();
            campaignFlow = GetComponent<CampaignFlow>();
            // Chapter 1 follows the player like the later chapters, but its painted
            // district ends just above the route: keep the frame inside the art,
            // with extra room over the raised cache (x 286-385) and the final tower.
            if (campaignFlow != null && campaignFlow.LevelIndex == 0 && cameraFollow != null)
            {
                cameraFollow.HoldHeightDuringJumps(true);
                cameraFollow.SetCeiling(x => 2.4f
                    + Mathf.SmoothStep(0f, 1.7f, Mathf.Min(Mathf.InverseLerp(286f, 322f, x), Mathf.InverseLerp(385f, 348f, x)))
                    + Mathf.SmoothStep(0f, 2.95f, Mathf.InverseLerp(650f, 686f, x)));
            }
            pauseAction = inputActions.FindAction("Game/Pause", true);
            skipJump = inputActions.FindAction("Player/Jump");
            skipAttack = inputActions.FindAction("Player/Attack");
            checkpoint = startPoint.position;
            currentSectionName = checkpointSectionName = initialSectionName;
            currentInstruction = checkpointInstruction = initialInstruction;
            State = GameState.Title;
            Time.timeScale = 0f;
        }

        private void Start()
        {
            enemies = FindObjectsByType<ChapterEnemy>();
            lasers = FindObjectsByType<SecurityLaser>();
            CellTotal = FindObjectsByType<EnergyCell>().Length;
            if (campaignFlow != null) SuitUpgrades.Apply(player);
            ui.ShowSection(currentSectionName, currentInstruction);
            ui.Show(State);
            if (campaignFlow != null && campaignFlow.LevelIndex == 0)
            {
                gameObject.AddComponent<DistrictDeckTrim>();
                gameObject.AddComponent<DistrictPits>();
            }
            gameObject.AddComponent<NeonAtmosphere>();
            if (!Practice) gameObject.AddComponent<PurgeControl>();
            gameObject.AddComponent<NeonPostFX>();
            HiddenPoster.Place(LevelIndex);
            PrepareRun();
            campaignFlow?.OnChapterReady();
        }

        private void OnEnable()
        {
            pauseAction?.Enable();
        }

        private void OnDisable()
        {
            pauseAction?.Disable();
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (State == GameState.Cinematic)
            {
                // An intro that is no longer running must not leave play frozen.
                if (bossIntro == null || !bossIntro.Running) { SetState(GameState.Playing, 1f); return; }
                // Presses in the first moments are the ones that were already under way
                // when the intro began (an attack, a jump): they do not skip it.
                if (Time.unscaledTime - cinematicStartedAt > .3f &&
                    (pauseAction.WasPressedThisFrame() || (skipJump?.WasPressedThisFrame() ?? false) ||
                     (skipAttack?.WasPressedThisFrame() ?? false))) bossIntro.Skip();
                return;
            }
            if (pauseAction.WasPressedThisFrame())
            {
                if (ui.CloseSettingsOnEscape()) return;
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
            }
        }

        public void StartChapter()
        {
            if (State != GameState.Title) return;
            NeonAudio.Instance?.ResumeMusicAfterInteraction();
            SetState(GameState.Intro, 0f);
        }

        public void BeginLevel()
        {
            if (State != GameState.Intro) return;
            totalPausedTime = 0;
            runStartedAt = Time.unscaledTime;
            SetState(GameState.Playing, 1f);
            StartRun();
        }
        public void Pause()
        {
            if (!CanPlay) return;
            pausedAt = Time.unscaledTime;
            SetState(GameState.Paused, 0f);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            totalPausedTime += Time.unscaledTime - pausedAt;
            SetState(GameState.Playing, 1f);
        }

        public void SetSection(int number, string section, string instruction)
        {
            if (!CanPlay || number == currentSection) return;
            currentSection = number;
            currentSectionName = section;
            currentInstruction = instruction;
            ui.ShowSection(section, instruction);
        }

        public void ActivateCheckpoint(int number, Vector2 position)
        {
            if (!CanPlay || number <= CheckpointNumber) return;
            CheckpointNumber = number;
            checkpoint = position;
            checkpointSection = currentSection;
            checkpointSectionName = currentSectionName;
            checkpointInstruction = currentInstruction;
            ui.ShowCheckpoint(number);
            ScheduleSave();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Scan);
        }

        public bool CollectCell()
        {
            if (!CanPlay) return false;
            CellCount++;
            if (CellCount == CellTotal && !Practice) ui.PickupNotice("ALL CELLS   /   EXTRACT FOR FILE");
            ScheduleSave();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Collect);
            return true;
        }

        public void RecordEnemyDefeat(ChapterEnemy enemy)
        {
            if (enemy != null) RecordEnemyDefeat(enemy.GetComponent<EnemyHealth>());
        }

        // Both the health owner and legacy actor callback use this same identity.
        // The set survives checkpoint retries, just like already-defeated scene actors.
        public void RecordEnemyDefeat(EnemyHealth health)
        {
            if (!CanPlay || health == null || !health.IsDefeated || health.gameObject.scene != gameObject.scene) return;
            if (health.GetComponent<RailwardenBoss>() != null || health.GetComponent<VeilheartBoss>() != null) return;
            var legacy = health.GetComponent<ChapterEnemy>();
            var modern = health.GetComponent<CampaignEnemy>();
            var turret = health.GetComponent<TransitTurret>();
            if (legacy != null && !legacy.CountsForExtraction) return;
            if (modern != null && modern.IsSummoned) return;
            if (turret != null && turret.IsTraining) return;
            if (legacy == null && modern == null && turret == null) return;
            if (!countedEnemies.Add(health)) return;
            EnemyDefeats++;
            ScheduleSave();
            if (EnemyDefeats == requiredDefeats && requiredBoss == null && requiredCore == null)
                ui.ShowHint("TOWER ACCESS GRANTED\nSeven hostiles down. Follow the route to the extraction beacon.");
        }

        public void WarnAboutMissingCells()
        {
            if (!CanPlay || !CanExtract || warnedAboutMissingCells || CellCount >= CellTotal) return;
            warnedAboutMissingCells = true;
            int remaining = CellTotal - CellCount;
            ui.ShowHint(remaining + " optional Energy Cell" + (remaining == 1 ? " remains" : "s remain") + ". You can still extract.");
        }

        public void ShowDeath()
        {
            if (!CanPlay) return;
            Deaths++;
            ScheduleSave();
            SetState(GameState.Dying, 1f);
            StartCoroutine(ShowGameOver());
        }

        private IEnumerator ShowGameOver()
        {
            yield return new WaitForSeconds(0.55f);
            pausedAt = Time.unscaledTime;
            SetState(GameState.GameOver, 0f);
        }

        public void RespawnAtCheckpoint()
        {
            if (State != GameState.GameOver && State != GameState.Paused) return;
            totalPausedTime += Time.unscaledTime - pausedAt;
            ReturnToCheckpoint();
        }

        private void ReturnToCheckpoint()
        {
            foreach (ChapterEnemy enemy in enemies)
                if (enemy != null && !enemy.IsDefeated)
                    enemy.ResetEncounter();
            foreach (CampaignEnemy enemy in FindObjectsByType<CampaignEnemy>())
                if (!enemy.IsSummoned) enemy.ResetEncounter();
            foreach (ChapterHazard hazard in FindObjectsByType<ChapterHazard>()) hazard.ResetCycle();
            foreach (SecurityLaser laser in lasers)
                laser.ResetCycle();

            foreach (TransitProjectile shot in FindObjectsByType<TransitProjectile>()) Destroy(shot.gameObject);
            foreach (TransitTurret turret in FindObjectsByType<TransitTurret>()) turret.ResetEncounter();
            foreach (MovingTransitPlatform platform in FindObjectsByType<MovingTransitPlatform>()) platform.ResetPlatform();
            foreach (var ride in FindObjectsByType<FreightRideEncounter>()) ride.ResetBoarding();
            if (requiredBoss != null) requiredBoss.ResetEncounter();
            if (requiredCore != null) requiredCore.ResetEscape();
            player.Revive(checkpoint);
            cameraFollow.SnapToTarget();
            currentSection = checkpointSection;
            currentSectionName = checkpointSectionName;
            currentInstruction = checkpointInstruction;
            ui.ShowSection(currentSectionName, currentInstruction);
            SetState(GameState.Playing, 1f);
        }

        public bool CompleteChapter()
        {
            if (!CanPlay) return false;
            if (requiredCore != null && !requiredCore.CanExtract)
            {
                ShowBlockedExtractionHint(requiredCore.ExtractionHint);
                return false;
            }
            if (requiredBoss != null && !requiredBoss.IsDefeated)
            {
                ShowBlockedExtractionHint("TRANSIT LOCKED\nDisable the Railwarden to open the gate.");
                return false;
            }
            if (EnemyDefeats < requiredDefeats)
            {
                int remaining = requiredDefeats - EnemyDefeats;
                ShowBlockedExtractionHint($"EXTRACTION LOCKED\nDefeat {remaining} more enem{(remaining == 1 ? "y" : "ies")} to open the gate.");
                return false;
            }
            completedTime = Time.unscaledTime - runStartedAt - totalPausedTime;
            FinishRun();
            if (requiredCore == null || requiredCore.FinalBoss == null || !requiredCore.FinalBoss.VictoryCuePlayed)
                NeonAudio.Instance?.Play(NeonAudio.Cue.Win);
            // Boss Rush chains straight into the next duel; its total is shown at the end.
            if (Practice && campaignFlow != null && campaignFlow.AdvanceBossRush(completedTime))
            {
                SetState(GameState.Loading, 1f);
                return true;
            }
            SetState(GameState.Complete, 0f);
            return true;
        }


        // Freezes play for a short Timeline introduction. Skipped in practice duels and Boss Rush.
        public void PlayBossIntro(Transform focus, string title, string subtitle)
        {
            if (Practice || State != GameState.Playing || focus == null) return;
            PurgeControl.Hear(title);
            var canvas = ui.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            if (bossIntro == null) bossIntro = BossIntro.For(canvas);
            cinematicStartedAt = Time.unscaledTime;
            player.PrepareForCinematic();
            SetState(GameState.Cinematic, 0f);
            bossIntro.Play(focus, title, subtitle, () =>
            {
                totalPausedTime += Time.unscaledTime - cinematicStartedAt;
                if (State == GameState.Cinematic) SetState(GameState.Playing, 1f);
            });
        }
        // A brief freeze on blade contact sells the weight of a hit ("hit-stop").
        public void HitStop(float seconds)
        {
            if (hitPause == null && !TryGetComponent(out hitPause)) hitPause = gameObject.AddComponent<BladeHitPause>();
            hitPause.Request(seconds);
            NeonPostFX.Impact(seconds * 6f);
        }

        // Slow motion for big moments such as a boss kill. Pause, death and menus keep control of time.
        public void SlowMotion(float scale, float realSeconds)
        {
            if (!CanPlay) return;
            if (slowMotion != null) StopCoroutine(slowMotion);
            slowMotion = StartCoroutine(SlowMotionRoutine(scale, realSeconds));
        }

        private IEnumerator SlowMotionRoutine(float scale, float realSeconds)
        {
            Time.timeScale = scale;
            yield return new WaitForSecondsRealtime(realSeconds);
            if (State == GameState.Playing && Mathf.Approximately(Time.timeScale, scale)) Time.timeScale = 1f;
            slowMotion = null;
        }

        public void WarnIncoming(bool left) => ui.WarnIncoming(left);
        public void PickupNotice(string text) => ui.PickupNotice(text);
        public void ShowTarget(EnemyHealth enemy,bool blocked) => ui.ShowTarget(enemy,blocked);
        public void ShowObjectiveHint(string message) { ui.ShowHint(message); PurgeControl.Hear(message); }
        public void ShowCriticalAlert(string title, string message, float duration = 4f) { ui.ShowCriticalAlert(title, message, duration); }

        private void ShowBlockedExtractionHint(string message)
        {
            if (message == lastBlockedExtractionHint && Time.time < repeatBlockedHintAt) return;
            lastBlockedExtractionHint = message;
            repeatBlockedHintAt = Time.time + 6f;
            ui.ShowHint(message);
        }

        public void RestartChapter()
        {
            if (!Practice && (State == GameState.Paused || State == GameState.GameOver)) ui.ConfirmRestart();
            else RestartConfirmed();
        }
        internal void RestartConfirmed()
        {
            if (State == GameState.Loading) return;
            if (campaignFlow != null) { canSave = dirty = false; campaignFlow.RestartLevel(); return; }
            SetState(GameState.Loading, 1f);
            Scene scene = gameObject.scene;
#if UNITY_EDITOR
            if (scene.buildIndex < 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadSceneAsync(scene.buildIndex, LoadSceneMode.Single);
        }

        public void OpenLevelSelect()
        {
            if (State == GameState.Loading || State == GameState.Dying) return;
            SetState(GameState.LevelSelect, 0f);
        }

        public void ShowTitle() { SetState(GameState.Title, 0f); }
        public void EnterLoading() { SetState(GameState.Loading, 1f); }

        public void Quit()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (campaignFlow != null) campaignFlow.ReturnToTitle();
#elif UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetState(GameState next, float timeScale)
        {
            if (next == GameState.Paused || next == GameState.Loading) SaveNow();
            State = next;
            Time.timeScale = timeScale;
            ui.Show(next);
        }
    }
}
