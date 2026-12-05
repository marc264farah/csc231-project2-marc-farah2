using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static partial class NeonVeilChapterBuilder
    {
        public const string Chapter2Path = "Assets/Scenes/NeonVeilChapter2_Playable.unity";
        private const string ProjectilePath = "Assets/Prefab/Chapter2/TransitPulse.prefab";

        [MenuItem("NEON VEIL/Project 3/Create Chapter 2 Playable Route")]
        public static void CreateChapter2()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            Scene source = SceneManager.GetActiveScene();
            if (source.path != ScenePath || source.isDirty) throw new InvalidOperationException("Open the saved Chapter 1 scene first.");
            if (File.Exists(Chapter2Path)) throw new InvalidOperationException("Chapter 2 already exists; edit the saved scene.");
            SetInstructionOpacity(Object.FindAnyObjectByType<ChapterUI>());
            EditorSceneManager.MarkSceneDirty(source);
            EditorSceneManager.SaveScene(source);
            if (!AssetDatabase.CopyAsset(ScenePath, Chapter2Path)) throw new IOException("Could not preserve and copy the chapter rig.");
            Scene scene = EditorSceneManager.OpenScene(Chapter2Path, OpenSceneMode.Single);

            // Remove only the copied Level 1 world. The original scene remains intact.
            string[] rigNames = { "Chapter Systems", "Subject 09", "Chapter Camera", "Music and Sound", "Chapter Interface", "Event System" };
            foreach (GameObject root in scene.GetRootGameObjects())
                if (!rigNames.Contains(root.name)) Object.DestroyImmediate(root);
            foreach (var outbreak in Object.FindObjectsByType<QuarantineOutbreakMoment>()) Object.DestroyImmediate(outbreak);
            ChapterGame game = Object.FindAnyObjectByType<ChapterGame>();
            Subject09Controller player = Object.FindAnyObjectByType<Subject09Controller>();
            ChapterUI ui = Object.FindAnyObjectByType<ChapterUI>();
            CampaignFlow flow = game.GetComponent<CampaignFlow>();
            Set(flow, "levelIndex", 1);
            Set(game, "requiredDefeats", 0, "initialSectionName", "01  TRANSFER DECK",
                "initialInstruction", "Right click: Energy Parry. Reflect the harmless practice pulse.");
            Transform spawn = game.transform.Find("Awakening Spawn");
            spawn.position = new Vector2(2f, 0.93f);
            player.transform.position = spawn.position;
            player.GetComponent<Rigidbody2D>().position = spawn.position;
            Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialPath);
            var shot = CreatePulsePrefab();
            var parry = player.gameObject.AddComponent<EnergyParry>();
            Sprite guardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/EnergyPickupBurst.png");
            var arc = Block(player.transform.Find("Visual"), "Parry guard", new Vector2(0.8f, 0.18f),
                Vector2.one * (1.7f / guardSprite.bounds.size.y), Color.white, guardSprite, 16);
            arc.enabled = false;
            Set(parry, "game", game, "inputActions", AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(InputPath), "guardArc", arc);
            player.GetComponentInChildren<Animator>().runtimeAnimatorController = CreateParryController();
            Transform route = Group("Skyline Transit - Hand Built Route");

            // Every deck and crossing below has a fixed authored position.
            TransitDeck(route, -8, 34, 0, square);
            TransitDeck(route, 34, 50, 0, square);
            Turret(route, game, player, shot, 26, 0, true, square);
            var gate = TransitBarrier(route, "Parry practice gate", 34, 0, square);
            var trainingGate = gate.gameObject.AddComponent<ParryTrainingGate>();
            Set(trainingGate, "parry", parry, "barrier", gate.GetComponent<Collider2D>(), "beam", gate.GetComponentInChildren<SpriteRenderer>());
            var gateLabel = Group("Practice gate instruction", gate).gameObject.AddComponent<TextMesh>();
            gateLabel.transform.localPosition = new Vector3(0, 4f, 0);
            gateLabel.characterSize = 0.035f; gateLabel.fontSize = 48; gateLabel.anchor = TextAnchor.MiddleCenter;
            gateLabel.color = Cyan; gateLabel.GetComponent<MeshRenderer>().sortingOrder = 15;
            Set(trainingGate, "label", gateLabel);
            Mover(route, game, 41, 1.6f, 47, 1.6f, 3.4f, square);
            Mover(route, game, 52, 1f, 57, 1f, 3.2f, square);
            TransitDeck(route, 62, 76, 1.2f, square);
            TransitDeck(route, 79, 91, 2.3f, square);
            TransitDeck(route, 94, 112, 1.1f, square);
            Checkpoint(route, game, 1, 104, 1.1f, square);
            Cell(route, game, 45, 2.7f, square); Cell(route, game, 85, 3.3f, square);
            Tutorial2(route, game, ui, 5, 0, "ENERGY PARRY - RIGHT CLICK\nFace the launcher. Tap just before impact. Practice pulses cannot hurt you.");
            Tutorial2(route, game, ui, 36, 0, "MOVING PLATFORMS\nRide this first platform above solid ground. Jump off when your next landing is close.");
            Tutorial2(route, game, ui, 48, 0, "OPEN AIR AHEAD\nRide the next platform toward the far deck. Dark gaps are falls.");

            Section2(route, game, 2, 113, "02  FREIGHT LIFTS", "Wait for a lift, then jump to the next solid deck.");
            Mover(route, game, 116, 1.1f, 116, 3f, 3f, square, 1.3f);
            TransitDeck(route, 120, 131, 2.6f, square);
            TransitDeck(route, 134, 148, 3.5f, square);
            TransitDeck(route, 151, 160, 2.2f, square);
            Turret(route, game, player, shot, 156, 2.2f, false, square);
            Mover(route, game, 164, 2.5f, 173, 2.5f, 3.2f, square);
            TransitDeck(route, 178, 190, 3.4f, square);
            TransitDeck(route, 193, 210, 1.2f, square);
            TransitDeck(route, 213, 238, 0, square);
            Enemy2(route, game, player, 201, 1.2f, square, material);
            Cell(route, game, 140, 4.6f, square); Cell(route, game, 185, 4.4f, square);
            Checkpoint(route, game, 2, 220, 0, square);
            Tutorial2(route, game, ui, 150, 2.2f, "LIVE PULSES\nThese shots hurt. Parry from the front, or jump past them. A missed guard needs time to recover.");

            Section2(route, game, 3, 226, "03  SIGNAL GAUNTLET", "Combine Energy Parry, moving platforms and laser timing.");
            Turret(route, game, player, shot, 234, 0, false, square);
            Mover(route, game, 242, 0.6f, 248, 1.6f, 3f, square);
            TransitDeck(route, 252, 262, 2f, square);
            Mover(route, game, 266, 2.6f, 271, 2.6f, 2.8f, square);
            TransitDeck(route, 275, 287, 3.1f, square);
            Laser2(route, game, 282, 3.1f, square);
            TransitDeck(route, 290, 315, 1.2f, square);
            Turret(route, game, player, shot, 305, 1.2f, false, square);
            Mover(route, game, 319, 2f, 319, 2f, 3f, square);
            Mover(route, game, 323.5f, 3.1f, 323.5f, 3.1f, 2.8f, square);
            TransitDeck(route, 329, 350, 2.2f, square);
            Enemy2(route, game, player, 337, 2.2f, square, material);
            Laser2(route, game, 345, 2.2f, square);
            Cell(route, game, 257, 3f, square); Cell(route, game, 324, 4.1f, square);

            Section2(route, game, 4, 353, "04  STORM SPINE", "Short platforms cross the exposed transit spine. Keep your next landing in sight.");
            TransitDeck(route, 353, 366, 1f, square);
            Checkpoint(route, game, 3, 360, 1f, square);
            Mover(route, game, 370, 1.4f, 380.5f, 1.4f, 3.2f, square);
            TransitDeck(route, 385, 399, 2.5f, square);
            Turret(route, game, player, shot, 394, 2.5f, false, square);
            Mover(route, game, 403, 2.5f, 403, 5f, 3f, square, 1.2f);
            TransitDeck(route, 407, 423, 4.6f, square);
            TransitDeck(route, 426, 439, 3.3f, square);
            Mover(route, game, 443, 3.7f, 448, 3.7f, 3f, square);
            TransitDeck(route, 452, 466, 4.4f, square);
            TransitDeck(route, 469, 489, 2.1f, square);
            Laser2(route, game, 480, 2.1f, square);
            Cell(route, game, 414, 5.6f, square); Cell(route, game, 459, 5.4f, square);

            Section2(route, game, 5, 492, "05  RAILWARDEN TERMINAL", "Two BLUE flashes: jump as the second goes out. RED deals damage.");
            TransitDeck(route, 492, 590, 0, square);
            Checkpoint(route, game, 4, 510, 0, square);
            Mover(route, game, 530, 1.4f, 538, 1.4f, 3.2f, square);
            Mover(route, game, 543, 2.5f, 550, 2.5f, 3f, square);
            Cell(route, game, 545, 3.5f, square); Cell(route, game, 575, 1.1f, square);
            var boss = Boss2(route, game, player, shot, square);
            Set(game, "requiredBoss", boss);
            Extraction(route, game, 583, 0, square);
            var extraction = route.Find("Extraction beacon");
            var glow = extraction.Find("Beacon glow");
            if (glow != null) glow.gameObject.SetActive(false);
            Tutorial2(route, game, ui, 515, 0, "THE RAILWARDEN\nParry amber pulses, then strike twice. Two BLUE flashes: jump as the second goes out. RED hurts.");

            ConfigureChapter2UI(ui, parry, boss);
            var backdrop = Group("Transit Placeholder Skyline");
            Block(backdrop, "Storm sky placeholder", new Vector2(280, 4), new Vector2(700, 35), new Color(0.06f, 0.12f, 0.18f), square, -40);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var definition = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignFoundationEditor.DefinitionPath);
            var data = new SerializedObject(definition);
            var level = data.FindProperty("levels").GetArrayElementAtIndex(1);
            level.FindPropertyRelative("scenePath").stringValue = Chapter2Path;
            level.FindPropertyRelative("arrivalPreview").boolValue = false;
            level.FindPropertyRelative("mechanic").stringValue = "Moving platforms and Energy Parry: reflect pulses to expose the Railwarden core.";
            data.ApplyModifiedPropertiesWithoutUndo();
            var build = EditorBuildSettings.scenes.ToList();
            foreach (var entry in build) if (entry.path == "Assets/Scenes/NeonVeilChapter2.unity") entry.enabled = false;
            if (!build.Any(s => s.path == Chapter2Path)) build.Add(new EditorBuildSettingsScene(Chapter2Path, true));
            EditorBuildSettings.scenes = build.ToArray();
            AssetDatabase.SaveAssets();
            EditorApplication.ExecuteMenuItem("File/Save Project");
            Debug.Log("Chapter 2 playable route saved. New art is applied in the next milestone.");
        }

        private static void SetInstructionOpacity(ChapterUI ui)
        {
            var panel = ui.transform.Find("HUD/Tutorial signal");
            if (panel != null) panel.GetComponent<Image>().color = new Color(1, 1, 1, 0.42f);
        }

        private static TransitProjectile CreatePulsePrefab()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefab/Chapter2")) AssetDatabase.CreateFolder("Assets/Prefab", "Chapter2");
            var existing = AssetDatabase.LoadAssetAtPath<TransitProjectile>(ProjectilePath);
            if (existing != null) return existing;
            GameObject obj = new GameObject("Transit pulse", typeof(Rigidbody2D), typeof(CircleCollider2D));
            obj.layer = 2;
            var body = obj.GetComponent<Rigidbody2D>();
            body.gravityScale = 0; body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.freezeRotation = true;
            var collider = obj.GetComponent<CircleCollider2D>(); collider.isTrigger = true; collider.radius = 0.22f;
            Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/SecurityLaserBeam.png");
            var visual = Block(obj.transform, "Pulse art", Vector2.zero, new Vector2(0.18f / art.bounds.size.x, 0.85f / art.bounds.size.y), Copper, art, 18);
            var script = obj.AddComponent<TransitProjectile>(); Set(script, "visual", visual);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, ProjectilePath);
            Object.DestroyImmediate(obj);
            return prefab.GetComponent<TransitProjectile>();
        }

        private static Transform TransitDeck(Transform parent, float left, float right, float top, Sprite square)
        {
            Transform deck = Group($"Transit deck {left:0.#}-{right:0.#}", parent);
            deck.position = new Vector2((left + right) * 0.5f, top);
            BoxCollider2D collider = deck.gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(right - left, 1.8f); collider.offset = new Vector2(0, -0.9f);
            Block(deck, "Transit deck art", new Vector2(0, -0.9f), new Vector2(right - left, 1.8f), new Color(0.28f, 0.4f, 0.49f), square, 2);
            return deck;
        }

        private static void Mover(Transform parent, ChapterGame game, float x1, float y1, float x2, float y2, float width, Sprite square, float speed = 1.8f)
        {
            Transform platform = Group($"Transit mover {x1:0.#}", parent);
            platform.position = new Vector2(x1, y1);
            var body = platform.gameObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = platform.gameObject.AddComponent<BoxCollider2D>(); collider.size = new Vector2(width, 0.28f); collider.offset = Vector2.down * 0.14f;
            Block(platform, "Moving platform art", new Vector2(0, -0.35f), new Vector2(width, 0.7f), Cyan, square, 4);
            Set(platform.gameObject.AddComponent<MovingTransitPlatform>(), "game", game, "start", new Vector2(x1, y1), "end", new Vector2(x2, y2), "speed", speed);
        }

        private static void Turret(Transform parent, ChapterGame game, Subject09Controller player, TransitProjectile shot, float x, float floor, bool training, Sprite square)
        {
            Transform actor = Group(training ? "Practice pulse launcher" : "Transit pulse turret", parent);
            actor.position = new Vector2(x, floor); actor.gameObject.layer = 2;
            var body = actor.gameObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            var collider = actor.gameObject.AddComponent<BoxCollider2D>(); collider.size = new Vector2(1.3f, 1.2f); collider.offset = new Vector2(0, 0.6f);
            var visual = Block(actor, "Turret art", Vector2.up * 0.6f, new Vector2(1.5f, 1.2f), Copper, square, 8);
            var health = actor.gameObject.AddComponent<EnemyHealth>(); Set(health, "bodySprite", visual, "maximumHealth", training ? 3 : 5);
            var turret = actor.gameObject.AddComponent<TransitTurret>(); Set(turret, "game", game, "player", player, "projectilePrefab", shot, "visual", visual, "detectionRange", training ? 22f : 13f);
            var data = new SerializedObject(turret); data.FindProperty("training").boolValue = training; data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform TransitBarrier(Transform parent, string name, float x, float floor, Sprite square)
        {
            var obj = Group(name, parent); obj.position = new Vector2(x, floor);
            var collider = obj.gameObject.AddComponent<BoxCollider2D>(); collider.size = new Vector2(0.3f, 6); collider.offset = Vector2.up * 3;
            var art = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/SecurityLaserBeam.png");
            Block(obj, "Barrier beam", Vector2.up * 3, new Vector2(0.25f / art.bounds.size.x, 6f / art.bounds.size.y), Cyan, art, 6);
            return obj;
        }

        private static RailwardenBoss Boss2(Transform route, ChapterGame game, Subject09Controller player, TransitProjectile shot, Sprite square)
        {
            var actor = Group("The Railwarden", route); actor.position = new Vector2(556, 0); actor.gameObject.layer = 2;
            var body = actor.gameObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            var collider = actor.gameObject.AddComponent<BoxCollider2D>(); collider.size = new Vector2(2.2f, 3.5f); collider.offset = new Vector2(0.4f, 1.75f);
            var sprite = Block(actor, "Railwarden art", Vector2.up * 1.8f, new Vector2(3.8f, 3.6f), Copper, square, 9);
            var health = actor.gameObject.AddComponent<EnemyHealth>(); Set(health, "bodySprite", sprite, "maximumHealth", 18);
            var entry = TransitBarrier(route, "Railwarden entry barrier", 519, 0, square);
            var exit = TransitBarrier(route, "Railwarden exit barrier", 568, 0, square);
            var laserArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/SecurityLaserBeam.png");
            var sweep = Block(route, "Railwarden rail sweep", new Vector2(537, 0.5f), new Vector2(0.45f / laserArt.bounds.size.x, 28f / laserArt.bounds.size.y), Copper, laserArt, 7);
            sweep.transform.localRotation = Quaternion.Euler(0, 0, 90); sweep.enabled = false;
            var boss = actor.gameObject.AddComponent<RailwardenBoss>();
            Set(boss, "game", game, "player", player, "projectilePrefab", shot, "visual", sprite,
                "entryBarrier", entry.GetComponent<Collider2D>(), "exitBarrier", exit.GetComponent<Collider2D>(),
                "entryBeam", entry.GetComponentInChildren<SpriteRenderer>(), "exitBeam", exit.GetComponentInChildren<SpriteRenderer>(), "sweepBeam", sweep);
            return boss;
        }

        private static void Enemy2(Transform route, ChapterGame game, Subject09Controller player, float x, float floor, Sprite square, PhysicsMaterial2D material)
        {
            int child = route.childCount;
            Enemy(route, game, player, x, ChapterEnemy.EnemyKind.Sentinel, square, material);
            route.GetChild(child).position = new Vector2(x, floor + 0.65f);
        }
        private static void Laser2(Transform route, ChapterGame game, float x, float floor, Sprite square)
        {
            int child = route.childCount; Laser(route, game, x, square, 2.6f);
            route.GetChild(child).position = new Vector2(x, floor + 1.6f);
        }
        private static void Section2(Transform route, ChapterGame game, int number, float x, string name, string hint)
        {
            var obj = Group(name, route); obj.position = new Vector2(x, 3.5f);
            var box = obj.gameObject.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1, 14);
            Set(obj.gameObject.AddComponent<ChapterMarker>(), "kind", ChapterMarker.MarkerKind.Section, "game", game, "number", number, "sectionName", name, "instruction", hint);
        }
        private static void Tutorial2(Transform route, ChapterGame game, ChapterUI ui, float x, float floor, string text)
        {
            var obj = Group("Transit tutorial " + x, route); obj.position = new Vector2(x, floor + 2); obj.gameObject.layer = 2;
            var box = obj.gameObject.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(2, 7);
            Set(obj.gameObject.AddComponent<ChapterTutorial>(), "game", game, "ui", ui, "message", text);
        }

        private static void ConfigureChapter2UI(ChapterUI ui, EnergyParry parry, RailwardenBoss boss)
        {
            SetInstructionOpacity(ui);
            Transform root = ui.transform;
            root.Find("Title/Title card/Chapter").GetComponent<Text>().text = "CHAPTER 2  /  SKYLINE TRANSIT";
            root.Find("Title/Title card/Objective").GetComponent<Text>().text = "Complete your objectives, then reach\nthe transit gate.";
            root.Find("Story Intro/Story card/Heading").GetComponent<Text>().text = "SKYLINE TRANSIT";
            root.Find("Story Intro/Story card/Story").GetComponent<Text>().text = "The district gate was only a transfer point.\nBroken elevated railways lead toward the outbreak's source.\n\nSubject 09's cybernetic blade can now reflect energy pulses.\nCross the transit spine and disable the Railwarden to open the route to the core.";
            root.Find("Story Intro/Story card/Enter the Dead District/Label").GetComponent<Text>().text = "Enter Skyline Transit";
            root.Find("Level Complete/Extraction card/Transit link").GetComponent<Text>().text = "Transit secured. The route to the outbreak core is unlocked.";
            var hud = root.Find("HUD");
            Image art = root.Find("HUD/Health panel").GetComponent<Image>();
            var parryCard = CampaignSceneSetup.Card(hud, "Parry status", art, new Vector2(178, 48));
            parryCard.anchorMin = parryCard.anchorMax = new Vector2(0.5f, 1); parryCard.anchoredPosition = new Vector2(0, -103);
            var parryText = CampaignSceneSetup.Text(parryCard, "Parry", "PARRY READY", 14, Vector2.zero, new Vector2(154, 34));
            var bossCard = CampaignSceneSetup.Card(hud, "Railwarden status", art, new Vector2(600, 80));
            bossCard.anchorMin = bossCard.anchorMax = new Vector2(0.5f, 1); bossCard.anchoredPosition = new Vector2(0, -179);
            bossCard.GetComponent<Image>().color = new Color(1, 1, 1, 0.65f);
            var bossText = CampaignSceneSetup.Text(bossCard, "Boss", "", 18, Vector2.zero, new Vector2(530, 65));
            bossCard.gameObject.SetActive(false);
            Set(ui, "parry", parry, "parryLabel", parryText, "boss", boss, "bossPanel", bossCard.gameObject, "bossLabel", bossText);
            var defeat = hud.Find("Vitals/Enemy defeats").GetComponent<Text>(); defeat.fontSize = 14; defeat.resizeTextMaxSize = 14;
        }

        private static RuntimeAnimatorController CreateParryController()
        {
            const string folder = "Assets/Animations/Chapter2";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Animations", "Chapter2");
            string path = folder + "/Subject09Chapter2.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;
            AssetDatabase.CopyAsset("Assets/Animations/Chapter1/Subject09Placeholder.controller", path);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var attack = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Chapter1/Subject09_Attack.anim");
            var clip = new AnimationClip { name = "Subject09_Parry", frameRate = 30 };
            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(attack))
            {
                var keys = AnimationUtility.GetObjectReferenceCurve(attack, binding);
                if (keys.Length > 0) AnimationUtility.SetObjectReferenceCurve(clip, binding, new[] {
                    new ObjectReferenceKeyframe { time = 0, value = keys[0].value }, new ObjectReferenceKeyframe { time = 0.24f, value = keys[0].value } });
            }
            foreach (var binding in AnimationUtility.GetCurveBindings(attack))
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, 0.24f, AnimationUtility.GetEditorCurve(attack, binding).Evaluate(0)));
            AssetDatabase.CreateAsset(clip, folder + "/Subject09_Parry.anim");
            var state = controller.layers[0].stateMachine.AddState("Parry"); state.motion = clip;
            var transition = controller.layers[0].stateMachine.AddAnyStateTransition(state);
            transition.hasExitTime = false; transition.duration = 0.02f; transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.Equals, 8, "Pose");
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}
