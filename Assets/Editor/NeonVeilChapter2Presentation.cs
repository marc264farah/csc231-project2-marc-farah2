using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static partial class NeonVeilChapterBuilder
    {
        private const string TransitArtFolder = "Assets/Sprites/Chapter2";
        private const string TransitMaterials = "Assets/Materials/Chapter2";

        [MenuItem("NEON VEIL/Project 3/Apply Chapter 2 Transit Art")]
        public static void ApplyChapter2Art()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != Chapter2Path) throw new InvalidOperationException("Open the playable Chapter 2 scene.");
            ImportTransitAtlas(TransitArtFolder + "/TransitProps.png", 2, 2,
                new[] { "TransitDeck", "PulseTurret", "FloatingDeck", "TransitGantry" },
                new[] { new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0.5f, 0) });
            ImportTransitAtlas(TransitArtFolder + "/Railwarden.png", 3, 2,
                Enumerable.Range(0, 6).Select(i => "Railwarden_" + i).ToArray(), Enumerable.Repeat(new Vector2(0.5f, 0), 6).ToArray());
            ImportTransitSky();
            if (!AssetDatabase.IsValidFolder(TransitMaterials)) AssetDatabase.CreateFolder("Assets/Materials", "Chapter2");
            Sprite deckArt = TransitSprite("TransitDeck");
            Sprite movingArt = TransitSprite("FloatingDeck");
            foreach (Transform obj in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)))
            {
                if (obj.name.StartsWith("Transit deck ") && obj.GetComponent<BoxCollider2D>() != null)
                {
                    float width = obj.GetComponent<BoxCollider2D>().size.x;
                    float height = 1.8f;
                    float tileWidth = deckArt.bounds.size.x * height / deckArt.bounds.size.y;
                    int count = Mathf.CeilToInt(width / tileWidth);
                    for (int tile = 0; tile < count; tile++)
                    {
                        string name = tile == 0 ? "Transit deck art" : "Deck extension " + tile;
                        Transform child = obj.Find(name);
                        SpriteRenderer renderer = child != null ? child.GetComponent<SpriteRenderer>() : Group(name, obj).gameObject.AddComponent<SpriteRenderer>();
                        float piece = Mathf.Min(tileWidth, width - tile * tileWidth);
                        renderer.sprite = deckArt; renderer.color = Color.white; renderer.sortingOrder = 2;
                        renderer.drawMode = SpriteDrawMode.Simple;
                        renderer.transform.localPosition = new Vector3(-width * 0.5f + tile * tileWidth + piece * 0.5f, 0, 0);
                        renderer.transform.localScale = new Vector3(piece / deckArt.bounds.size.x, height / deckArt.bounds.size.y, 1);
                    }
                }
            }
            foreach (var platform in Object.FindObjectsByType<MovingTransitPlatform>())
            {
                var renderer = platform.transform.Find("Moving platform art").GetComponent<SpriteRenderer>();
                float width = platform.GetComponent<BoxCollider2D>().size.x;
                float scale = width / movingArt.bounds.size.x;
                renderer.sprite = movingArt; renderer.color = Color.white;
                renderer.transform.localPosition = Vector3.zero; renderer.transform.localScale = Vector3.one * scale;
                float bottom = -movingArt.bounds.size.y * scale;
                Thruster(platform.transform, "Left nozzle thruster", new Vector2(-width * 0.25f, bottom));
                Thruster(platform.transform, "Right nozzle thruster", new Vector2(width * 0.25f, bottom));
            }
            Sprite turretArt = TransitSprite("PulseTurret");
            foreach (var turret in Object.FindObjectsByType<TransitTurret>())
            {
                var renderer = turret.transform.Find("Turret art").GetComponent<SpriteRenderer>();
                renderer.sprite = turretArt; renderer.color = Color.white;
                renderer.transform.localPosition = Vector3.zero;
                renderer.transform.localScale = Vector3.one * (1.35f / turretArt.bounds.size.y);
            }
            var boss = Object.FindAnyObjectByType<RailwardenBoss>();
            var bossRenderer = boss.transform.Find("Railwarden art").GetComponent<SpriteRenderer>();
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(TransitArtFolder + "/Railwarden.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
            bossRenderer.sprite = frames[0]; bossRenderer.transform.localPosition = Vector3.zero;
            bossRenderer.transform.localScale = Vector3.one; bossRenderer.color = Color.white;
            CampaignSceneSetup.ArrayReferences(boss, "frames", frames);
            var parry = Object.FindAnyObjectByType<EnergyParry>();
            var sparks = Burst(parry.transform.Find("Visual"), "Parry reflection sparks", new Vector2(0.9f, 0.2f), 14, 0.16f);
            Set(parry, "reflectionSparks", sparks);
            var defeat = Burst(boss.transform, "Railwarden core sparks", new Vector2(0.4f, 1.9f), 36, 0.35f);
            Set(boss, "defeatSparks", defeat);
            var sweep = GameObject.Find("Railwarden rail sweep").GetComponent<SpriteRenderer>();
            var beamArt = sweep.sprite;
            sweep.transform.position = new Vector3(544.5f, 0.5f, 0);
            sweep.transform.localScale = new Vector3(0.45f / beamArt.bounds.size.x, 43f / beamArt.bounds.size.y, 1);
            var placeholder = scene.GetRootGameObjects().FirstOrDefault(o => o.name == "Transit Placeholder Skyline");
            if (placeholder != null) Object.DestroyImmediate(placeholder);
            CreateTransitBackground(Object.FindAnyObjectByType<FollowCamera2D>().transform);
            var audio = Object.FindAnyObjectByType<NeonAudio>();
            Set(audio, "parry", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/Polished/Phase_Forcefield.ogg"),
                "shot", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/Polished/Attack_Energy.ogg"),
                "bossDefeat", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/Polished/Death_SuitShutdown.wav"));
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets(); EditorApplication.ExecuteMenuItem("File/Save Project");
        }

        private static Sprite TransitSprite(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath(TransitArtFolder + "/TransitProps.png").OfType<Sprite>().First(s => s.name == name);
        }

        private static void ImportTransitSky()
        {
            string path = TransitArtFolder + "/TransitSkyline.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false; importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static void ImportTransitAtlas(string path, int columns, int rows, string[] names, Vector2[] pivots)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new IOException("Missing generated art: " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 120;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.isReadable = true; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Color32[] pixels = texture.GetPixels32();
            int cellWidth = texture.width / columns, cellHeight = texture.height / rows;
            var factories = new SpriteDataProviderFactories(); factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var previousRects = provider.GetSpriteRects();
            var metadata = new SpriteRect[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int left = (i % columns) * cellWidth;
                int bottom = texture.height - (i / columns + 1) * cellHeight;
                int minX = left + cellWidth, maxX = left, minY = bottom + cellHeight, maxY = bottom;
                for (int y = bottom; y < bottom + cellHeight; y++)
                    for (int x = left; x < left + cellWidth; x++)
                        if (pixels[y * texture.width + x].a > 20)
                        { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
                var previous = previousRects.FirstOrDefault(r => r.name == names[i]);
                metadata[i] = new SpriteRect { name = names[i], spriteID = previous != null ? previous.spriteID : GUID.Generate(), rect = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1),
                    alignment = SpriteAlignment.Custom, pivot = pivots[i] };
            }
            // This changes sprite slicing metadata only; generated image pixels are preserved.
            // Keep the painted steel support slice when refreshing the four main props.
            var imported = metadata.Concat(previousRects.Where(r => r.name == "PaintedSuspensionPost")).ToArray();
            provider.SetSpriteRects(imported);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(imported.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static Material ParticleMaterial(string name, Sprite sprite)
        {
            string path = TransitMaterials + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Sprites/Default")) { name = name, mainTexture = sprite.texture };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Thruster(Transform platform, string name, Vector2 nozzle)
        {
            if (platform.Find(name) != null) return;
            var obj = Group(name, platform); obj.localPosition = nozzle + Vector2.down * 0.07f;
            var particles = obj.gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true; main.playOnAwake = true; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f); main.startSpeed = 0;
            main.startSize3D = true; main.startSizeX = new ParticleSystem.MinMaxCurve(0.15f, 0.22f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.45f, 0.65f); main.startSizeZ = 1;
            main.startColor = new Color(0.5f, 0.9f, 1, 0.75f); main.maxParticles = 40;
            var shape = particles.shape; shape.enabled = false;
            var emission = particles.emission; emission.rateOverTime = 22;
            var velocity = particles.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f); velocity.y = new ParticleSystem.MinMaxCurve(-1.3f, -1.3f); velocity.z = new ParticleSystem.MinMaxCurve(0, 0);
            var color = particles.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] {new GradientColorKey(Color.white, 0),new GradientColorKey(Color.cyan,1)}, new[] {new GradientAlphaKey(0.8f,0),new GradientAlphaKey(0,1)}); color.color = gradient;
            var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sortingOrder = 5;
            var art = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/PlatformThrusterPlume.png");
            renderer.sharedMaterial = ParticleMaterial("TransitThruster", art);
        }

        private static ParticleSystem Burst(Transform parent, string name, Vector2 position, int count, float size)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing.GetComponent<ParticleSystem>();
            var obj = Group(name, parent); obj.localPosition = position;
            var particles = obj.gameObject.AddComponent<ParticleSystem>(); particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main; main.loop = false; main.playOnAwake = false; main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size); main.startColor = new Color(0.55f, 0.95f, 1);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 60;
            var emission = particles.emission; emission.rateOverTime = 0; emission.SetBursts(new[] {new ParticleSystem.Burst(0, (short)count)});
            var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.16f;
            var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sortingOrder = 18;
            renderer.sharedMaterial = ParticleMaterial("TransitSparks", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/EnergyPickupBurst.png"));
            return particles;
        }

        private static void CreateTransitBackground(Transform camera)
        {
            if (GameObject.Find("Transit Parallax") != null) return;
            var root = Group("Transit Parallax");
            var far = Group("Storm skyline", root); var middle = Group("Distant station fog", root); var near = Group("Transit gantries", root);
            Sprite sky = AssetDatabase.LoadAssetAtPath<Sprite>(TransitArtFolder + "/TransitSkyline.png");
            string meshPath = TransitMaterials + "/PanoramaPanel.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Panorama with feathered edges" };
                float[] u = { 0, 0.07f, 0.93f, 1 };
                var vertices = new Vector3[8]; var uv = new Vector2[8]; var colors = new Color[8]; var triangles = new int[18];
                for (int i = 0; i < 4; i++)
                {
                    vertices[i*2] = new Vector3((u[i]-0.5f)*42,-11.8f,0); vertices[i*2+1] = new Vector3((u[i]-0.5f)*42,11.8f,0);
                    uv[i*2] = new Vector2(u[i],0); uv[i*2+1] = new Vector2(u[i],1);
                    colors[i*2] = colors[i*2+1] = new Color(1,1,1,i==0||i==3?0:1);
                    if(i<3) { int t=i*6; triangles[t]=i*2;triangles[t+1]=i*2+1;triangles[t+2]=i*2+2;triangles[t+3]=i*2+2;triangles[t+4]=i*2+1;triangles[t+5]=i*2+3; }
                }
                mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,meshPath);
            }
            Material material = ParticleMaterial("TransitPanorama", sky);
            for(int i=0;i<7;i++)
            {
                var panel=Group("Feathered skyline panel "+i,far);panel.position=new Vector3(-45+i*38,8,0);
                panel.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=panel.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=-40;
            }
            Sprite gantry=TransitSprite("TransitGantry");
            foreach(float x in new[]{10f,95f,200f,310f,410f,510f})
            {
                var renderer=Block(near,"Suspended transit gantry",new Vector2(x,-1),Vector2.one*(8.2f/gantry.bounds.size.y),new Color(0.65f,0.78f,0.86f,1f),gantry,-18);
                NeonVeilScenerySupports.Attach(renderer, false);
            }
            root.gameObject.AddComponent<NeonParallax>().Setup(camera,far,middle,near);
            var rain=Group("Transit rain",camera).gameObject.AddComponent<ParticleSystem>();rain.transform.localPosition=new Vector3(0,7,10);
            rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=rain.main;main.loop=true;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=1.4f;main.startSpeed=0;main.startSize3D=true;main.startSizeX=0.015f;main.startSizeY=0.55f;main.startSizeZ=1;main.startColor=new Color(0.7f,0.85f,1,0.2f);main.maxParticles=100;
            var shapeRain=rain.shape;shapeRain.shapeType=ParticleSystemShapeType.Box;shapeRain.scale=new Vector3(26,1,0);
            var emissionRain=rain.emission;emissionRain.rateOverTime=35;
            var velocityRain=rain.velocityOverLifetime;velocityRain.enabled=true;velocityRain.space=ParticleSystemSimulationSpace.World;velocityRain.x=-2;velocityRain.y=-12;velocityRain.z=0;
            var rainRenderer=rain.GetComponent<ParticleSystemRenderer>();rainRenderer.sortingOrder=-8;
            rainRenderer.sharedMaterial=ParticleMaterial("TransitRain",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Effects/SecurityLaserBeam.png"));
        }
    }
}
