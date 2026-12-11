using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static partial class NeonVeilChapterBuilder
    {
        private const string CoreArtFolder = "Assets/Sprites/Chapter3";
        private const string CoreMaterials = "Assets/Materials/Chapter3";

        [MenuItem("NEON VEIL/Project 3/Apply Chapter 3 Core Art")]
        public static void ApplyChapter3Art()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != Chapter3Path)
                throw new InvalidOperationException("Open the saved Chapter 3 scene outside Play Mode.");
            ImportTransitAtlas(CoreArtFolder + "/CoreProps.png", 2, 2,
                new[] { "CoreDeck", "CoreLift", "CoreRelay", "OutbreakReactor" },
                new[] { new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 0), new Vector2(.5f, 0) });
            var background = (TextureImporter)AssetImporter.GetAtPath(CoreArtFolder + "/CoreVault.png");
            background.textureType = TextureImporterType.Sprite; background.spriteImportMode = SpriteImportMode.Single;
            background.spritePixelsPerUnit = 100; background.mipmapEnabled = false; background.maxTextureSize = 2048;
            background.npotScale = TextureImporterNPOTScale.None; background.SaveAndReimport();
            if (!AssetDatabase.IsValidFolder(CoreMaterials)) AssetDatabase.CreateFolder("Assets/Materials", "Chapter3");
            var route = GameObject.Find("Outbreak Core - Hand Built Route").transform;
            var deckArt = CoreSprite("CoreDeck");
            foreach (var box in Object.FindObjectsByType<BoxCollider2D>())
            {
                if (!box.name.StartsWith("Core deck ")) continue;
                float width = box.size.x;
                float tileWidth = deckArt.bounds.size.x * 1.8f / deckArt.bounds.size.y;
                int count = Mathf.CeilToInt(width / tileWidth);
                for (int i = 0; i < count; i++)
                {
                    string name = i == 0 ? "Core deck art" : "Core deck extension " + i;
                    var existing = box.transform.Find(name);
                    var renderer = existing != null ? existing.GetComponent<SpriteRenderer>() : Group(name, box.transform).gameObject.AddComponent<SpriteRenderer>();
                    float piece = Mathf.Min(tileWidth, width - i * tileWidth);
                    renderer.sprite = deckArt; renderer.color = Color.white; renderer.sortingOrder = 2;
                    renderer.transform.localPosition = new Vector3(-width / 2 + i * tileWidth + piece / 2, 0, 0);
                    renderer.transform.localScale = new Vector3(piece / deckArt.bounds.size.x, 1.8f / deckArt.bounds.size.y, 1);
                }
            }
            var liftArt = CoreSprite("CoreLift");
            foreach (var platform in Object.FindObjectsByType<MovingTransitPlatform>())
            {
                var renderer = platform.transform.Find("Moving platform art").GetComponent<SpriteRenderer>();
                float width = platform.GetComponent<BoxCollider2D>().size.x;
                float scale = width / liftArt.bounds.size.x;
                renderer.sprite = liftArt; renderer.color = Color.white; renderer.transform.localPosition = Vector3.zero;
                renderer.transform.localScale = Vector3.one * scale;
                float bottom = -liftArt.bounds.size.y * scale;
                Thruster(platform.transform, "Left nozzle thruster", new Vector2(-width * .25f, bottom));
                Thruster(platform.transform, "Right nozzle thruster", new Vector2(width * .25f, bottom));
            }
            foreach (var relay in Object.FindObjectsByType<CorePowerRelay>())
            {
                SetCoreConsole(relay.transform.Find("Relay console art").GetComponent<SpriteRenderer>());
                var burst = Burst(relay.transform, "Relay routing sparks", new Vector2(0, 1.15f), 16, .13f);
                Set(relay, "routingSparks", burst);
            }
            var console = GameObject.Find("Core sealing console").transform;
            var consoleArt = console.Find("Console art").GetComponent<SpriteRenderer>(); SetCoreConsole(consoleArt);
            var reactor = GameObject.Find("Outbreak reactor art").GetComponent<SpriteRenderer>();
            var reactorArt = CoreSprite("OutbreakReactor"); reactor.sprite = reactorArt; reactor.color = Color.white;
            reactor.transform.position = new Vector3(405, 0, 0); reactor.transform.localScale = Vector3.one * (6.6f / reactorArt.bounds.size.y);
            reactor.sortingOrder = -5;
            var escape = Object.FindAnyObjectByType<CoreEscape>();
            Set(escape, "sealingBurst", Burst(route, "Core sealing energy", new Vector2(405, 3.2f), 50, .2f));
            var beamArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/SecurityLaserBeam.png");
            foreach (var laser in Object.FindObjectsByType<SecurityLaser>())
            {
                var renderer = laser.transform.Find("Laser beam").GetComponent<SpriteRenderer>();
                renderer.sprite = beamArt;
                renderer.transform.localScale = new Vector3(.22f / beamArt.bounds.size.x, 3.2f / beamArt.bounds.size.y, 1);
            }
            var extractionGlow = route.Find("Extraction beacon/Beacon glow").GetComponent<SpriteRenderer>();
            var glowArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/EnergyPickupBurst.png");
            extractionGlow.sprite = glowArt; extractionGlow.transform.localScale = Vector3.one * (3.4f / glowArt.bounds.size.y);
            var beams = route.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Barrier beam").ToArray();
            var emitter = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/LaserEmitter.png");
            foreach (var beam in beams)
            {
                var parent = beam.transform.parent;
                if (parent.Find("Containment top emitter") != null) continue;
                float scale = 1.1f / emitter.bounds.size.x;
                Block(parent, "Containment top emitter", Vector2.up * 6, Vector2.one * scale, Color.white, emitter, 8);
                var lower = Block(parent, "Containment bottom emitter", Vector2.zero, Vector2.one * scale, Color.white, emitter, 8);
                lower.transform.localRotation = Quaternion.Euler(0, 0, 180);
            }
            var atmosphere = route.GetComponent<CoreAtmosphere>(); if (atmosphere == null) atmosphere = route.gameObject.AddComponent<CoreAtmosphere>();
            Set(atmosphere, "game", Object.FindAnyObjectByType<ChapterGame>(), "escape", escape, "reactor", reactor, "consoleArt", consoleArt);
            CampaignSceneSetup.ArrayReferences(atmosphere, "doorBeams", beams);
            foreach (float x in new[] { 35f, 117f, 201f, 285f, 369f, 453f, 537f, 621f })
            {
                string name = "Core ceiling fascia " + x;
                if (route.Find(name) != null) continue;
                var ceiling = Group(name, route); ceiling.position = new Vector2(x, 9);
                for (int i = 0; i < 10; i++)
                {
                    var fascia = Block(ceiling, "Ceiling module " + i, new Vector2((i - 4.5f) * 8.4f, 0), new Vector2(8.4f / deckArt.bounds.size.x, 1.5f / deckArt.bounds.size.y), new Color(.4f, .45f, .6f), deckArt, -9);
                    fascia.flipY = true;
                }
            }
            var placeholder = GameObject.Find("Core Placeholder Background"); if (placeholder != null) Object.DestroyImmediate(placeholder);
            var camera = Object.FindAnyObjectByType<FollowCamera2D>().transform;
            var oldRain = camera.Find("Transit rain"); if (oldRain != null) Object.DestroyImmediate(oldRain.gameObject);
            CreateCoreBackground(camera);
            ConfigureCoreEnding(Object.FindAnyObjectByType<ChapterUI>());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }

        private static Sprite CoreSprite(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath(CoreArtFolder + "/CoreProps.png").OfType<Sprite>().First(s => s.name == name);
        }

        private static void SetCoreConsole(SpriteRenderer renderer)
        {
            var sprite = CoreSprite("CoreRelay"); renderer.sprite = sprite; renderer.color = Color.white;
            renderer.transform.localPosition = Vector3.zero; renderer.transform.localScale = Vector3.one * (1.65f / sprite.bounds.size.y);
        }

        private static void CreateCoreBackground(Transform camera)
        {
            if (GameObject.Find("Core Parallax") != null) return;
            var root = Group("Core Parallax");
            var far = Group("Distant containment cathedral", root); var middle = Group("Core haze depth", root); var near = Group("Distant reactor bays", root);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CoreArtFolder + "/CoreVault.png");
            var material = new Material(Shader.Find("Sprites/Default")) { name = "Outbreak vault panorama", mainTexture = texture };
            string materialPath = CoreMaterials + "/CorePanorama.mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (saved == null) AssetDatabase.CreateAsset(material, materialPath); else { Object.DestroyImmediate(material); material = saved; }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(TransitMaterials + "/PanoramaPanel.asset");
            for (int i = 0; i < 7; i++)
            {
                var panel = Group("Core feathered panorama " + i, far); panel.position = new Vector3(-45 + i * 38, 8, 0);
                panel.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = panel.gameObject.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = -40;
            }
            var reactor = CoreSprite("OutbreakReactor");
            foreach (float x in new[] { 45f, 150f, 265f, 380f, 495f })
            {
                var supported = Block(near, "Reactor beyond the haze", new Vector2(x, -2), Vector2.one * (7f / reactor.bounds.size.y), new Color(.5f, .58f, .7f, 1f), reactor, -25);
                NeonVeilScenerySupports.Attach(supported, true);
            }
            root.gameObject.AddComponent<NeonParallax>().Setup(camera, far, middle, near);
            var motes = Group("Core drifting motes", camera).gameObject.AddComponent<ParticleSystem>();
            motes.transform.localPosition = new Vector3(0, 0, 10); motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main; main.loop = true; main.playOnAwake = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3, 5); main.startSpeed = .1f; main.startSize = new ParticleSystem.MinMaxCurve(.04f, .1f);
            main.startColor = new Color(.45f, .65f, 1f, .25f); main.maxParticles = 100;
            var shape = motes.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(28, 13, 0);
            var emission = motes.emission; emission.rateOverTime = 12;
            var velocity = motes.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World; velocity.x = .12f; velocity.y = .08f; velocity.z = 0;
            var rendererMotes = motes.GetComponent<ParticleSystemRenderer>(); rendererMotes.sortingOrder = -10;
            rendererMotes.sharedMaterial = ParticleMaterial("TransitSparks", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/EnergyPickupBurst.png"));
        }

        private static void ConfigureCoreEnding(ChapterUI ui)
        {
            var card = (RectTransform)ui.transform.Find("Level Complete/Extraction card"); card.sizeDelta = new Vector2(820, 690);
            void Position(string name, float y) { ((RectTransform)card.Find(name)).anchoredPosition = new Vector2(0, y); }
            Position("Heading", 248); Position("Run results", 190); Position("Transit link", -56);
            Position("Next chapter", -112); Position("Chapter select", -164); Position("Play again", -216); Position("Quit", -268);
            card.Find("Heading").GetComponent<Text>().text = "THE VEIL IS SEALED";
            card.Find("Heading").GetComponent<Text>().fontSize = 40;
            var story = CampaignSceneSetup.Text(card, "Campaign epilogue", "The core falls silent. Across Veyra-9, the quarantine alarms give way to the first human transmission in weeks.\n\nSubject 09 reaches the evacuation route. His rebuilt body is damaged, but the city still has a chance.\n\nTHE END", 22, new Vector2(0, 66), new Vector2(650, 190));
            story.resizeTextForBestFit = true; story.resizeTextMinSize = 18; story.resizeTextMaxSize = 22;
            var label = card.Find("Transit link").GetComponent<Text>(); label.text = "NEON VEIL  /  CAMPAIGN COMPLETE"; label.fontSize = 18;
        }
    }
}
