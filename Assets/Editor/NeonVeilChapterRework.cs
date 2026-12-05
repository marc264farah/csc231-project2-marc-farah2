using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static partial class NeonVeilChapterBuilder
    {
        private const string ReworkArt = "Assets/Sprites/CampaignRework/";
        [MenuItem("NEON VEIL/Project 3/Apply Chapter 2 and 3 Rework")]
        public static void ApplyChapterRework()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Stop Play Mode and save your scene first.");
            foreach (string name in new[] { "RailGuard", "Interceptor", "CarapaceBrute", "SporeWeaver" })
                ImportTransitAtlas(ReworkArt + name + ".png", 4, 3, Enumerable.Range(0, 12).Select(i => name + "_" + i.ToString("00")).ToArray(), Enumerable.Repeat(new Vector2(.5f, 0), 12).ToArray());
            ImportTransitAtlas(ReworkArt + "CampaignEffects.png", 4, 5, Enumerable.Range(0, 20).Select(i => "Effect_" + i.ToString("00")).ToArray(), Enumerable.Range(0, 20).Select(i => i >= 16 ? new Vector2(0, .5f) : new Vector2(.5f, .5f)).ToArray());
            ImportTransitAtlas(ReworkArt + "CampaignHazards.png", 4, 4, Enumerable.Range(0, 16).Select(i => "Hazard_" + i.ToString("00")).ToArray(), Enumerable.Range(0, 16).Select(i => i >= 12 ? new Vector2(.5f, 1) : i == 2 || i == 3 || i >= 8 ? new Vector2(.5f, 0) : new Vector2(.5f, .5f)).ToArray());
            ConfigureReworkPulse();
            Sprite sidePose = PreservedSidePose();
            ConfigureOverheadClip(sidePose);
            foreach (string path in new[] { ScenePath, Chapter2Path, Chapter3Path })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var player = Object.FindAnyObjectByType<Subject09Controller>();
                ConfigureSideSword(player);
                if (path != ScenePath)
                {
                    var game = Object.FindAnyObjectByType<ChapterGame>();
                    var ui = Object.FindAnyObjectByType<ChapterUI>();
                    Set(Object.FindAnyObjectByType<FollowCamera2D>(), "minimumY", -4f, "offset", new Vector2(3f, .7f));
                    Object.FindAnyObjectByType<Camera>().orthographicSize = 6.5f;
                    foreach (var enemy in Object.FindObjectsByType<ChapterEnemy>()) enemy.gameObject.SetActive(false);
                    foreach (var laser in Object.FindObjectsByType<SecurityLaser>()) laser.gameObject.SetActive(false);
                    if (path == Chapter2Path) ConfigureTransitRework(game, player, ui);
                    else ConfigureCoreRework(game, player, ui);
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/Settings/NeonVeilCampaign.asset");
            var data = new SerializedObject(campaign);
            data.FindProperty("levels").GetArrayElementAtIndex(1).FindPropertyRelative("mechanic").stringValue = "Energy Parry, moving transit platforms, Rail Guards and Interceptors.";
            data.FindProperty("levels").GetArrayElementAtIndex(2).FindPropertyRelative("mechanic").stringValue = "Resonance Break: shatter alien locks and expose Brute armor, then escape the sealed core.";
            data.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Chapter2Path);
        }

        private static Sprite[] ReworkFrames(string name) => AssetDatabase.LoadAllAssetsAtPath(ReworkArt + name + ".png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
        private static Transform ReworkGroup(string name, Transform parent = null)
        {
            var found = parent != null ? parent.Find(name) : GameObject.Find(name)?.transform;
            return found != null ? found : Group(name, parent);
        }
        private static SpriteRenderer ReworkVisual(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, int order = 10)
        {
            var child = ReworkGroup(name, parent); var visual = child.GetComponent<SpriteRenderer>();
            if (visual == null) visual = child.gameObject.AddComponent<SpriteRenderer>();
            visual.sprite = sprite; visual.color = Color.white; visual.sortingOrder = order;
            child.localPosition = position; child.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            return visual;
        }
        private static void ConfigureReworkPulse()
        {
            var root = PrefabUtility.LoadPrefabContents(ProjectilePath);
            try
            {
                var pulse = root.GetComponent<TransitProjectile>(); var visual = root.GetComponentInChildren<SpriteRenderer>(); var frames = ReworkFrames("CampaignEffects").Take(4).ToArray();
                visual.sprite = frames[0]; visual.color = Color.white; visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = new Vector3(1f / frames[0].bounds.size.x, .32f / frames[0].bounds.size.y, 1);
                CampaignSceneSetup.ArrayReferences(pulse, "animationFrames", frames); PrefabUtility.SaveAsPrefabAsset(root, ProjectilePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static CampaignEnemy NewEnemy(Transform root, ChapterGame game, Subject09Controller player, CampaignEnemy.EnemyKind kind, float x, float floor, bool shield = false)
        {
            string atlas = kind == CampaignEnemy.EnemyKind.RailGuard ? "RailGuard" : kind == CampaignEnemy.EnemyKind.Interceptor ? "Interceptor" : kind == CampaignEnemy.EnemyKind.CarapaceBrute ? "CarapaceBrute" : "SporeWeaver";
            var actor = ReworkGroup(atlas + " " + x, root); actor.position = new Vector2(x, floor); actor.gameObject.layer = 2;
            var body = actor.GetComponent<Rigidbody2D>(); if (body == null) body = actor.gameObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            var collider = actor.GetComponent<BoxCollider2D>(); if (collider == null) collider = actor.gameObject.AddComponent<BoxCollider2D>();
            bool drone = kind == CampaignEnemy.EnemyKind.Interceptor, weaver = kind == CampaignEnemy.EnemyKind.SporeWeaver;
            float height = drone ? 1.05f : weaver ? 1.8f : kind == CampaignEnemy.EnemyKind.CarapaceBrute ? 2.5f : 2f;
            var frames = ReworkFrames(atlas); float width = frames[0].bounds.size.x * height / frames[0].bounds.size.y;
            var visual = ReworkVisual(actor, "Painted enemy", frames[0], Vector2.zero, new Vector2(width, height));
            collider.size = new Vector2(drone || weaver ? 1.2f : .95f, drone ? .7f : weaver ? 1.5f : 1.9f); collider.offset = new Vector2(0, collider.size.y * .5f);
            var health = actor.GetComponent<EnemyHealth>(); if (health == null) health = actor.gameObject.AddComponent<EnemyHealth>();
            Set(health, "bodySprite", visual, "maximumHealth", kind == CampaignEnemy.EnemyKind.CarapaceBrute ? 5 : drone ? 4 : 3);
            var enemy = actor.GetComponent<CampaignEnemy>(); if (enemy == null) enemy = actor.gameObject.AddComponent<CampaignEnemy>();
            Set(enemy, "game", game, "player", player, "visual", visual, "kind", (int)kind, "reflectionOnly", shield, "patrolRange", 1.6f, "speed", kind == CampaignEnemy.EnemyKind.CarapaceBrute ? 1.25f : 1.8f, "projectile", AssetDatabase.LoadAssetAtPath<TransitProjectile>(ProjectilePath));
            CampaignSceneSetup.ArrayReferences(enemy, "frames", frames);
            CampaignSceneSetup.ArrayReferences(enemy, "shotFrames", ReworkFrames("CampaignEffects").Skip(weaver ? 8 : 0).Take(4).ToArray());
            if (shield) CoreLabel(actor, "Parry instruction", "SHIELDED SPORE WEAVER\nPARRY ITS GLOB", new Vector2(0, height + .6f));
            return enemy;
        }
        private static void NewHazard(Transform root, ChapterGame game, Subject09Controller player, ChapterHazard.HazardKind kind, float x, float floor)
        {
            var actor = ReworkGroup(kind + " " + x, root); actor.position = new Vector2(x, floor);
            var props = ReworkFrames("CampaignHazards"); Sprite[] frames;
            Vector2 position, size;
            if (kind == ChapterHazard.HazardKind.FreightPress) { frames = new[] { props[0] }; position = new Vector2(0, 3.4f); size = new Vector2(1.6f, 1.6f); ReworkVisual(actor, "Piston housing", props[1], new Vector2(0, 4.2f), new Vector2(1.6f, 2)); }
            else if (kind == ChapterHazard.HazardKind.RailSaw) { frames = props.Skip(4).Take(4).ToArray(); position = new Vector2(0, .55f); size = new Vector2(1.05f, 1.05f); }
            else if (kind == ChapterHazard.HazardKind.SporeVent) { frames = props.Skip(8).Take(4).ToArray(); position = Vector2.zero; size = new Vector2(1.6f, .8f); }
            else { frames = props.Skip(12).Take(4).ToArray(); position = new Vector2(0, 3.8f); size = new Vector2(1.2f, 1f); }
            var visual = ReworkVisual(actor, "Painted hazard", frames[0], position, size, 7);
            var script = actor.GetComponent<ChapterHazard>(); if (script == null) script = actor.gameObject.AddComponent<ChapterHazard>();
            Set(script, "game", game, "player", player, "kind", (int)kind, "visual", visual, "phaseOffset", Mathf.Repeat(x * .13f, 1.2f));
            CampaignSceneSetup.ArrayReferences(script, "frames", frames);
            if (kind == ChapterHazard.HazardKind.SporeVent)
            {
                var cloud = ReworkVisual(actor, "Painted spore cloud", ReworkFrames("CampaignEffects")[10], new Vector2(0, .9f), new Vector2(2.1f, 1.7f), 8); cloud.enabled = false; Set(script, "cloud", cloud);
            }
        }
        private static void SetChapterMusic(string filename)
        {
            var audio = new SerializedObject(Object.FindAnyObjectByType<NeonAudio>()); var source = (AudioSource)audio.FindProperty("music").objectReferenceValue;
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/CampaignRework/" + filename); if (source.clip == null) throw new InvalidOperationException("Missing new chapter music: " + filename);
            source.loop = true; EditorUtility.SetDirty(source);
        }
        private static void ConfigureTransitRework(ChapterGame game, Subject09Controller player, ChapterUI ui)
        {
            var root = ReworkGroup("Transit encounters reworked");
            foreach (float x in new[] { 69f, 201f, 337f, 480f }) NewEnemy(root, game, player, CampaignEnemy.EnemyKind.RailGuard, x, x == 69 || x == 201 ? 1.2f : x == 337 ? 2.2f : 2.1f);
            NewEnemy(root, game, player, CampaignEnemy.EnemyKind.Interceptor, 142, 4f); NewEnemy(root, game, player, CampaignEnemy.EnemyKind.Interceptor, 305, 1.7f); NewEnemy(root, game, player, CampaignEnemy.EnemyKind.Interceptor, 419, 5.1f);
            NewHazard(root, game, player, ChapterHazard.HazardKind.FreightPress, 297, 1.2f); NewHazard(root, game, player, ChapterHazard.HazardKind.FreightPress, 430, 3.3f);
            NewHazard(root, game, player, ChapterHazard.HazardKind.RailSaw, 281, 3.1f); NewHazard(root, game, player, ChapterHazard.HazardKind.RailSaw, 343, 2.2f); NewHazard(root, game, player, ChapterHazard.HazardKind.RailSaw, 475, 2.1f);
            var sweep = GameObject.Find("Railwarden rail sweep").GetComponent<SpriteRenderer>(); var frames = ReworkFrames("CampaignEffects").Skip(4).Take(4).ToArray();
            sweep.sprite = frames[0]; sweep.transform.rotation = Quaternion.identity; sweep.transform.localScale = new Vector3(43 / frames[0].bounds.size.x, .45f / frames[0].bounds.size.y, 1);
            var animated = sweep.GetComponent<AnimatedWorldSprite>(); if (animated == null) animated = sweep.gameObject.AddComponent<AnimatedWorldSprite>(); CampaignSceneSetup.ArrayReferences(animated, "frames", frames);
            foreach (var beam in Object.FindObjectsByType<SpriteRenderer>().Where(s => s.name == "Barrier beam"))
            {
                float height = beam.bounds.size.y; beam.sprite = frames[0]; beam.transform.localRotation = Quaternion.Euler(0, 0, 90); beam.transform.localScale = new Vector3(height / frames[0].bounds.size.x, .2f / frames[0].bounds.size.y, 1);
                var animation = beam.GetComponent<AnimatedWorldSprite>(); if (animation == null) animation = beam.gameObject.AddComponent<AnimatedWorldSprite>(); CampaignSceneSetup.ArrayReferences(animation, "frames", frames);
            }
            foreach (var marker in Object.FindObjectsByType<ChapterMarker>())
            {
                var data = new SerializedObject(marker); var text = data.FindProperty("instruction"); if (text.stringValue.Contains("laser timing")) { text.stringValue = "Time the freight presses and jump the rail saws. Parry incoming pulses."; data.ApplyModifiedPropertiesWithoutUndo(); }
            }
            Tutorial2(root, game, ui, 64, 1.2f, "RAIL GUARD\nWatch its baton draw back. Stay outside the swing, then use your longer blade.");
            Tutorial2(root, game, ui, 137, 3.5f, "INTERCEPTOR DRONE\nIts amber charge warns of a shot. Face it and parry the pulse.");
            Tutorial2(root, game, ui, 275, 3.1f, "RAIL SAWS AND FREIGHT PRESSES\nJump the saw shuttle. Amber metal warns that a press is about to slam.");
            SetChapterMusic("PonderingTheCosmos.mp3");
        }
        private static ResonanceSeal NewSeal(Transform root, ChapterGame game, float x, float floor)
        {
            var actor = ReworkGroup("Alien growth lock " + x, root); actor.position = new Vector2(x, floor);
            var collider = actor.GetComponent<BoxCollider2D>(); if (collider == null) collider = actor.gameObject.AddComponent<BoxCollider2D>(); collider.size = new Vector2(1.1f, 4.8f); collider.offset = Vector2.up * 2.4f;
            var art = ReworkFrames("CampaignHazards"); var visual = ReworkVisual(actor, "Alien lock art", art[2], Vector2.zero, new Vector2(1.7f, 4.8f), 6);
            var label = actor.Find("Alien lock instruction")?.GetComponent<TextMesh>(); if (label == null) { CoreLabel(actor, "Alien lock instruction", "HOLD E, THEN RELEASE\nRESONANCE BREAK", new Vector2(0, 5.2f)); label = actor.Find("Alien lock instruction").GetComponent<TextMesh>(); }
            var seal = actor.GetComponent<ResonanceSeal>(); if (seal == null) seal = actor.gameObject.AddComponent<ResonanceSeal>();
            Set(seal, "game", game, "barrier", collider, "visual", visual, "brokenArt", art[3], "label", label); return seal;
        }
        private static void ConfigureCoreRework(ChapterGame game, Subject09Controller player, ChapterUI ui)
        {
            var root = ReworkGroup("Core encounters reworked");
            foreach (var turret in Object.FindObjectsByType<TransitTurret>()) turret.gameObject.SetActive(false);
            foreach (var relay in Object.FindObjectsByType<CorePowerRelay>()) relay.gameObject.SetActive(false);
            foreach (string door in new[] { "Intake power bulkhead", "Spine power bulkhead", "Core power bulkhead" }) GameObject.Find(door)?.SetActive(false);
            var router = Object.FindAnyObjectByType<CorePowerRouter>(); if (router != null) router.enabled = false;
            foreach (var lift in Object.FindObjectsByType<MovingTransitPlatform>()) lift.SetPowered(true);
            var seals = new[] { NewSeal(root, game, 30, 0), NewSeal(root, game, 173, 1.2f), NewSeal(root, game, 343, 2.8f) };
            NewEnemy(root, game, player, CampaignEnemy.EnemyKind.CarapaceBrute, 103, 1); NewEnemy(root, game, player, CampaignEnemy.EnemyKind.CarapaceBrute, 164, 1.2f); NewEnemy(root, game, player, CampaignEnemy.EnemyKind.CarapaceBrute, 304, 1.6f);
            NewEnemy(root, game, player, CampaignEnemy.EnemyKind.SporeWeaver, 146, 3.2f); NewEnemy(root, game, player, CampaignEnemy.EnemyKind.SporeWeaver, 225, 1.6f); NewEnemy(root, game, player, CampaignEnemy.EnemyKind.SporeWeaver, 285, 3.6f); NewEnemy(root, game, player, CampaignEnemy.EnemyKind.SporeWeaver, 368, 1.9f);
            var first = NewEnemy(root, game, player, CampaignEnemy.EnemyKind.CarapaceBrute, 470, 2.2f);
            var second = NewEnemy(root, game, player, CampaignEnemy.EnemyKind.SporeWeaver, 588, .5f);
            var last = NewEnemy(root, game, player, CampaignEnemy.EnemyKind.SporeWeaver, 612, .5f, true);
            var core = Object.FindAnyObjectByType<CoreEscape>(); CampaignSceneSetup.ArrayReferences(core, "resonanceSeals", seals); CampaignSceneSetup.ArrayReferences(core, "exitGuards", new[] { first, second, last }.Select(e => e.GetComponent<EnemyHealth>()).ToArray());
            Set(core, "escapeTime", 95f);
            NewHazard(root, game, player, ChapterHazard.HazardKind.SporeVent, 72, 1.1f); NewHazard(root, game, player, ChapterHazard.HazardKind.SporeVent, 200, 2.3f); NewHazard(root, game, player, ChapterHazard.HazardKind.SporeVent, 278, 3.1f); NewHazard(root, game, player, ChapterHazard.HazardKind.SporeVent, 487, 1f);
            NewHazard(root, game, player, ChapterHazard.HazardKind.CeilingTendril, 131, 1.6f); NewHazard(root, game, player, ChapterHazard.HazardKind.CeilingTendril, 362, 1.4f); NewHazard(root, game, player, ChapterHazard.HazardKind.CeilingTendril, 552, 2.8f);
            var ability = player.GetComponent<ResonanceBreak>(); if (ability == null) ability = player.gameObject.AddComponent<ResonanceBreak>();
            var burst = ReworkVisual(player.transform, "Resonance wave", ReworkFrames("CampaignEffects")[12], Vector2.zero, Vector2.one, 18); burst.enabled = false;
            Set(ability, "game", game, "core", core, "inputActions", AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(InputPath), "chargeArt", burst);
            CampaignSceneSetup.ArrayReferences(ability, "burstFrames", ReworkFrames("CampaignEffects").Skip(12).Take(4).ToArray());
            var parryCard = ui.transform.Find("HUD/Parry status"); var card = ui.transform.Find("HUD/Resonance status") as RectTransform;
            if (card == null) { card = (RectTransform)Object.Instantiate(parryCard, parryCard.parent); card.name = "Resonance status"; }
            card.anchoredPosition = ((RectTransform)parryCard).anchoredPosition + Vector2.down * 50;
            var label = card.GetComponentInChildren<Text>(); label.text = "BREAK [HOLD E] READY"; label.fontSize = 14;
            Set(ui, "resonance", ability, "resonanceLabel", label);
            var responsive = ui.GetComponent<ResponsiveInterface>(); var headerData = new SerializedObject(responsive).FindProperty("headerPanels"); var headers = Enumerable.Range(0, headerData.arraySize).Select(i => headerData.GetArrayElementAtIndex(i).objectReferenceValue).ToList(); if (!headers.Contains(card)) headers.Add(card); CampaignSceneSetup.ArrayReferences(responsive, "headerPanels", headers.ToArray());
            Set(game, "initialInstruction", "Hold E to charge Resonance Break, then release near the alien lock.");
            foreach (var tutorial in Object.FindObjectsByType<ChapterTutorial>())
            {
                var data = new SerializedObject(tutorial); string text = data.FindProperty("message").stringValue;
                if (text.ToLowerInvariant().Contains("power") || text.ToLowerInvariant().Contains("relay")) Set(tutorial, "message", "RESONANCE BREAK - HOLD E, THEN RELEASE\nShatter alien locks. Expose Brute armor with the wave, then strike its chest.");
                else if (text.Contains("85 second")) Set(tutorial, "message", "FINAL CHALLENGE\nPress E at the core after breaking all three locks. Escape in 95 seconds. Jump, Phase Strike, break armor and parry the shielded Weaver.");
            }
            foreach (var marker in Object.FindObjectsByType<ChapterMarker>())
            {
                var data = new SerializedObject(marker); var text = data.FindProperty("instruction");
                if (text.stringValue.ToLowerInvariant().Contains("relay") || text.stringValue.ToLowerInvariant().Contains("power")) { text.stringValue = "Shatter alien locks with a charged Resonance Break. Watch spores and ceiling tendrils."; data.ApplyModifiedPropertiesWithoutUndo(); }
            }
            foreach (var text in ui.transform.Find("Story Intro").GetComponentsInChildren<Text>(true))
                if (text.text.Length > 150) text.text = "Beyond the transit line, the outbreak core is still alive. Its growth has sealed the evacuation route.\n\nYour cybernetic arm can release a charged Resonance Break. Hold E, then release to shatter three alien locks and expose armored Brutes.\n\nSeal the core, then fight your way out before the evacuation window closes.";
            Tutorial2(root, game, ui, 6, 0, "RESONANCE BREAK\nHold E until fully charged, then release beside the alien lock. This first stretch is safe.");
            Tutorial2(root, game, ui, 94, 2.2f, "CARAPACE BRUTE\nIts armor blocks ordinary strikes. Release a charged Resonance Break nearby, then slash the exposed chest.");
            Tutorial2(root, game, ui, 122, 1.6f, "LIVING TRAPS\nSpore pods swell before releasing a cloud. Hanging tendrils uncurl before striking downward.");
            Tutorial2(root, game, ui, 139, 2.7f, "SPORE WEAVER\nIts glowing sac warns of a glob. Parry from the front to send the spore back.");
            SetChapterMusic("SpaceGraveyard.mp3");
        }
        private static Sprite PreservedSidePose()
        {
            string path = "Assets/Sprites/Characters/Subject09_SlashRebuilt.png";
            var factory = new SpriteDataProviderFactories(); factory.Init(); var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects().ToList();
            if (!rects.Any(r => r.name == "Subject09_SideStrikePreserved"))
            {
                var original = rects.First(r => r.name == "Subject09_SlashRebuilt_2");
                float height = original.rect.height * .79f;
                rects.Add(new SpriteRect { name = "Subject09_SideStrikePreserved", spriteID = GUID.Generate(), rect = new Rect(original.rect.x, original.rect.y, original.rect.width, height), alignment = SpriteAlignment.Custom, pivot = new Vector2(.5f, original.rect.height * .5f / height) });
                provider.SetSpriteRects(rects.ToArray()); provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID))); provider.Apply(); importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s => s.name == "Subject09_SideStrikePreserved");
        }
        private static void ConfigureOverheadClip(Sprite unused = null)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Chapter1/Subject09_Attack.anim");
            var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).First(b => b.propertyName == "m_Sprite");
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Characters/Subject09_SlashRebuilt.png").OfType<Sprite>().Where(s => s.name.StartsWith("Subject09_SlashRebuilt_")).OrderBy(s => s.name).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, new[] {
                new ObjectReferenceKeyframe { time = 0, value = sprites[0] }, new ObjectReferenceKeyframe { time = .08f, value = sprites[1] },
                new ObjectReferenceKeyframe { time = .16f, value = sprites[2] }, new ObjectReferenceKeyframe { time = .24f, value = sprites[3] },
                new ObjectReferenceKeyframe { time = .32f, value = sprites[0] } });
            var height = AnimationUtility.GetCurveBindings(clip).First(b => b.path == "Pose" && b.propertyName == "m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(clip, height, new AnimationCurve(new Keyframe(0, .34f), new Keyframe(.08f, .32f), new Keyframe(.16f, .16f), new Keyframe(.24f, .16f), new Keyframe(.32f, .34f)));
            EditorUtility.SetDirty(clip);
        }
        private static void ConfigureSideSword(Subject09Controller player)
        {
            var combat = player.GetComponent<Subject09Combat>(); Set(combat, "bladeReach", 3.4f);
            var slash = player.GetComponent<SideSwordSlash>(); if (slash == null) slash = player.gameObject.AddComponent<SideSwordSlash>();
            var frames = ReworkFrames("CampaignEffects").Skip(16).Take(4).ToArray();
            var blade = ReworkVisual(player.transform, "Long horizontal energy blade", frames[0], Vector2.zero, new Vector2(2.8f, .7f), 20); blade.enabled = false;
            Set(slash, "player", player, "combat", combat, "blade", blade); CampaignSceneSetup.ArrayReferences(slash, "frames", frames);
        }
    }
}
