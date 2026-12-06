using System;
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
        [MenuItem("NEON VEIL/Project 3/Apply Combat Feedback")]
        public static void ApplyCombatFeedback()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new Exception("Save and exit Play mode first.");
            ImportFeedbackFrames(ReworkArt+"GuardSwordConsistent.png",4,3,"GuardSword_",new Vector2(.45f,.06f));
            ImportTransitAtlas(ReworkArt+"RailSawClean.png",4,1,Enumerable.Range(0,4).Select(i=>"CleanSaw_"+i).ToArray(),Enumerable.Repeat(new Vector2(.5f,.5f),4).ToArray());
            Sprite blue=OriginalBlueSword();var side=AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Characters/Subject09_SlashRebuilt.png").OfType<Sprite>().First(s=>s.name=="Subject09_SideStrikePreserved");
            var trailMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CampaignRework/SideCutTrail.mat");if(trailMaterial==null){trailMaterial=new Material(Shader.Find("NEON VEIL/Side Cut Trail"));AssetDatabase.CreateAsset(trailMaterial,"Assets/Materials/CampaignRework/SideCutTrail.mat");}trailMaterial.SetColor("_Color",Color.white);EditorUtility.SetDirty(trailMaterial);
            ConfigureOverheadClip();
            foreach(string clipPath in new[]{"Assets/Animations/Chapter2/Subject09_Parry.anim"})
            {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);var binding=AnimationUtility.GetObjectReferenceCurveBindings(clip).First(b=>b.propertyName=="m_Sprite");var keys=AnimationUtility.GetObjectReferenceCurve(clip,binding);foreach(var index in Enumerable.Range(0,keys.Length))keys[index].value=side;AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);EditorUtility.SetDirty(clip);
            }
            foreach(string path in new[]{ScenePath,Chapter2Path,Chapter3Path})
            {
                var scene=EditorSceneManager.OpenScene(path);var player=Object.FindAnyObjectByType<Subject09Controller>();var slash=player.GetComponent<SideSwordSlash>();
                ConfigureMatchingOverheadSword(player, slash, blue);
                var trail=ReworkVisual(player.transform,"Side-cut energy trail",ReworkFrames("SideSlashSweep")[1],Vector2.zero,Vector2.one,19);trail.enabled=false;trail.sharedMaterial=trailMaterial;Set(slash,"trail",trail);
                if(path==Chapter2Path)
                {
                    var guardFrames=ReworkFrames("GuardSwordConsistent");
                    foreach(var enemy in Object.FindObjectsByType<CampaignEnemy>())
                    {
                        var data=new SerializedObject(enemy);
                        if(enemy.Kind==CampaignEnemy.EnemyKind.Interceptor)Set(enemy.GetComponent<EnemyHealth>(),"maximumHealth",4);
                        if(enemy.Kind!=CampaignEnemy.EnemyKind.RailGuard)continue;
                        CampaignSceneSetup.ArrayReferences(enemy,"frames",guardFrames);var visual=(SpriteRenderer)data.FindProperty("visual").objectReferenceValue;visual.sprite=guardFrames[0];visual.transform.localPosition=Vector3.zero;visual.transform.localScale=Vector3.one*2.3f/guardFrames[0].bounds.size.y;
                        var previous=data.FindProperty("meleeArc").objectReferenceValue as SpriteRenderer;if(previous!=null)previous.gameObject.SetActive(false);
                    }
                    foreach(var turret in Object.FindObjectsByType<TransitTurret>())if(!new SerializedObject(turret).FindProperty("training").boolValue)Set(turret.GetComponent<EnemyHealth>(),"maximumHealth",5);
                    AddTransitReinforcements();
                    var drone=GameObject.Find("Interceptor 305")??GameObject.Find("Interceptor 312");drone.name="Interceptor 312";drone.transform.position=new Vector3(312,3.4f,0);Set(drone.GetComponent<CampaignEnemy>(),"patrolRange",1.2f);
                    foreach(var hazard in Object.FindObjectsByType<ChapterHazard>().Where(h=>h.Kind==ChapterHazard.HazardKind.RailSaw))
                    {
                        var frames=ReworkFrames("RailSawClean");CampaignSceneSetup.ArrayReferences(hazard,"frames",frames);var art=(SpriteRenderer)new SerializedObject(hazard).FindProperty("visual").objectReferenceValue;art.sprite=frames[0];art.transform.localScale=new Vector3(1.05f/frames[0].bounds.size.x,1.05f/frames[0].bounds.size.y,1);
                    }
                    var beam=(SpriteRenderer)new SerializedObject(Object.FindAnyObjectByType<RailwardenBoss>()).FindProperty("sweepBeam").objectReferenceValue;var pos=beam.transform.position;pos.y=.3f;beam.transform.position=pos;var scale=beam.transform.localScale;scale.y=.3f/beam.sprite.bounds.size.y;beam.transform.localScale=scale;
                    foreach(var marker in Object.FindObjectsByType<ChapterMarker>())
                    {
                        var data=new SerializedObject(marker);if(data.FindProperty("sectionName").stringValue.Contains("RAILWARDEN"))Set(marker,"instruction","Two BLUE flashes: jump as the second goes out. RED deals damage.");
                    }
                    foreach(var tutorial in Object.FindObjectsByType<ChapterTutorial>())
                    {
                        var data=new SerializedObject(tutorial);string message=data.FindProperty("message").stringValue;
                        if(message.Contains("THE RAILWARDEN"))Set(tutorial,"message","THE RAILWARDEN\nParry amber pulses, then strike twice. Two BLUE flashes: jump as the second goes out. RED hurts. Damage stays after death.");
                        else if(message.StartsWith("RAIL GUARD"))Set(tutorial,"message","RAIL GUARD\nWatch the draw-back, step out of the cut, then close in to counter.");
                        else if(message.StartsWith("INTERCEPTOR"))Set(tutorial,"message","INTERCEPTOR DRONE\nFace the charged shot and parry it back. Two reflected shots defeat a drone.");
                        else if(message.StartsWith("LIVE PULSES"))Set(tutorial,"message","LIVE TURRETS\nTwo reflected shots or five sword hits defeat a combat turret. Face the shot to parry.");
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(Chapter2Path);
        }
        private static void AddTransitReinforcements()
        {
            var guards = Object.FindObjectsByType<CampaignEnemy>().Where(e => e.Kind == CampaignEnemy.EnemyKind.RailGuard).ToArray();
            var drones = Object.FindObjectsByType<CampaignEnemy>().Where(e => e.Kind == CampaignEnemy.EnemyKind.Interceptor).ToArray();
            foreach (var spawn in new[] {
                (kind: CampaignEnemy.EnemyKind.RailGuard, x: 85f, y: 2.3f),
                (kind: CampaignEnemy.EnemyKind.RailGuard, x: 225f, y: 0f),
                (kind: CampaignEnemy.EnemyKind.RailGuard, x: 392f, y: 2.5f),
                (kind: CampaignEnemy.EnemyKind.RailGuard, x: 433f, y: 3.3f),
                (kind: CampaignEnemy.EnemyKind.Interceptor, x: 155f, y: 4f),
                (kind: CampaignEnemy.EnemyKind.Interceptor, x: 285f, y: 5.2f) })
            {
                string name = spawn.kind + " " + spawn.x;
                if (GameObject.Find(name) != null) continue;
                var source = spawn.kind == CampaignEnemy.EnemyKind.RailGuard ? guards[0] : drones[0];
                var enemy = Object.Instantiate(source, source.transform.parent);
                enemy.name = name;
                enemy.transform.position = new Vector3(spawn.x, spawn.y, 0);
                Set(enemy, "patrolRange", 1.2f);
            }
        }
        private static void ConfigureMatchingOverheadSword(Subject09Controller player, SideSwordSlash slash, Sprite blue)
        {
            const string materialPath = "Assets/Materials/CampaignRework/OverheadSwordSwap.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(Shader.Find("NEON VEIL/Overhead Sword Swap"));AssetDatabase.CreateAsset(material, materialPath); }
            var data = new SerializedObject(slash);var armor = (SpriteRenderer)data.FindProperty("armor").objectReferenceValue;var source = (Sprite)data.FindProperty("rigSource").objectReferenceValue;
            var arm = typeof(SideSwordSlash).GetMethod("ArmPoint",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            Vector2 parryGrip = (Vector2)arm.Invoke(null,new object[]{new Vector2(403,362),-35f,-5f});
            float facing = Mathf.Sign(armor.transform.lossyScale.x);
            Vector3 parryHand = armor.transform.TransformPoint((Vector3)((parryGrip-source.pivot)/source.pixelsPerUnit));
            float length = 1.55f - (parryHand.x-player.transform.position.x)*facing;
            var impact = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Characters/Subject09_SlashRebuilt.png").OfType<Sprite>().First(s=>s.name=="Subject09_SlashRebuilt_2");
            Vector3 attackHand = armor.transform.TransformPoint((Vector3)((new Vector2(430,381)-impact.pivot)/impact.pixelsPerUnit));
            float reach = (attackHand.x-player.transform.position.x)*facing + length*Mathf.Cos(4*Mathf.Deg2Rad);
            Set(slash,"originalBlueBlade",blue,"overheadArmorMaterial",material,"swordLength",length);
            Set(player.GetComponent<Subject09Combat>(),"bladeReach",reach);
        }
        private static Sprite OriginalBlueSword()
        {
            string path="Assets/Sprites/Characters/Subject09_SlashRebuilt.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var rects=provider.GetSpriteRects().ToList();
            if(!rects.Any(r=>r.name=="Subject09_OriginalBlueBlade"))
            {
                rects.Add(new SpriteRect{name="Subject09_OriginalBlueBlade",spriteID=GUID.Generate(),rect=new Rect(103,1072,168,100),alignment=SpriteAlignment.Custom,pivot=new Vector2(162f/168f,.05f)});
                provider.SetSpriteRects(rects.ToArray());provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s=>s.name=="Subject09_OriginalBlueBlade");
        }
        private static void ImportFeedbackFrames(string path,int columns,int rows,string prefix,Vector2 pivot)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=120;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.SaveAndReimport();
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var previous=provider.GetSpriteRects();
            var rects=Enumerable.Range(0,columns*rows).Select(i=>new SpriteRect{name=prefix+i.ToString("00"),spriteID=previous.FirstOrDefault(r=>r.name==prefix+i.ToString("00"))?.spriteID??GUID.Generate(),rect=new Rect(i%columns*width/(float)columns,height-(i/columns+1)*height/(float)rows,width/(float)columns,height/(float)rows),alignment=SpriteAlignment.Custom,pivot=pivot}).ToArray();
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();
        }
    }
}
