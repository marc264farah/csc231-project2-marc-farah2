using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
namespace NeonVeil.Editor
{
    public static class NeonVeilRevisionAssets
    {
        public static void ImportAssets()
        {
            foreach (string path in new[] { "Assets/Sprites/UI/Polish/ShieldIcon.png", "Assets/Sprites/Chapter2/LoadedFreight.png" })
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            const string audio = "Assets/Audio/CampaignRework/CoreSeal_Lockdown.wav";
            AssetDatabase.ImportAsset(audio, ImportAssetOptions.ForceUpdate);
            var audioImporter = (AudioImporter)AssetImporter.GetAtPath(audio);
            var samples = audioImporter.defaultSampleSettings;
            samples.compressionFormat = AudioCompressionFormat.PCM;
            samples.loadType = AudioClipLoadType.DecompressOnLoad; samples.preloadAudioData = true;
            audioImporter.defaultSampleSettings = samples;
            audioImporter.forceToMono = true;
            audioImporter.SaveAndReimport();
        }
        public static object ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode.");
            Scene scene = SceneManager.GetActiveScene();
            int chapter = Array.IndexOf(new[] { "Assets/Scenes/NeonVeilChapter1.unity","Assets/Scenes/NeonVeilChapter2_Playable.unity","Assets/Scenes/NeonVeilChapter3.unity" },scene.path);
            if (chapter<0) throw new InvalidOperationException("Open a playable chapter.");
            var player = Object.FindAnyObjectByType<Subject09Controller>();
            var game = Object.FindAnyObjectByType<ChapterGame>();
            var p = new SerializedObject(player); p.FindProperty("maximumHealth").intValue = new[] { 4,6,8 }[chapter]; p.ApplyModifiedPropertiesWithoutUndo();
            if (chapter==1) { var g=new SerializedObject(game);g.FindProperty("requiredDefeats").intValue=6;g.ApplyModifiedPropertiesWithoutUndo(); }
            var audio = new SerializedObject(Object.FindAnyObjectByType<NeonAudio>());
            audio.FindProperty("coreSeal").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/CampaignRework/CoreSeal_Lockdown.wav"); audio.ApplyModifiedPropertiesWithoutUndo();
            var core=Object.FindAnyObjectByType<CoreEscape>();
            if(core!=null) { var c=new SerializedObject(core);c.FindProperty("escapeTime").floatValue=115;c.ApplyModifiedPropertiesWithoutUndo(); }
            int converted=0;
            foreach(var bonus in Object.FindObjectsByType<BonusPickup>(FindObjectsInactive.Include))
            {
                var b=new SerializedObject(bonus);
                if(b.FindProperty("kind").intValue!=(int)BonusPickup.BonusKind.PhaseCoolant)continue;
                b.FindProperty("kind").intValue=(int)BonusPickup.BonusKind.SpeedBoost; b.ApplyModifiedPropertiesWithoutUndo();
                PaintSpeed(bonus);converted++;
            }
            foreach(var hint in Object.FindObjectsByType<ChapterTutorial>(FindObjectsInactive.Include))
            {
                var h=new SerializedObject(hint);var message=h.FindProperty("message");
                if(message==null)continue;
                message.stringValue=message.stringValue.Replace("Colored supply cells restore health or ability cooldowns.","Green kits restore health. Blue boots briefly boost running speed.")
                    .Replace("SHIFT cells refresh a cooling Phase Strike; they wait if it is already ready.","Blue boots boost running speed briefly. Green kits restore health.");
                h.ApplyModifiedPropertiesWithoutUndo();
            }
            if(chapter==2&&!Object.FindObjectsByType<BonusPickup>(FindObjectsInactive.Include).Any(b=>b.Kind==BonusPickup.BonusKind.SpeedBoost))
            {
                var parent=scene.GetRootGameObjects().First(o=>o.name=="Authored bonus routes").transform;
                var boost=new GameObject("SpeedBoost supply").AddComponent<BonusPickup>();boost.transform.SetParent(parent,false);boost.gameObject.layer=2;
                float y=0;
                foreach(var floor in Object.FindObjectsByType<BoxCollider2D>())
                {
                    var floorBounds=floor.bounds;
                    if(!floor.enabled||floor.isTrigger||floor.GetComponent<MovingTransitPlatform>()!=null||floorBounds.size.x<1.5f||floorBounds.max.y>3||332.5f<floorBounds.min.x||332.5f>floorBounds.max.x)continue;
                    y=Mathf.Max(y,floorBounds.max.y);
                }
                boost.transform.position=new Vector2(332.5f,y+.95f);
                var collider=boost.GetComponent<CircleCollider2D>();collider.isTrigger=true;collider.radius=.48f;
                var visual=new GameObject("Supply visual").transform;visual.SetParent(boost.transform,false);
                var art=new GameObject("Painted supply cell").AddComponent<SpriteRenderer>();art.transform.SetParent(visual,false);
                var label=new GameObject("Supply marking").AddComponent<TextMesh>();label.transform.SetParent(visual,false);
                label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=40;label.characterSize=.047f;label.fontStyle=FontStyle.Bold;label.anchor=TextAnchor.MiddleCenter;label.transform.localPosition=Vector3.up*.65f;
                label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;label.GetComponent<MeshRenderer>().sortingOrder=15;
                var b=new SerializedObject(boost);b.FindProperty("game").objectReferenceValue=game;b.FindProperty("kind").intValue=2;b.FindProperty("visual").objectReferenceValue=visual;b.ApplyModifiedPropertiesWithoutUndo();PaintSpeed(boost);converted++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            return new{chapter=chapter+1,health=player.MaximumHealth,requiredKills=game.RequiredDefeats,speedPickups=Object.FindObjectsByType<BonusPickup>(FindObjectsInactive.Include).Count(b=>b.Kind==BonusPickup.BonusKind.SpeedBoost),converted};
        }
        private static void PaintSpeed(BonusPickup pickup)
        {
            pickup.name="SpeedBoost supply";
            var sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/UI/Polish/AbilityIcons.png").OfType<Sprite>().Single(s=>s.name=="Dash");
            var art=pickup.GetComponentsInChildren<SpriteRenderer>(true).Single();
            art.sprite=sprite;art.color=Color.white;art.sortingOrder=14;art.transform.localScale=Vector3.one*(.8f/sprite.bounds.size.y);
            foreach(var label in pickup.GetComponentsInChildren<TextMesh>(true)){label.text="SPEED";label.color=new Color(.5f,.9f,1);}
        }
    }
}

