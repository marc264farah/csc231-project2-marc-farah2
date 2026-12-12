using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class NeonVeilRouteBonusesSetup
    {
        private const string OwnedRoot = "Authored bonus routes";
        private static readonly string[] Scenes = {
            "Assets/Scenes/NeonVeilChapter1.unity",
            "Assets/Scenes/NeonVeilChapter2_Playable.unity",
            "Assets/Scenes/NeonVeilChapter3.unity"
        };

        [MenuItem("NEON VEIL/Polish/Apply Bonus Routes and Freight Run")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before authoring routes.");
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the open scene before applying bonus routes.");
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string path in Scenes)
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    ApplyCurrentScene();
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
            Debug.Log("Saved three hand-authored bonus routes, distinct bonus pickups and the Skyline freight encounter.");
        }

        public static void ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = SceneManager.GetActiveScene();
            int chapter = Array.IndexOf(Scenes, scene.path);
            if (chapter < 0) throw new InvalidOperationException("Open a playable campaign chapter.");
            var existing = scene.GetRootGameObjects().FirstOrDefault(o => o.name == OwnedRoot);
            if (existing != null) Object.DestroyImmediate(existing);
            var root = new GameObject(OwnedRoot).transform;
            var game = Object.FindAnyObjectByType<ChapterGame>();
            var player = Object.FindAnyObjectByType<Subject09Controller>();
            if (chapter == 0) District(root, game);
            else if (chapter == 1) Transit(root, game, player);
            else Core(root, game);
        }

        private static void District(Transform root, ChapterGame game)
        {
            var art = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Ground/IndustrialDeck_Cooled.png");
            var approach = Deck(root, "Industrial cache approach", 323f, 325f, 1.15f, art);
            SuspendApproach(approach);
            Deck(root, "Industrial dash launch", 325f, 330f, 2.4f, art);
            Deck(root, "Industrial dash cache", 338.5f, 343.5f, 2.4f, art);
            Bonus(root, game, BonusPickup.BonusKind.SpeedBoost, new Vector2(328f, 3.35f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(341.5f, 3.35f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(120f, LandingHeight(120f, 4.5f, root) + .95f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(402.5f, LandingHeight(402.5f, 3f, root) + .95f));
            Hint(root, game, 323.2f, 1f, "OPTIONAL MAINTENANCE CACHE\nJump to the upper deck. Phase across the long gap for a repair kit. Green kits restore health. Blue boots briefly boost running speed.");
        }

        private static void Transit(Transform root, ChapterGame game, Subject09Controller player)
        {
            var art = SpriteNamed("Assets/Sprites/Chapter2/TransitProps.png", "TransitDeck");
            var template = Object.FindObjectsByType<MovingTransitPlatform>().First(p => p.name == "Transit mover 164");
            var optional = Object.Instantiate(template.gameObject, root).GetComponent<MovingTransitPlatform>();
            optional.name = "Optional upper freight lift";
            Set(optional, "game", game, "start", new Vector2(218.5f, 2.2f), "end", new Vector2(224.5f, 3.2f), "speed", 1.6f);
            optional.transform.position = new Vector2(218.5f, 2.2f);
            optional.GetComponent<Rigidbody2D>().position = optional.transform.position;
            RepaintMover(optional, 3.4f);
            Deck(root, "Transit upper supply cache", 228f, 233f, 3.4f, art);
            Bonus(root, game, BonusPickup.BonusKind.SpeedBoost, new Vector2(231.4f, 4.35f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(229.2f, 4.35f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(216.5f, LandingHeight(216.5f, 2.5f, root) + .95f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(386.5f, 3.45f));
            Hint(root, game, 216f, 1f, "OPTIONAL FREIGHT CACHE\nRide the upper lift for supplies. Blue boots boost running speed briefly. Green kits restore health.");

            var cargo = Object.FindObjectsByType<MovingTransitPlatform>().First(p => p.name == "Transit mover 370");
            Set(cargo, "start", new Vector2(369.1f, 1.4f), "end", new Vector2(381.7f, 1.4f), "speed", 2f);
            cargo.transform.position = new Vector2(369.1f, 1.4f);
            cargo.GetComponent<Rigidbody2D>().position = cargo.transform.position;
            RepaintMover(cargo, 6.2f);
            var ride = cargo.GetComponent<FreightRideEncounter>();
            if (ride == null) ride = cargo.gameObject.AddComponent<FreightRideEncounter>();
            Set(ride, "game", game, "player", player);
            var source = Object.FindObjectsByType<CampaignEnemy>().First(e => e.Kind == CampaignEnemy.EnemyKind.Interceptor && e.name == "Interceptor 419");
            var drone = Object.Instantiate(source.gameObject, root).GetComponent<CampaignEnemy>();
            drone.name = "Freight escort Interceptor";
            drone.transform.position = new Vector2(379.8f, 4.35f);
            drone.GetComponent<Rigidbody2D>().position = drone.transform.position;
            Set(drone, "patrolRange", 1.25f);
            Hint(root, game, 364f, 1f, "CARGO DEPARTURE\nStep onto the wide freight deck to start it. Face and parry the Interceptor, then jump onto the far cyan-edged landing.");
        }

        private static void Core(Transform root, ChapterGame game)
        {
            var art = SpriteNamed("Assets/Sprites/Chapter3/CoreProps.png", "CoreDeck");
            Deck(root, "Core optional cache approach", 243f, 247.5f, 5.45f, art, .25f);
            Deck(root, "Core Resonance supply cache", 249.5f, 260f, 7.45f, art, .55f);
            var source = Object.FindObjectsByType<ResonanceSeal>().First(s => s.name == "Alien growth lock 30");
            var seal = Object.Instantiate(source.gameObject, root).GetComponent<ResonanceSeal>();
            seal.name = "Optional supply-cache growth lock";
            seal.transform.position = new Vector2(253f, 7.45f);
            Set(seal, "hideWhenBroken", true);
            foreach (var label in seal.GetComponentsInChildren<TextMesh>(true)) label.gameObject.SetActive(false);
            // This optional seal is deliberately not added to CoreEscape.resonanceSeals.
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(258.6f, 8.4f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(229f, LandingHeight(229f, 3.3f, root) + .95f));
            Bonus(root, game, BonusPickup.BonusKind.Repair, new Vector2(371f, LandingHeight(371f, 3f, root) + .95f));
            Bonus(root, game, BonusPickup.BonusKind.SpeedBoost, new Vector2(332.5f, LandingHeight(332.5f, 3f, root) + .95f));
            Hint(root, game, 242f, 4.2f, "OPTIONAL REPAIR CACHE\nJump across below, or climb and break the growth for a repair kit.");
        }

        private static void Bonus(Transform root, ChapterGame game, BonusPickup.BonusKind kind, Vector2 position)
        {
            var pickup = new GameObject(kind + " supply").AddComponent<BonusPickup>();
            pickup.transform.SetParent(root, false);
            pickup.transform.position = position;
            pickup.gameObject.layer = 2;
            var trigger = pickup.GetComponent<CircleCollider2D>(); trigger.isTrigger = true; trigger.radius = .48f;
            var visualRoot = new GameObject("Supply visual").transform; visualRoot.SetParent(pickup.transform, false);
            var visual = new GameObject("Painted supply cell").AddComponent<SpriteRenderer>(); visual.transform.SetParent(visualRoot, false);
            visual.sprite = kind == BonusPickup.BonusKind.SpeedBoost ? SpriteNamed("Assets/Sprites/UI/Polish/AbilityIcons.png", "Dash") : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Collectibles/EnergyCell_Art.png");
            visual.sortingOrder = 14;
            visual.transform.localScale = Vector3.one * (.8f / visual.sprite.bounds.size.y);
            Color color = kind == BonusPickup.BonusKind.Repair ? new Color(.65f, 1f, .55f) : new Color(.65f, .9f, 1f);
            visual.color = color;
            var glyph = new GameObject("Supply marking").AddComponent<TextMesh>(); glyph.transform.SetParent(visualRoot, false);
            glyph.transform.localPosition = new Vector3(0, .65f, -.01f); glyph.characterSize = .047f; glyph.fontSize = 40; glyph.fontStyle = FontStyle.Bold;
            glyph.anchor = TextAnchor.MiddleCenter; glyph.alignment = TextAlignment.Center;
            glyph.text = kind == BonusPickup.BonusKind.Repair ? "+1" : "SPEED";
            glyph.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            glyph.GetComponent<MeshRenderer>().sharedMaterial = glyph.font.material;
            glyph.color = color; glyph.GetComponent<MeshRenderer>().sortingOrder = 15;
            Set(pickup, "game", game, "kind", (int)kind, "visual", visualRoot, "repairAmount", 1);
        }

        private static Transform Deck(Transform parent, string name, float left, float right, float top, Sprite art, float depth = .9f)
        {
            if (art == null) throw new InvalidOperationException("Missing painted deck art.");
            var deck = new GameObject(name).transform; deck.SetParent(parent, false); deck.position = new Vector2((left + right) * .5f, top);
            var box = deck.gameObject.AddComponent<BoxCollider2D>(); box.size = new Vector2(right - left, depth); box.offset = Vector2.down * (depth * .5f);
            float tileWidth = art.bounds.size.x * depth / art.bounds.size.y;
            int count = Mathf.CeilToInt((right - left) / tileWidth);
            for (int i = 0; i < count; i++)
            {
                float width = Mathf.Min(tileWidth, right - left - i * tileWidth);
                var visual = new GameObject("Painted steel deck " + i).AddComponent<SpriteRenderer>(); visual.transform.SetParent(deck, false);
                visual.sprite = art; visual.color = Color.white; visual.sortingOrder = 3;
                float sx = width / art.bounds.size.x, sy = depth / art.bounds.size.y;
                visual.transform.localScale = new Vector3(sx, sy, 1);
                visual.transform.localPosition = new Vector3(-(right - left) * .5f + i * tileWidth + width * .5f - art.bounds.center.x * sx, -art.bounds.max.y * sy, 0);
            }
            float spacing = (right - left) * .32f;
            float center = (left + right) * .5f;
            bool leftHasFloor = HasFloor(center - spacing, top - depth - .1f, parent, out float leftGround);
            bool rightHasFloor = HasFloor(center + spacing, top - depth - .1f, parent, out float rightGround);
            if (!leftHasFloor || !rightHasFloor) SuspendApproach(deck);
            else SteelSupports(deck, spacing, depth, leftGround, rightGround);
            return deck;
        }

        private static void SteelSupports(Transform deck, float spacing, float deckDepth, float leftGround, float rightGround)
        {
            Sprite art = SpriteNamed("Assets/Sprites/Chapter2/TransitProps.png", "PaintedSuspensionPost");
            const float width = .26f;
            float height = art.bounds.size.y * width / art.bounds.size.x;
            foreach (int side in new[] { -1, 1 })
            {
                float floor = side < 0 ? leftGround : rightGround;
                float length = deck.position.y - deckDepth - floor;
                for (int i = 0; i < Mathf.CeilToInt(length / height); i++)
                {
                    float segment = Mathf.Min(height, length - i * height);
                    var post = new GameObject("Painted metal support " + side + " " + i).AddComponent<SpriteRenderer>(); post.transform.SetParent(deck, false);
                    post.sprite = art; post.color = Color.white; post.sortingOrder = 1;
                    float sx = width / art.bounds.size.x, sy = segment / art.bounds.size.y;
                    post.transform.localScale = new Vector3(sx, sy, 1);
                    post.transform.localPosition = new Vector3(side * spacing - art.bounds.center.x * sx, -deckDepth - i * height - art.bounds.max.y * sy, 0);
                }
            }
        }

        private static void SuspendApproach(Transform deck)
        {
            foreach (var child in deck.Cast<Transform>().Where(c => c.name.StartsWith("Painted metal support") || c.name.StartsWith("Painted overhead hanger")).ToArray())
                Object.DestroyImmediate(child.gameObject);
            Sprite art = SpriteNamed("Assets/Sprites/Chapter2/TransitProps.png", "PaintedSuspensionPost");
            const float width = .26f, length = 22f;
            float height = art.bounds.size.y * width / art.bounds.size.x;
            float spacing = deck.GetComponent<BoxCollider2D>().size.x * .32f;
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < Mathf.CeilToInt(length / height); i++)
                {
                    float segment = Mathf.Min(height, length - i * height);
                    var hanger = new GameObject("Painted overhead hanger " + side + " " + i).AddComponent<SpriteRenderer>();
                    hanger.transform.SetParent(deck, false);
                    hanger.sprite = art; hanger.color = Color.white; hanger.sortingOrder = 2;
                    float sx = width / art.bounds.size.x, sy = segment / art.bounds.size.y;
                    hanger.transform.localScale = new Vector3(sx, sy, 1);
                    hanger.transform.localPosition = new Vector3(side * spacing - art.bounds.center.x * sx, i * height - art.bounds.min.y * sy, 0);
                }
        }

        private static void RepaintMover(MovingTransitPlatform mover, float width)
        {
            mover.GetComponent<BoxCollider2D>().size = new Vector2(width, .28f);
            mover.GetComponent<BoxCollider2D>().offset = Vector2.down * .14f;
            var visual = mover.transform.Find("Moving platform art").GetComponent<SpriteRenderer>();
            visual.sprite = SpriteNamed("Assets/Sprites/Chapter2/TransitProps.png", "FloatingDeck"); visual.color = Color.white;
            float scale = width / visual.sprite.bounds.size.x;
            visual.transform.localScale = Vector3.one * scale;
            visual.transform.localPosition = new Vector3(-visual.sprite.bounds.center.x * scale, -visual.sprite.bounds.max.y * scale, 0);
            float bottom = visual.transform.localPosition.y + visual.sprite.bounds.min.y * scale;
            foreach (var plume in mover.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (plume.name == "Left nozzle thruster") plume.transform.localPosition = new Vector3(-width * .25f, bottom, 0);
                else if (plume.name == "Right nozzle thruster") plume.transform.localPosition = new Vector3(width * .25f, bottom, 0);
            }
            EditorUtility.SetDirty(mover);
        }

        private static bool HasFloor(float x, float below, Transform excluded, out float highest)
        {
            highest = float.NegativeInfinity;
            foreach (var box in Object.FindObjectsByType<BoxCollider2D>())
            {
                if (!box.enabled || !box.gameObject.activeInHierarchy || box.isTrigger || box.transform.IsChildOf(excluded) || box.GetComponent<MovingTransitPlatform>() != null) continue;
                Bounds bounds = box.bounds;
                if (bounds.size.x < 1.5f || bounds.max.y > below || x < bounds.min.x || x > bounds.max.x) continue;
                highest = Mathf.Max(highest, bounds.max.y);
            }
            return !float.IsNegativeInfinity(highest);
        }

        private static float LandingHeight(float x, float below, Transform excluded)
        {
            return HasFloor(x, below, excluded, out float highest) ? highest : 0f;
        }

        private static void Hint(Transform root, ChapterGame game, float x, float floor, string message)
        {
            var signal = new GameObject("Supply route signal " + x).AddComponent<ChapterTutorial>();
            signal.transform.SetParent(root, false); signal.transform.position = new Vector2(x, floor + 1.5f);
            signal.gameObject.layer = 2;
            var trigger = signal.GetComponent<BoxCollider2D>(); trigger.isTrigger = true; trigger.size = new Vector2(1.8f, 4f);
            Set(signal, "game", game, "ui", Object.FindAnyObjectByType<ChapterUI>(), "message", message);
        }

        private static Sprite SpriteNamed(string path, string name)
        {
            var art = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == name);
            if (art == null) throw new InvalidOperationException("Missing sprite " + path + ":" + name);
            return art;
        }

        private static void Set(Object target, params object[] pairs)
        {
            var data = new SerializedObject(target);
            for (int i = 0; i < pairs.Length; i += 2)
            {
                string name = (string)pairs[i]; var field = data.FindProperty(name);
                if (field == null) throw new InvalidOperationException(target.name + " has no field " + name);
                object value = pairs[i + 1];
                if (value is Object reference) field.objectReferenceValue = reference;
                else if (value is bool flag) field.boolValue = flag;
                else if (value is int integer) field.intValue = integer;
                else if (value is float number) field.floatValue = number;
                else if (value is string text) field.stringValue = text;
                else if (value is Vector2 point) field.vector2Value = point;
                else throw new InvalidOperationException("Unsupported value for " + name);
            }
            data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
        }
    }
}
