using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static partial class NeonVeilChapterBuilder
    {
        public const string Chapter3Path = "Assets/Scenes/NeonVeilChapter3.unity";

        [MenuItem("NEON VEIL/Project 3/Create Chapter 3 Playable Route")]
        public static void CreateChapter3()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            var prior = SceneManager.GetActiveScene();
            if (prior.isDirty) throw new InvalidOperationException("Save your current scene first.");
            if (File.Exists(Chapter3Path)) throw new InvalidOperationException("Chapter 3 already exists; edit its saved scene.");
            if (!AssetDatabase.CopyAsset(Chapter2Path, Chapter3Path)) throw new IOException("Could not copy the existing chapter rig.");
            var scene = EditorSceneManager.OpenScene(Chapter3Path, OpenSceneMode.Single);
            string[] rig = { "Chapter Systems", "Subject 09", "Chapter Camera", "Music and Sound", "Chapter Interface", "Event System" };
            foreach (var root in scene.GetRootGameObjects()) if (!rig.Contains(root.name)) Object.DestroyImmediate(root);
            var game = Object.FindAnyObjectByType<ChapterGame>();
            var player = Object.FindAnyObjectByType<Subject09Controller>();
            var ui = Object.FindAnyObjectByType<ChapterUI>();
            Set(game.GetComponent<CampaignFlow>(), "levelIndex", 2);
            Set(game, "requiredDefeats", 0, "requiredBoss", null, "initialSectionName", "01  CORE INTAKE",
                "initialInstruction", "Press E beside a relay to route travel power. Watch its door, lift and laser.");
            var spawn = game.transform.Find("Awakening Spawn"); spawn.position = new Vector2(2, 0.93f);
            player.transform.position = spawn.position; player.GetComponent<Rigidbody2D>().position = spawn.position;
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialPath);
            var pulse = AssetDatabase.LoadAssetAtPath<TransitProjectile>(ProjectilePath);
            var route = Group("Outbreak Core - Hand Built Route");
            var router = game.gameObject.AddComponent<CorePowerRouter>();
            var escape = game.gameObject.AddComponent<CoreEscape>();
            Set(router, "game", game, "player", player, "inputActions", AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(InputPath), "escape", escape);

            // Fixed authored decks and crossings, saved into the scene.
            CoreDeck(route, -8, 42, 0, square); CoreDeck(route, 42, 65, 0, square);
            var firstLift = CoreMover(route, game, 54, 1, 60, 1, 3.4f, square);
            var firstLaser = CoreLaser(route, game, 40, 0, square);
            var firstDoor = TransitBarrier(route, "Intake power bulkhead", 34, 0, square);
            var firstRelay = CoreRelay(route, 1, 18, 0, firstDoor, new[] { firstLift }, new[] { firstLaser }, square);
            Tutorial2(route, game, ui, 6, 0, "POWER ROUTING - E\nStand beside a relay and press E. Travel power opens its door, starts its lift, and disables its laser.");
            Tutorial2(route, game, ui, 45, 0, "TRAVEL POWER\nThis lift is above safe ground. Ride it and collect the cell before the open crossings.");
            CoreDeck(route, 65, 77, 1.1f, square); CoreDeck(route, 80, 94, 2.2f, square);
            Checkpoint(route, game, 1, 90, 2.2f, square);

            Section2(route, game, 2, 97, "02  NEURAL SPINE", "Route travel power at each amber relay. Keep your landing in sight.");
            CoreDeck(route, 97, 108, 1, square); CoreMover(route, game, 112, 1, 118, 1, 3.4f, square);
            CoreDeck(route, 122, 136, 1.6f, square); CoreDeck(route, 139, 150, 2.7f, square);
            CoreDeck(route, 153, 177, 1.2f, square);
            var secondLift = CoreMover(route, game, 181, 1.7f, 187, 1.7f, 3.4f, square);
            var riseLift = CoreMover(route, game, 234, 1.1f, 234, 3.6f, 3.2f, square, 1.2f);
            var secondLaser = CoreLaser(route, game, 175, 1.2f, square);
            var secondDoor = TransitBarrier(route, "Spine power bulkhead", 173, 1.2f, square);
            var secondRelay = CoreRelay(route, 2, 163, 1.2f, secondDoor, new[] { secondLift, riseLift }, new[] { secondLaser }, square);
            CoreDeck(route, 191, 207, 2.3f, square); CoreDeck(route, 210, 230, 1.1f, square);
            Checkpoint(route, game, 2, 220, 1.1f, square);
            CoreEnemy(route, game, player, 225, 1.1f, ChapterEnemy.EnemyKind.Sentinel, square, material);
            Turret(route, game, player, pulse, 146, 2.7f, false, square);
            CoreLaser(route, game, 129, 1.6f, square);

            Section2(route, game, 3, 238, "03  CONTAINMENT VAULT", "Alien growth has breached the machines. Restore the final relay to reach the core.");
            CoreDeck(route, 238, 251, 3.3f, square); CoreDeck(route, 254, 270, 2, square);
            CoreDeck(route, 273, 289, 3.1f, square); CoreDeck(route, 292, 312, 1.6f, square);
            CoreMover(route, game, 316, 2.2f, 322, 2.2f, 3.2f, square);
            CoreDeck(route, 326, 346, 2.8f, square);
            Checkpoint(route, game, 3, 330, 2.8f, square);
            var finalLift = CoreMover(route, game, 350, 2.8f, 356, 2.8f, 3.4f, square);
            var thirdLaser = CoreLaser(route, game, 345, 2.8f, square);
            var thirdDoor = TransitBarrier(route, "Core power bulkhead", 343, 2.8f, square);
            var thirdRelay = CoreRelay(route, 3, 336, 2.8f, thirdDoor, new[] { finalLift }, new[] { thirdLaser }, square);
            CoreDeck(route, 360, 374, 1.6f, square); CoreDeck(route, 377, 414, 0, square);
            Turret(route, game, player, pulse, 263, 2, false, square);
            CoreEnemy(route, game, player, 302, 1.6f, ChapterEnemy.EnemyKind.Mimic, square, material);
            CoreLaser(route, game, 281, 3.1f, square);

            Section2(route, game, 4, 377, "04  OUTBREAK HEART", "Route all three relays, then press E at the core console. Sealing starts an 85 second evacuation.");
            Checkpoint(route, game, 4, 384, 0, square);
            Transform console = Group("Core sealing console", route); console.position = new Vector2(400, 0);
            Block(console, "Console art", Vector2.up * .8f, new Vector2(1.2f, 1.6f), Violet, square, 6);
            CoreLabel(console, "Core console label", "E  SEAL THE CORE", new Vector2(0, 2.2f));
            Block(route, "Outbreak reactor art", new Vector2(405, 3), new Vector2(5, 6), Violet, square, -5);
            Tutorial2(route, game, ui, 392, 0, "FINAL CHALLENGE\nSealing starts an 85 second evacuation. Jump, Phase Strike, fight, and parry your way to the gate. Death returns you here.");

            CoreDeck(route, 417, 430, 1.1f, square); CoreDeck(route, 437, 449, 1.1f, square);
            CoreLabel(route, "Phase crossing instruction", "RUN, JUMP, THEN LEFT SHIFT", new Vector2(426, 2.4f));
            CoreMover(route, game, 453, 1.4f, 458, 1.4f, 3.2f, square);
            CoreDeck(route, 462, 477, 2.2f, square); CoreDeck(route, 480, 493, 1, square);
            CoreMover(route, game, 497, 1, 497, 3.4f, 3.2f, square, 1.3f);
            CoreDeck(route, 501, 516, 3, square); CoreDeck(route, 519, 531, 1.8f, square);
            CoreMover(route, game, 535, 2, 540, 2, 3.2f, square);
            CoreDeck(route, 544, 557, 2.8f, square); CoreDeck(route, 560, 651, 0, square);
            var firstGuard = CoreEnemy(route, game, player, 470, 2.2f, ChapterEnemy.EnemyKind.Mimic, square, material);
            var lastGuard = CoreEnemy(route, game, player, 588, 0, ChapterEnemy.EnemyKind.Mimic, square, material);
            Turret(route, game, player, pulse, 525, 1.8f, false, square);
            int turretIndex = route.childCount;
            Turret(route, game, player, pulse, 612, 0, false, square);
            var shielded = route.GetChild(turretIndex).GetComponent<TransitTurret>(); shielded.name = "Shielded evacuation turret";
            Set(shielded, "reflectionOnly", true, "chargeTime", 1.5f);
            CoreLabel(shielded.transform, "Reflection instruction", "SHIELDED\nPARRY ITS PULSE", new Vector2(0, 2));
            var exit = TransitBarrier(route, "Evacuation shield", 630, 0, square);
            var entrance = TransitBarrier(route, "Core evacuation bulkhead", 414.5f, 0, square);
            CoreLaser(route, game, 486, 1, square); CoreLaser(route, game, 549, 2.8f, square);
            Extraction(route, game, 643, 0, square);

            Cell(route, game, 55, 2.2f, square); Cell(route, game, 87, 3.2f, square);
            Cell(route, game, 130, 2.6f, square); Cell(route, game, 166, 2.2f, square);
            Cell(route, game, 198, 3.3f, square); Cell(route, game, 244, 4.3f, square);
            Cell(route, game, 286, 4.1f, square); Cell(route, game, 335, 3.8f, square);
            Cell(route, game, 364, 2.6f, square); Cell(route, game, 445, 2.1f, square);
            Cell(route, game, 510, 4, square); Cell(route, game, 552, 3.8f, square);

            CampaignSceneSetup.ArrayReferences(router, "relays", new[] { firstRelay, secondRelay, thirdRelay });
            CampaignSceneSetup.ArrayReferences(escape, "exitGuards", new[] { firstGuard, lastGuard, shielded.GetComponent<EnemyHealth>() });
            Set(escape, "game", game, "player", player, "router", router, "coreConsole", console,
                "exitBarrier", exit.GetComponent<Collider2D>(), "exitBeam", exit.GetComponentInChildren<SpriteRenderer>(),
                "entryBarrier", entrance.GetComponent<Collider2D>(), "entryBeam", entrance.GetComponentInChildren<SpriteRenderer>());
            Set(game, "requiredCore", escape);
            ConfigureChapter3UI(ui, escape);
            var background = Group("Core Placeholder Background");
            Block(background, "Containment dark", new Vector2(320, 3), new Vector2(750, 45), new Color(.035f, .025f, .09f), square, -40);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            var entries = EditorBuildSettings.scenes.ToList();
            if (!entries.Any(e => e.path == Chapter3Path)) entries.Add(new EditorBuildSettingsScene(Chapter3Path, true));
            EditorBuildSettings.scenes = entries.ToArray(); AssetDatabase.SaveAssets(); EditorApplication.ExecuteMenuItem("File/Save Project");
            Debug.Log("Chapter 3 authored route and power relays saved.");
        }

        public static void EnsureCoreRouteLock()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != Chapter3Path) throw new InvalidOperationException("Open Chapter 3 outside Play Mode.");
            var obj = GameObject.Find("Core evacuation bulkhead");
            var entrance = obj != null ? obj.transform : TransitBarrier(GameObject.Find("Outbreak Core - Hand Built Route").transform, "Core evacuation bulkhead", 414.5f, 0, AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath));
            Set(Object.FindAnyObjectByType<CoreEscape>(), "entryBarrier", entrance.GetComponent<Collider2D>(), "entryBeam", entrance.GetComponentInChildren<SpriteRenderer>());
            Set(GameObject.Find("Shielded evacuation turret").GetComponent<TransitTurret>(), "reflectionOnly", true);
            GameObject.Find("Phase crossing instruction").GetComponent<TextMesh>().text = "RUN, JUMP, THEN LEFT SHIFT";
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }

        private static void CoreDeck(Transform route, float left, float right, float top, Sprite square)
        {
            var deck = Group($"Core deck {left:0.#}-{right:0.#}", route); deck.position = new Vector2((left + right) / 2, top);
            var collider = deck.gameObject.AddComponent<BoxCollider2D>(); collider.size = new Vector2(right - left, 1.8f); collider.offset = Vector2.down * .9f;
            Block(deck, "Core deck art", Vector2.down * .9f, new Vector2(right - left, 1.8f), new Color(.15f, .22f, .32f), square, 2);
        }

        private static MovingTransitPlatform CoreMover(Transform route, ChapterGame game, float x, float y, float endX, float endY, float width, Sprite square, float speed = 1.8f)
        {
            int index = route.childCount; Mover(route, game, x, y, endX, endY, width, square, speed);
            return route.GetChild(index).GetComponent<MovingTransitPlatform>();
        }

        private static SecurityLaser CoreLaser(Transform route, ChapterGame game, float x, float floor, Sprite square)
        {
            int index = route.childCount; Laser2(route, game, x, floor, square);
            return route.GetChild(index).GetComponent<SecurityLaser>();
        }

        private static EnemyHealth CoreEnemy(Transform route, ChapterGame game, Subject09Controller player, float x, float floor, ChapterEnemy.EnemyKind kind, Sprite square, PhysicsMaterial2D material)
        {
            int index = route.childCount; Enemy(route, game, player, x, kind, square, material);
            var actor = route.GetChild(index); actor.position = new Vector2(x, floor + .65f);
            return actor.GetComponent<EnemyHealth>();
        }

        private static CorePowerRelay CoreRelay(Transform route, int number, float x, float floor, Transform door, MovingTransitPlatform[] platforms, SecurityLaser[] lasers, Sprite square)
        {
            var obj = Group("Power relay " + number, route); obj.position = new Vector2(x, floor);
            var art = Block(obj, "Relay console art", Vector2.up * .8f, new Vector2(.8f, 1.6f), Violet, square, 6);
            var label = CoreLabel(obj, "Relay instruction", "E  ROUTE POWER", new Vector2(0, 2.25f));
            var relay = obj.gameObject.AddComponent<CorePowerRelay>();
            Set(relay, "number", number, "consoleArt", art, "label", label, "bulkhead", door.GetComponent<Collider2D>(), "barrierBeam", door.GetComponentInChildren<SpriteRenderer>());
            CampaignSceneSetup.ArrayReferences(relay, "platforms", platforms); CampaignSceneSetup.ArrayReferences(relay, "lasers", lasers);
            return relay;
        }

        private static TextMesh CoreLabel(Transform parent, string name, string text, Vector2 position)
        {
            var obj = Group(name, parent); obj.localPosition = position;
            var label = obj.gameObject.AddComponent<TextMesh>(); label.text = text; label.characterSize = .035f;
            label.fontSize = 48; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
            label.color = Cyan; label.GetComponent<MeshRenderer>().sortingOrder = 17;
            return label;
        }

        private static void ConfigureChapter3UI(ChapterUI ui, CoreEscape escape)
        {
            var root = ui.transform;
            var bossCard = root.Find("HUD/Railwarden status"); if (bossCard != null) Object.DestroyImmediate(bossCard.gameObject);
            Set(ui, "boss", null, "bossPanel", null, "bossLabel", null, "core", escape);
            root.Find("Title/Title card/Chapter").GetComponent<Text>().text = "CHAPTER 3  /  THE OUTBREAK CORE";
            root.Find("Title/Title card/Objective").GetComponent<Text>().text = "Route power, seal the core,\nthen reach the evacuation gate.";
            root.Find("Story Intro/Story card/Heading").GetComponent<Text>().text = "THE OUTBREAK CORE";
            root.Find("Story Intro/Story card/Story").GetComponent<Text>().text = "The Railwarden's transit link leads beneath Veyra-9.\nAlien growth has fused with the city's power network.\n\nRoute the three relays to reach the outbreak heart.\nSeal it, then escape before the containment doors close.";
            root.Find("Story Intro/Story card/Enter the Dead District/Label").GetComponent<Text>().text = "Enter the Outbreak Core";
            root.Find("Level Complete/Extraction card/Heading").GetComponent<Text>().text = "THE VEIL IS SEALED";
            root.Find("Level Complete/Extraction card/Transit link").GetComponent<Text>().text = "Subject 09 has escaped. Veyra-9 has a future.";
        }
    }
}
