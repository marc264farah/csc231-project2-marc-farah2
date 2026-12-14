using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonVeil
{
    public partial class ChapterGame
    {
        [Serializable]
        private sealed class Snapshot
        {
            public int version = 1, index, number, section, kills, bossHP = -1, phase = 1, reflections, perfect, deaths;
            public float elapsed;
            public Vector2 spawn;
            public string title, instruction;
            public List<string> removed = new();
        }

        // Index authored objects before movement, death, or portal spawning.
        private readonly Dictionary<string,Component> authored = new();
        private void IndexScene<T>() where T : Component
        {
            foreach (var actor in FindObjectsByType<T>())
            {
                if (actor.gameObject.scene != gameObject.scene) continue;
                var p = actor.transform.position;
                var path = typeof(T).Name + "/" + actor.name + "/" + Mathf.RoundToInt(p.x * 100) + "/" + Mathf.RoundToInt(p.y * 100);
                // A duplicate stays local to this coordinate. Unrelated art and UI additions must not invalidate saves.
                if (authored.ContainsKey(path))
                {
                    for (var t=actor.transform; t!=null; t=t.parent) path += "/" + t.GetSiblingIndex();
                }
                authored.Add(path,actor);
            }
        }

        public bool Practice { get; private set; }
        public int Deaths { get; private set; }
        private bool canSave;
        private bool dirty;
        private float writeAt;
        private string SaveKey => CampaignProgress.Slot(campaignFlow.LevelIndex);
        private void PrepareRun()
        {
            IndexScene<EnergyCell>();
            IndexScene<EnemyHealth>();
            IndexScene<BonusPickup>();
            IndexScene<ResonanceSeal>();
        }

        private void StartRun()
        {
            if (campaignFlow == null) return;
            Practice = campaignFlow.Practice;
            if (Practice)
            {
                BeginDuel();
                return;
            }
            campaignFlow.RecordStarted();
            if (campaignFlow.Resuming && PlayerPrefs.HasKey(SaveKey))
            {
                Snapshot snap = null;
                try { snap = JsonUtility.FromJson<Snapshot>(PlayerPrefs.GetString(SaveKey)); }
                catch (ArgumentException) { }
                if (snap != null && snap.version == 1 && snap.index == campaignFlow.LevelIndex &&
                    snap.removed != null && snap.removed.TrueForAll(authored.ContainsKey) &&
                    float.IsFinite(snap.spawn.x) && float.IsFinite(snap.spawn.y) && snap.number >= 0 &&
                    snap.elapsed >= 0 && float.IsFinite(snap.elapsed))
                    RestoreRun(snap);
                else ui.ShowHint("Save incompatible. Restarting this chapter.");
            }
            canSave = true;
            ScheduleSave();
        }

        internal void ScheduleSave()
        {
            if (!canSave || dirty) return;
            dirty = true;
            writeAt = Time.unscaledTime + .35f;
        }
        private void LateUpdate()
        {
            if (dirty && Time.unscaledTime >= writeAt) SaveNow();
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveNow(); }
        private void OnApplicationQuit() { if (Application.isPlaying) SaveNow(); }
        public void SaveNow()
        {
            if (!canSave || campaignFlow == null || player == null) return;
            var parry = player.GetComponent<EnergyParry>();
            var boss = requiredCore != null ? requiredCore.FinalBoss : null;
            float now = State == GameState.Paused || State == GameState.GameOver ? pausedAt : Time.unscaledTime;
            var data = new Snapshot {
                number = CheckpointNumber, index = campaignFlow.LevelIndex, section = checkpointSection,
                spawn = checkpoint, title = checkpointSectionName, instruction = checkpointInstruction,
                elapsed = Mathf.Max(0,now - runStartedAt - totalPausedTime), kills = EnemyDefeats, deaths = Deaths,
                reflections = parry != null ? parry.Reflections : 0, perfect = parry != null ? parry.PerfectReflections : 0,
                bossHP = boss != null ? boss.CurrentHealth : requiredBoss != null ? requiredBoss.CurrentHealth : -1,
                phase = boss != null ? boss.Phase : 1
            };
            foreach (var pair in authored)
            {
                var a = pair.Value;
                if (a == null || a is EnergyCell cell && !cell.gameObject.activeSelf ||
                    a is BonusPickup pickup && !pickup.gameObject.activeSelf ||
                    a is ResonanceSeal seal && seal.IsBroken ||
                    a is EnemyHealth enemy && enemy.IsDefeated && !enemy.IsMajorBoss)
                    data.removed.Add(pair.Key);
            }
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            dirty = false;
        }

        private void RestoreRun(Snapshot data)
        {
            CheckpointNumber = data.number;
            checkpoint = data.spawn;
            checkpointSection = data.section;
            checkpointSectionName = data.title;
            checkpointInstruction = data.instruction;
            runStartedAt -= data.elapsed;
            EnemyDefeats = data.kills;
            Deaths = data.deaths;
            player.GetComponent<EnergyParry>()?.RestoreCounts(data.reflections, data.perfect);
            foreach (string key in data.removed)
            {
                var actor = authored[key];
                if (actor is ResonanceSeal seal) seal.RestoreBroken();
                else
                {
                    if (actor is EnergyCell) CellCount++;
                    if (actor is EnemyHealth hp) { hp.RestoreValue(0); countedEnemies.Add(hp); }
                    actor.gameObject.SetActive(false);
                }
            }
            if (data.bossHP >= 0)
            {
                requiredBoss?.RestoreEncounter(data.bossHP);
                if (requiredCore != null && requiredCore.FinalBoss != null && CheckpointNumber == requiredCore.FinalBoss.ArenaCheckpoint)
                    requiredCore.FinalBoss?.RestoreEncounter(data.bossHP, data.phase);
            }
            ReturnToCheckpoint();
            ui.ShowHint(CheckpointNumber == 0 ? "CHAPTER RESUMED" : "RESUMED AT CHECKPOINT " + CheckpointNumber);
        }

        private void BeginDuel()
        {
            EnemyDefeats = requiredDefeats;
            if (requiredBoss != null)
            {
                checkpoint = new Vector2(requiredBoss.transform.position.x - 8.7f, .95f);
                checkpointSection = 5;
                checkpointSectionName = "RAILWARDEN  /  PRACTICE";
                player.GetComponent<EnergyParry>()?.RestoreCounts(1,0);
            }
            else if (requiredCore != null)
            {
                foreach(var seal in FindObjectsByType<ResonanceSeal>()) seal.RestoreBroken();
                requiredCore.FinalBoss.RestoreEncounter(12,1);
                checkpoint = requiredCore.FinalBoss.ArenaSpawn;
                checkpointSection = requiredCore.FinalBoss.ArenaCheckpoint;
                checkpointSectionName = "SOVEREIGN  /  PRACTICE";
            }
            CheckpointNumber = checkpointSection;
            checkpointInstruction = "Practice fight. Campaign progress is unchanged.";
            ReturnToCheckpoint();
        }

        private void FinishRun()
        {
            canSave = dirty = false;
            if (Practice || campaignFlow == null) return;
            int index = campaignFlow.LevelIndex;
            PlayerPrefs.DeleteKey(SaveKey);
            CampaignProgress.RecordRun(index,completedTime,CellCount,CellTotal,Deaths);
            campaignFlow.RecordCompletion();
        }
    }
}
