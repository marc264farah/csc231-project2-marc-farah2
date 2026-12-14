using System.Collections.Generic;
using UnityEngine;

namespace NeonVeil
{
    // Portals borrow the ordinary alien actor; the boss decides when a wave may begin.
    // A portal stays open once it has torn through: one in the first phase, a second
    // in the second (never more than two). Each wave sends one alien out of every open
    // portal; they only collapse when the Veilheart is destroyed (or the fight resets).
    public sealed class VeilheartSummons : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private VeilheartBoss boss;
        [SerializeField] private CampaignEnemy template;
        [SerializeField] private Sprite portalArt;
        [SerializeField] private Sprite glowArt;
        [SerializeField] private Material glowMaterial;

        private const float WarningSeconds = 1f;
        private const int MaxPortals = 2;
        private const float WaveSeconds = 10f;
        public const float FinishSeconds = 3.2f;
        private static readonly float[] SpawnSites = { 633f, 644.5f, 630.3f, 641f, 635.5f };
        private static ContactFilter2D SolidFilter => new ContactFilter2D { useLayerMask = true, layerMask = 1, useTriggers = false };
        private readonly RaycastHit2D[] floorHits = new RaycastHit2D[16];
        private readonly Collider2D[] clearanceHits = new Collider2D[16];
        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();
        private readonly List<Portal> portals = new List<Portal>();
        private float nextWaveAt, waveStarted, finishStarted;
        private bool wave, spawned, finishing;
        private int emerging;
        public bool FinishComplete { get; private set; }
        public bool VictoryCuePlayed => boss != null && boss.VictoryCuePlayed;
        public bool IsBusy => wave;
        public int PortalCount => portals.Count;
        public int LiveMinions
        {
            get
            {
                int count = 0;
                foreach (var health in minions)
                    if (health != null && !health.IsDefeated && health.gameObject.activeInHierarchy) count++;
                return count;
            }
        }

        private sealed class Portal
        {
            public Transform root;
            public SpriteRenderer art, glow;
            public Vector2 point;
            public int phase;
            public float openedAt;
        }

        public void ResetEncounter()
        {
            wave = spawned = false;
            ClearMinions(); CloseAll(); finishing = false; FinishComplete = false;
            nextWaveAt = Time.time + 5f;
        }

        public void ScheduleTransformedWave() { nextWaveAt = Time.time + 1.2f; }

        public bool TryBeginWave(int phase)
        {
            if (wave || finishing || game == null || !game.CanPlay || player == null || boss == null ||
                template == null || template.Kind != CampaignEnemy.EnemyKind.CarapaceBrute || portalArt == null ||
                Time.time < nextWaveAt) return false;

            // Top the open portals up to the phase's count first: the second one tears
            // open as soon as the second phase asks for a wave, even while two aliens
            // are still out (they cap the spawns, not the portals).
            int before = portals.Count;
            int targetCount = Mathf.Min(MaxPortals, phase == 2 ? 2 : 1);
            foreach (float x in SpawnSites)
            {
                if (portals.Count >= targetCount) break;
                if (!TrySpawnPoint(x, out Vector2 point) || !IsAwayFromActors(point)) continue;
                bool crowded = false;
                foreach (var portal in portals)
                    if (Mathf.Abs(portal.point.x - point.x) < 3f) { crowded = true; break; }
                if (!crowded) portals.Add(CreatePortal(point, phase));
            }
            if (portals.Count > before) NeonAudio.Instance?.Play(NeonAudio.Cue.Rift);
            if (portals.Count == 0 || LiveMinions >= 2) return false;
            waveStarted = Time.time; wave = true; spawned = false; emerging = 0;
            nextWaveAt = Time.time + (phase == 2 ? 17f : 20f);
            AnimatePortals(1f);
            return true;
        }

        private bool IsAwayFromActors(Vector2 point) =>
            Mathf.Abs(player.transform.position.x - point.x) >= 3f &&
            Mathf.Abs(boss.transform.position.x - point.x) >= 2.5f;

        private bool TrySpawnPoint(float x, out Vector2 point)
        {
            point = Vector2.zero;
            int count = Physics2D.Raycast(new Vector2(x, 6f), Vector2.down, SolidFilter, floorHits, 10f);
            bool found = false;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = floorHits[i];
                if (hit.collider == null || hit.normal.y < .8f || hit.distance >= nearest) continue;
                point = hit.point; nearest = hit.distance; found = true;
            }
            if (!found) return false;
            // Both feet need a solid ledge, with room for the whole alien above it.
            for (int side = -1; side <= 1; side += 2)
            {
                int support = Physics2D.Raycast(point + new Vector2(side * .65f, .25f), Vector2.down, SolidFilter, floorHits, .5f);
                bool supported = false;
                for (int i = 0; i < support; i++)
                    if (floorHits[i].normal.y >= .8f && Mathf.Abs(floorHits[i].point.y - point.y) < .12f) supported = true;
                if (!supported) return false;
            }
            return Physics2D.OverlapBox(point + Vector2.up * 1.1f, new Vector2(1.4f, 2.1f), 0f, SolidFilter, clearanceHits) == 0;
        }

        private Portal CreatePortal(Vector2 point, int phase)
        {
            var root = new GameObject("Veilheart summon portal").transform;
            root.position = point;
            var art = new GameObject("Organic metal portal", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            art.transform.SetParent(root, false); art.sprite = portalArt; art.sortingOrder = 5;
            float scale = 3.2f / Mathf.Max(.01f, portalArt.bounds.size.y);
            art.transform.localScale = Vector3.one * scale;
            art.transform.localPosition = Vector3.up * (-portalArt.bounds.min.y * scale);
            SpriteRenderer glow = null;
            if (glowArt != null)
            {
                glow = new GameObject("Animated portal energy", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                glow.transform.SetParent(root, false); glow.transform.localPosition = Vector3.up * 1.55f;
                glow.sprite = glowArt; glow.sortingOrder = 6;
                if (glowMaterial != null) glow.sharedMaterial = glowMaterial;
                glow.transform.localScale = Vector3.one * (2.2f / Mathf.Max(.01f, glowArt.bounds.size.y));
                var rect = glowArt.textureRect; var texture = glowArt.texture;
                var block = new MaterialPropertyBlock();
                block.SetVector("_UVRect", new Vector4(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
                glow.SetPropertyBlock(block);
            }
            return new Portal { root = root, art = art, glow = glow, point = point, phase = phase, openedAt = Time.time };
        }

        private void Update()
        {
            if (game == null || !game.CanPlay) return;
            if (finishing)
            {
                float progress = Mathf.Clamp01((Time.time - finishStarted) / FinishSeconds);
                AnimatePortals(1f - progress);
                if (progress >= 1f)
                {
                    CompleteFinish();
                    boss?.CompleteDefeatSequence();
                }
                return;
            }
            AnimatePortals(1f);
            if (!wave) return;
            float age = Time.time - waveStarted;
            if (!spawned && age >= WarningSeconds + .5f * emerging)
            {
                // Give each opening its own warning, even on slow frames.
                int index = emerging++;
                spawned = emerging >= portals.Count;
                if (index < portals.Count && LiveMinions < 2) Spawn(portals[index]);
            }
            // The wave is over; its aliens fight on and the portals stay open.
            if (spawned && (LiveMinions == 0 || age >= WaveSeconds)) wave = spawned = false;
        }

        private void Spawn(Portal portal)
        {
            // A player can enter the warning. Cancel that spawn instead of
            // appearing on them or moving an already telegraphed portal.
            if (!IsAwayFromActors(portal.point) || !TrySpawnPoint(portal.point.x, out Vector2 floor) ||
                Mathf.Abs(floor.y - portal.point.y) > .12f) return;
            var point = portal.point + Vector2.up * .03f;
            var clone = Instantiate(template.gameObject, point, Quaternion.identity);
            clone.name = "Veilheart summoned alien";
            var health = clone.GetComponent<EnemyHealth>();
            var enemy = clone.GetComponent<CampaignEnemy>();
            if (health == null || enemy == null) { clone.SetActive(false); Destroy(clone); return; }
            // ConfigureSummon restores health, corpse tint, health bar,
            // colliders, physics and feedback even for a dead scene template.
            health.ConfigureSummon(2);
            enemy.ConfigureSummoned(game, player, point, boss);
            clone.SetActive(true);
            clone.AddComponent<PortalEmergence>().Begin(enemy, game);
            minions.Add(health);
        }

        // `open` scales every portal (the collapse); each one also tears open over
        // WarningSeconds after it first appears, and surges while it is about to spawn.
        private void AnimatePortals(float collapse)
        {
            float surge = wave && !spawned ? .14f * Mathf.Clamp01((Time.time - waveStarted) / WarningSeconds) : 0f;
            foreach (var portal in portals)
            {
                if (portal.root == null) continue;
                float open = collapse * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - portal.openedAt) / WarningSeconds));
                portal.root.localScale = new Vector3(Mathf.Max(.02f, open), Mathf.Lerp(.82f, 1f, open), 1f);
                portal.art.color = new Color(1f, 1f, 1f, open);
                if (portal.glow == null) continue;
                portal.glow.transform.Rotate(0f, 0f, Time.deltaTime * (portal.phase == 2 ? -28f : 17f));
                portal.glow.color = new Color(.55f, .3f, 1f, (.22f + surge + Mathf.Sin(Time.time * 5f) * .08f) * open);
            }
        }

        // Stops the current wave and removes its aliens (a cracked core); the portals
        // themselves stay open.
        public void CancelWave()
        {
            wave = spawned = false;
            ClearMinions();
        }

        public void BeginFinish()
        {
            if (finishing || FinishComplete) return;
            ClearMinions(); wave = spawned = false;
            finishing = true; finishStarted = Time.time; FinishComplete = false;
            // Let the last connections collapse even between active waves.
            if (portals.Count == 0 && portalArt != null)
                foreach (float x in new[] { 632f, 644.5f })
                    if (TrySpawnPoint(x, out Vector2 point))
                    {
                        var portal = CreatePortal(point, 2);
                        portal.openedAt = Time.time - WarningSeconds;  // already open, only collapsing
                        portals.Add(portal);
                    }
            AnimatePortals(1f);
        }

        public void CompleteFinish()
        {
            ClearMinions(); CloseAll(); wave = spawned = finishing = false; FinishComplete = true;
        }

        private void ClearMinions()
        {
            foreach (var health in minions)
            {
                if (health == null) continue;
                health.SuppressDefeatFeedback = true;
                health.GetComponent<CombatFeedback>()?.SuppressDefeatEffects();
                health.gameObject.SetActive(false);
                Destroy(health.gameObject);
            }
            minions.Clear();
        }

        private void CloseAll()
        {
            foreach (var portal in portals)
                if (portal.root != null) { portal.root.gameObject.SetActive(false); Destroy(portal.root.gameObject); }
            portals.Clear();
        }
        private void OnDestroy() { ClearMinions(); CloseAll(); }
    }

    public sealed class PortalEmergence : MonoBehaviour
    {
        private CampaignEnemy enemy;
        private EnemyHealth health;
        private ChapterGame game;
        private SpriteRenderer[] visuals;
        private Color[] colors;
        private float elapsed;
        public void Begin(CampaignEnemy actor, ChapterGame owner)
        {
            enemy = actor; health = actor.GetComponent<EnemyHealth>(); game = owner;
            enemy.enabled = false;
            visuals = actor.GetComponentsInChildren<SpriteRenderer>(true);
            colors = new Color[visuals.Length];
            for (int i = 0; i < visuals.Length; i++)
            {
                colors[i] = visuals[i].color;
                var transparent = colors[i]; transparent.a = 0f; visuals[i].color = transparent;
            }
        }
        private void Update()
        {
            // A killing blow during emergence belongs to EnemyHealth's corpse
            // fade. Never change that tint or turn a defeated actor's AI back on.
            if (enemy == null || health == null || health.IsDefeated) { Destroy(this); return; }
            if (game == null || !game.CanPlay) return;
            elapsed += Time.deltaTime;
            float alpha = Mathf.Clamp01(elapsed / .3f);
            for (int i = 0; i < visuals.Length; i++)
                if (visuals[i] != null) { var color = colors[i]; color.a *= alpha; visuals[i].color = color; }
            if (alpha >= 1f)
            {
                if (!health.IsDefeated && enemy.gameObject.activeInHierarchy) enemy.enabled = true;
                Destroy(this);
            }
        }
    }
}
