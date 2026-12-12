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
        [MenuItem("NEON VEIL/Project 3/Apply Combat and Finale Polish")]
        public static void ApplyCombatPolish()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty) throw new Exception("Save your scene and stop Play mode first.");
            ImportCombatCells(ReworkArt + "SporePodsClean.png","CleanSpore_",new Vector2(.5f,175f/724f));
            ImportCombatCells(ReworkArt + "SideSlashSweep.png","SwordSweep_",new Vector2(.08f,.515f));
            var sword=ReworkFrames("SideSlashSweep");
            var side=AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Characters/Subject09_SlashRebuilt.png").OfType<Sprite>().First(s=>s.name=="Subject09_SideStrikePreserved");
            var parry=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Chapter2/Subject09_Parry.anim");
            var spriteBinding=AnimationUtility.GetObjectReferenceCurveBindings(parry).First(b=>b.propertyName=="m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(parry,spriteBinding,new[]{new ObjectReferenceKeyframe{time=0,value=side},new ObjectReferenceKeyframe{time=.24f,value=side}});
            var py=AnimationUtility.GetCurveBindings(parry).First(b=>b.path=="Pose"&&b.propertyName=="m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(parry,py,AnimationCurve.Constant(0,.24f,.18f));EditorUtility.SetDirty(parry);
            foreach(string path in new[]{ScenePath,Chapter2Path,Chapter3Path})
            {
                var scene=EditorSceneManager.OpenScene(path);
                var game=Object.FindAnyObjectByType<ChapterGame>();var player=Object.FindAnyObjectByType<Subject09Controller>();var ui=Object.FindAnyObjectByType<ChapterUI>();
                Set(player.GetComponent<Subject09Combat>(),"bladeDelay",.36f);
                CampaignSceneSetup.ArrayReferences(player.GetComponent<SideSwordSlash>(),"frames",sword);
                var uiData=new SerializedObject(ui);var hint=(Text)uiData.FindProperty("tutorialLabel").objectReferenceValue;var panel=(RectTransform)hint.transform.parent;
                panel.anchorMin=panel.anchorMax=new Vector2(.5f,1);panel.pivot=new Vector2(.5f,1);panel.anchoredPosition=new Vector2(0,-190);panel.sizeDelta=new Vector2(850,70);
                hint.fontSize=17;hint.resizeTextForBestFit=true;hint.resizeTextMinSize=14;hint.resizeTextMaxSize=17;
                var hr=hint.rectTransform;hr.anchorMin=Vector2.zero;hr.anchorMax=Vector2.one;hr.offsetMin=new Vector2(24,9);hr.offsetMax=new Vector2(-24,-9);
                foreach(var image in panel.GetComponentsInChildren<Image>(true)){var color=image.color;color.a=.7f;image.color=color;}
                if(path==ScenePath)
                {
                    foreach(var enemy in Object.FindObjectsByType<ChapterEnemy>())
                    {
                        var d=new SerializedObject(enemy);if(d.FindProperty("kind").enumValueIndex!=1)continue;
                        Set(enemy,"detectionRange",8f);
                        var effect=(SpriteRenderer)d.FindProperty("strikeEffect").objectReferenceValue;if(effect!=null){var scale=effect.transform.localScale;scale.x*=4.2f/3.1f;effect.transform.localScale=scale;}
                    }
                }
                else if(path==Chapter2Path) PolishTransitCombat(game,player);
                else PolishCoreFinale(game,player,ui);
                ImproveWorldLabels(scene);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(Chapter2Path);
        }
        public static void ImportCombatCells(string path,string prefix,Vector2 pivot)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=120;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.SaveAndReimport();
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var previous=provider.GetSpriteRects();
            var rects=Enumerable.Range(0,4).Select(i=>new SpriteRect{name=prefix+i,spriteID=previous.FirstOrDefault(r=>r.name==prefix+i)?.spriteID??GUID.Generate(),rect=new Rect(i*width/4f,0,width/4f,height),alignment=SpriteAlignment.Custom,pivot=pivot}).ToArray();
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();
        }
        private static void ParkRemoved(Transform obj,Transform archive)
        {
            if(obj==null)return;obj.gameObject.SetActive(false);obj.SetParent(archive,true);
        }
        private static void PolishTransitCombat(ChapterGame game,Subject09Controller player)
        {
            var root=ReworkGroup("Transit encounters reworked");
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.RailGuard,101,1.1f);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.RailGuard,358,1);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.Interceptor,185,3.9f);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.Interceptor,256,2.5f);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.Interceptor,460,4.9f);
            var archive=ReworkGroup("Removed encounter props (inactive)");archive.gameObject.SetActive(false);
            foreach(var platform in Object.FindObjectsByType<MovingTransitPlatform>().Where(p=>p.transform.position.x>520))ParkRemoved(platform.transform,archive);
            foreach(var cell in Object.FindObjectsByType<EnergyCell>().Where(c=>c.transform.position.x>520&&c.transform.position.x<570))
                cell.transform.position=new Vector3(cell.transform.position.x,1.8f,0);
            foreach(var turret in Object.FindObjectsByType<TransitTurret>())
            {
                var d=new SerializedObject(turret);bool training=d.FindProperty("training").boolValue;
                Set(turret,"chargeTime",training?1f:.8f,"interval",training?1.8f:1.35f);ArticulateTurret(turret);
            }
            foreach(var enemy in Object.FindObjectsByType<CampaignEnemy>().Where(e=>e.Kind==CampaignEnemy.EnemyKind.RailGuard))ConfigureMeleeArt(enemy);
        }
        private static void ArticulateTurret(TransitTurret turret)
        {
            var data=new SerializedObject(turret);var body=(SpriteRenderer)data.FindProperty("visual").objectReferenceValue;
            var pivot=ReworkGroup("Aiming head pivot",turret.transform);pivot.localPosition=new Vector3(0,.9f,0);
            var head=ReworkGroup("Aiming turret head",pivot);var gun=head.GetComponent<SpriteRenderer>();if(gun==null)gun=head.gameObject.AddComponent<SpriteRenderer>();
            gun.sprite=body.sprite;gun.sortingOrder=body.sortingOrder+1;head.localPosition=body.transform.localPosition-pivot.localPosition;head.localScale=body.transform.localScale;
            var rect=body.sprite.rect;var texture=body.sprite.texture;var uv=new Vector4(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height);
            for(int part=0;part<2;part++)
            {
                string path="Assets/Materials/CampaignRework/Turret"+(part==0?"Base":"Head")+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null){material=new Material(Shader.Find("NEON VEIL/Articulated Turret"));AssetDatabase.CreateAsset(material,path);}
                material.SetVector("_UVRect",uv);material.SetFloat("_CutY",.42f);material.SetFloat("_Upper",part);material.SetColor("_Color",Color.white);EditorUtility.SetDirty(material);
                if(part==0)body.sharedMaterial=material;else gun.sharedMaterial=material;
            }
            Set(turret,"aimPivot",pivot,"gunVisual",gun);
        }
        private static void ConfigureMeleeArt(CampaignEnemy enemy)
        {
            var frames=ReworkFrames("SideSlashSweep");var arc=ReworkVisual(enemy.transform,"Baton cutting sweep",frames[0],Vector2.zero,Vector2.one,13);arc.enabled=false;arc.color=new Color(1,.65f,.2f);
            arc.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CampaignRework/PaintedEnergy.mat");
            Set(enemy,"meleeArc",arc);CampaignSceneSetup.ArrayReferences(enemy,"meleeFrames",frames);
        }
        private static void FinaleDeck(Transform root,float left,float right,float top)
        {
            string name=$"Core deck {left:0.#}-{right:0.#}";if(root.Find(name)!=null)return;
            CoreDeck(root,left,right,top,AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath));
            var deck=root.Find(name);var art=CoreSprite("CoreDeck");float width=right-left,tileWidth=art.bounds.size.x*1.8f/art.bounds.size.y;int count=Mathf.CeilToInt(width/tileWidth);
            for(int i=0;i<count;i++){float piece=Mathf.Min(tileWidth,width-i*tileWidth);var visual=ReworkVisual(deck,i==0?"Core deck art":"Core deck extension "+i,art,new Vector2(-width/2+i*tileWidth+piece/2,0),new Vector2(piece,1.8f),2);}
        }
        private static void PolishCoreFinale(ChapterGame game,Subject09Controller player,ChapterUI ui)
        {
            var root=ReworkGroup("Core encounters reworked");var archive=ReworkGroup("Removed encounter props (inactive)");archive.gameObject.SetActive(false);
            ParkRemoved(GameObject.Find("Transit mover 54")?.transform,archive);ParkRemoved(GameObject.Find("Phase crossing instruction")?.transform,archive);
            ParkRemoved(GameObject.Find("Core deck 560-651")?.transform,archive);
            var route=GameObject.Find("Outbreak Core - Hand Built Route").transform;
            FinaleDeck(route,560,575,.8f);FinaleDeck(route,579,594,1.6f);FinaleDeck(route,598,617,.6f);FinaleDeck(route,621,651,0);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.CarapaceBrute,202,2.3f);NewEnemy(root,game,player,CampaignEnemy.EnemyKind.CarapaceBrute,258,2);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.SporeWeaver,194,2.8f);NewEnemy(root,game,player,CampaignEnemy.EnemyKind.SporeWeaver,389,.5f);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.SporeWeaver,444,2.1f);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.CarapaceBrute,526,1.8f);
            NewEnemy(root,game,player,CampaignEnemy.EnemyKind.SporeWeaver,603,1.6f);
            var addedBrute=NewEnemy(root,game,player,CampaignEnemy.EnemyKind.CarapaceBrute,568,.8f);
            var addedWeaver=NewEnemy(root,game,player,CampaignEnemy.EnemyKind.SporeWeaver,508,3.5f);
            GameObject.Find("SporeWeaver 588").transform.position=new Vector2(588,2.1f);GameObject.Find("SporeWeaver 612").transform.position=new Vector2(612,1.1f);
            var core=Object.FindAnyObjectByType<CoreEscape>();var guards=new[]{GameObject.Find("CarapaceBrute 470").GetComponent<CampaignEnemy>(),addedBrute,addedWeaver,GameObject.Find("SporeWeaver 588").GetComponent<CampaignEnemy>(),GameObject.Find("SporeWeaver 612").GetComponent<CampaignEnemy>()};
            foreach(var enemy in Object.FindObjectsByType<CampaignEnemy>().Where(e=>e.Kind==CampaignEnemy.EnemyKind.CarapaceBrute))
            {
                Set(enemy,"speed",2.1f,"requiresBladeFinisher",guards.Contains(enemy));
                var indicator=ReworkVisual(enemy.transform,"Painted armor indicator",ReworkFrames("CampaignEffects")[14],new Vector2(0,1.6f),new Vector2(.65f,.57f),11);indicator.enabled=false;indicator.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CampaignRework/PaintedEnergy.mat");Set(enemy,"energyIndicator",indicator);
            }
            var finalSeal=NewSeal(root,game,626,0);Set(core,"finalSeal",finalSeal,"escapeTime",115f,"consoleLabel",GameObject.Find("Core console label").GetComponent<TextMesh>());
            NewHazard(root,game,player,ChapterHazard.HazardKind.CeilingTendril,584,1.6f);
            NewHazard(root,game,player,ChapterHazard.HazardKind.SporeVent,574,.8f);
            foreach(var hazard in Object.FindObjectsByType<ChapterHazard>().Where(h=>h.Kind==ChapterHazard.HazardKind.SporeVent))
            {
                var data=new SerializedObject(hazard);var visual=(SpriteRenderer)data.FindProperty("visual").objectReferenceValue;var frames=ReworkFrames("SporePodsClean");visual.sprite=frames[0];visual.transform.localScale=Vector3.one*1.6f/(frames[0].bounds.size.x*.82f);
                CampaignSceneSetup.ArrayReferences(hazard,"frames",frames);var cloud=(SpriteRenderer)data.FindProperty("cloud").objectReferenceValue;if(cloud!=null)cloud.gameObject.SetActive(false);Set(hazard,"cloud",null);
                var particles=Burst(hazard.transform,"Painted airborne spores",new Vector2(0,.4f),0,.18f);particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=particles.main;main.loop=true;main.duration=.9f;main.startLifetime=new ParticleSystem.MinMaxCurve(.45f,.8f);main.startSpeed=new ParticleSystem.MinMaxCurve(.4f,1);main.startColor=new Color(.4f,1,.1f,.8f);main.gravityModifier=-.03f;
                var emission=particles.emission;emission.SetBursts(new ParticleSystem.Burst[0]);emission.rateOverTime=24;var shape=particles.shape;shape.radius=.65f;Set(hazard,"spores",particles);
            }
            foreach(var tutorial in Object.FindObjectsByType<ChapterTutorial>())
            {
                var d=new SerializedObject(tutorial);string text=d.FindProperty("message").stringValue;
                if(text.Contains("95 seconds")||text.Contains("85 second"))Set(tutorial,"message","FINAL CHALLENGE\nBreak three locks and defeat five aliens before sealing the core. Sprint to the arena and break the last lock.");
                if(tutorial.name=="Transit tutorial 45")Set(tutorial,"message","BROKEN WALKWAYS\nJump between cyan-edged decks. Swelling pods release toxic spores: wait for them to close.");
            }
        }
        private static void ImproveWorldLabels(Scene scene)
        {
            foreach(var label in Object.FindObjectsByType<TextMesh>())
            {
                if(label.name=="Instruction shadow")continue;
                label.text=label.text.Replace("\\n","\n");label.characterSize=.055f;label.fontSize=48;label.fontStyle=FontStyle.Bold;label.color=new Color(.85f,1,1);label.GetComponent<MeshRenderer>().sortingOrder=24;
                var obj=label.transform.Find("Instruction shadow");if(obj==null)obj=Group("Instruction shadow",label.transform);obj.localPosition=new Vector3(.018f,-.018f,.01f);var shadow=obj.GetComponent<TextMesh>();if(shadow==null)shadow=obj.gameObject.AddComponent<TextMesh>();
                shadow.font=label.font;shadow.fontSize=label.fontSize;shadow.characterSize=label.characterSize;shadow.fontStyle=label.fontStyle;shadow.anchor=label.anchor;shadow.alignment=label.alignment;shadow.text=label.text;shadow.color=new Color(0,0,0,.95f);shadow.GetComponent<MeshRenderer>().sharedMaterial=label.GetComponent<MeshRenderer>().sharedMaterial;shadow.GetComponent<MeshRenderer>().sortingOrder=23;
                var follow=label.GetComponent<WorldInstructionLabel>();if(follow==null)follow=label.gameObject.AddComponent<WorldInstructionLabel>();Set(follow,"label",label,"shadow",shadow);
            }
        }
    }
}
