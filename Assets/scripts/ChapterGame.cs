using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NeonVeil
{
    public class ChapterGame : MonoBehaviour
    {
        public enum GameState { Title, Intro, Playing, Paused, Dying, GameOver, Complete, Loading, LevelSelect }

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
        private readonly HashSet<ChapterEnemy> countedEnemies = new HashSet<ChapterEnemy>();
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

        public GameState State { get; private set; }
        public bool CanPlay => State == GameState.Playing;
        public int CellCount { get; private set; }
        public int CellTotal { get; private set; }
        public int EnemyDefeats { get; private set; }
        public int RequiredDefeats => requiredDefeats;
        public bool CanExtract => EnemyDefeats >= requiredDefeats && (requiredBoss == null || requiredBoss.IsDefeated) && (requiredCore == null || requiredCore.CanExtract);
        public int CurrentSection => currentSection;
        public int CheckpointNumber { get; private set; }
        public float CompletionTime => completedTime;

        private void Awake()
        {
            campaignFlow = GetComponent<CampaignFlow>();
            pauseAction = inputActions.FindAction("Game/Pause", true);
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
            ui.ShowSection(currentSectionName, currentInstruction);
            ui.Show(State);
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
            campaignFlow?.RecordStarted();
            runStartedAt = Time.unscaledTime;
            SetState(GameState.Playing, 1f);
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
            ui.ShowHint("CHECKPOINT SAVED\nAfter defeat, choose Respawn to continue here.");
        }

        public bool CollectCell()
        {
            if (!CanPlay) return false;
            CellCount++;
            NeonAudio.Instance?.Play(NeonAudio.Cue.Collect);
            return true;
        }

        public void RecordEnemyDefeat(ChapterEnemy enemy)
        {
            if (!CanPlay || enemy == null || !enemy.CountsForExtraction || !countedEnemies.Add(enemy)) return;
            EnemyDefeats++;
        }

        public void ShowDeath()
        {
            if (!CanPlay) return;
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
            if (State != GameState.GameOver) return;
            totalPausedTime += Time.unscaledTime - pausedAt;
            foreach (ChapterEnemy enemy in enemies)
                if (enemy != null && !enemy.IsDefeated)
                    enemy.ResetEncounter();
            foreach (CampaignEnemy enemy in FindObjectsByType<CampaignEnemy>()) enemy.ResetEncounter();
            foreach (ChapterHazard hazard in FindObjectsByType<ChapterHazard>()) hazard.ResetCycle();
            foreach (SecurityLaser laser in lasers)
                laser.ResetCycle();

            foreach (TransitProjectile shot in FindObjectsByType<TransitProjectile>()) Destroy(shot.gameObject);
            foreach (TransitTurret turret in FindObjectsByType<TransitTurret>()) turret.ResetEncounter();
            foreach (MovingTransitPlatform platform in FindObjectsByType<MovingTransitPlatform>()) platform.ResetPlatform();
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
                ui.ShowHint(requiredCore.ExtractionHint);
                return false;
            }
            if (requiredBoss != null && !requiredBoss.IsDefeated)
            {
                ui.ShowHint("TRANSIT LOCKED\nDisable the Railwarden to open the gate.");
                return false;
            }
            if (EnemyDefeats < requiredDefeats)
            {
                int remaining = requiredDefeats - EnemyDefeats;
                ui.ShowSection(currentSectionName, $"EXTRACTION LOCKED  •  Defeat {remaining} more enem{(remaining == 1 ? "y" : "ies")}");
                return false;
            }
            completedTime = Time.unscaledTime - runStartedAt - totalPausedTime;
            campaignFlow?.RecordCompletion();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Win);
            SetState(GameState.Complete, 0f);
            return true;
        }

        public void ShowObjectiveHint(string message) { ui.ShowHint(message); }

        public void RestartChapter()
        {
            if (State == GameState.Loading) return;
            if (campaignFlow != null) { campaignFlow.RestartLevel(); return; }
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
            State = next;
            Time.timeScale = timeScale;
            ui.Show(next);
        }
    }
}
