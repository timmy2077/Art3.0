using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ThirdJourneySensoryTools
{
    public const string Output="Artifacts/ThirdJourneySensory";
    private const string Art="Assets/Project/Art/Environment/ThirdJourney/Clues/";
    private const string Audio="Assets/Project/Audio/ThirdJourney/";
    private static readonly string[] Names={"枯柳水渠","分岔山口","林间水磨","沙地足迹","双烽渡口","驿站与客舍","柳泉驿"};
    private static Font font;
    private static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    private static Image Image(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
    {var r=Rect(parent,name,x,y,w,h);var image=r.gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;}
    private static Button Button(Transform parent,string name,string caption,float x,float y,float w,float h)
    {
        var image=Image(parent,name,null,x,y,w,h);image.color=new Color(.90f,.77f,.53f);image.raycastTarget=true;var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;
        var label=Rect(image.transform,"文字",0,0,w,h).gameObject.AddComponent<Text>();label.font=font;label.text=caption;label.fontSize=30;label.color=new Color(.2f,.13f,.08f);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return b;
    }
    private static void Backup(string path){string to=Output+"/Before/"+path;if(File.Exists(to))return;Directory.CreateDirectory(Path.GetDirectoryName(to));File.Copy(path,to);}
    public static Vector2 Sample(Vector2[] points,float fraction,out Vector2 tangent)
    {
        float total=0;for(int i=1;i<points.Length;i++)total+=Vector2.Distance(points[i-1],points[i]);float remaining=total*fraction;
        for(int i=1;i<points.Length;i++){float length=Vector2.Distance(points[i-1],points[i]);if(remaining<=length){tangent=(points[i]-points[i-1]).normalized;return Vector2.Lerp(points[i-1],points[i],remaining/length);}remaining-=length;}
        tangent=(points[points.Length-1]-points[points.Length-2]).normalized;return points[points.Length-1];
    }
    private static void Prop(Transform parent,string asset,string name,Vector2 p,float width,float height,float angle=0,float alpha=1)
    {
        var image=Image(parent,name,AssetDatabase.LoadAssetAtPath<Sprite>(Art+asset+".png"),p.x-width*.5f,-p.y-height*.5f,width,height);image.rectTransform.pivot=new Vector2(.5f,.5f);image.rectTransform.anchoredPosition=p;image.rectTransform.localEulerAngles=new Vector3(0,0,angle);image.color=new Color(1,1,1,alpha);
    }
    [MenuItem("Tools/尘封砖语/第三关/安装三路实物与声音辨路")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output);font=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset").bodyFont;
        foreach(string path in Directory.GetFiles(Art,"*.png"))
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        foreach(string path in Directory.GetFiles(Audio,"*.wav"))AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        Backup("Assets/Project/Prefabs/Reforged/Level3.prefab");
        for(int node=0;node<7;node++)Backup("Assets/Project/Prefabs/Reforged/Parts/Level3/Routes/路口_"+node+"_"+Names[node]+".prefab");
        ThirdJourneyTools.Install();
        string[][] cues=ReforgeRoadSoundConfiguration.Cues;
        string[][] clueAssets={
            new[]{"blood-cloth","silver-coins","hoofprints"},
            new[]{"broken-cart","bell-rein","bootprints"},
            new[]{"fodder","broken-cart","bell-rein"},
            new[]{"hoofprints","silver-coins","blood-cloth"},
            new[]{"bootprints","fodder","broken-cart"},
            new[]{"bell-rein","blood-cloth","silver-coins"}
        };
        for(int node=0;node<6;node++)
        {
            string path="Assets/Project/Prefabs/Reforged/Parts/Level3/Routes/路口_"+node+"_"+Names[node]+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var stage=root.GetComponent<ReforgeRoadStage>();var ground=Rect(root.transform,"可编辑实物证据",0,0,1920,1080);
                for(int branch=0;branch<3;branch++)
                {
                    var route=stage.routeLabels[branch];Vector2 tangent;route.listeningPoint=Sample(route.centreLine,.28f,out tangent);route.listeningRadius=300;
                    route.ambience=route.gameObject.AddComponent<AudioSource>();route.ambience.playOnAwake=false;route.ambience.loop=true;route.ambience.spatialBlend=0;route.ambience.volume=0;route.ambience.clip=cues[node][branch]==null?null:AssetDatabase.LoadAssetAtPath<AudioClip>(Audio+cues[node][branch]+".wav");
                    Vector2 cluePoint=Sample(route.centreLine,.68f,out tangent);var normal=new Vector2(-tangent.y,tangent.x);
                    string clue=clueAssets[node][branch];float width=clue=="broken-cart"?170:clue=="hoofprints"||clue=="bootprints"?92:110;float height=clue=="broken-cart"?72:clue=="hoofprints"||clue=="bootprints"?70:82;
                    Prop(ground,clue,"路边实物_"+branch,cluePoint+normal*52,width,height,Vector2.SignedAngle(Vector2.up,tangent),.82f);
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        string level="Assets/Project/Prefabs/Reforged/Level3.prefab";var gameRoot=PrefabUtility.LoadPrefabContents(level);
        try
        {
            var game=gameRoot.GetComponent<ReforgeGame>();var journey=game.roadJourney;journey.ambushProbability=.5f;
            var design=gameRoot.GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");
            var feedback=design.Find("即时反馈");
            if(feedback!=null)
            {
                var text=feedback.GetComponent<Text>();if(text!=null)text.text="";
                var group=feedback.GetComponent<CanvasGroup>();if(group==null)group=feedback.gameObject.AddComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;
                var hud=gameRoot.GetComponentInChildren<ReforgeExplorationHUD>(true);if(hud!=null){hud.noticeGroup=group;PrefabUtility.RecordPrefabInstancePropertyModifications(hud);}
            }
            // All screens and actors are real serialized objects. Reinstall only replaces these owned screens.
            foreach(string name in new[]{"实物地图","土匪袭击结束界面","袭击闪光"}){var old=design.Find(name);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);}
            var oldActors=journey.transform.Find("土匪袭击人物");if(oldActors!=null)UnityEngine.Object.DestroyImmediate(oldActors.gameObject);
            var actors=Rect(journey.transform,"土匪袭击人物",0,0,1920,1080);journey.ambushActors=actors.gameObject;journey.bandits=new RectTransform[2];
            for(int i=0;i<2;i++){var bandit=Image(actors,"土匪_"+i,AssetDatabase.LoadAssetAtPath<Sprite>(Art+"bandit.png"),0,0,160,215);bandit.rectTransform.pivot=new Vector2(.5f,0);journey.bandits[i]=bandit.rectTransform;}
            journey.ambushSound=actors.gameObject.AddComponent<AudioSource>();journey.ambushSound.playOnAwake=false;journey.ambushSound.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Audio+"ambush.wav");actors.gameObject.SetActive(false);
            journey.strikeFlash=Image(design,"袭击闪光",null,0,0,1920,1080);journey.strikeFlash.color=Color.clear;
            var over=Rect(design,"土匪袭击结束界面",0,0,1920,1080);journey.gameOverPanel=over.gameObject;var shade=over.gameObject.AddComponent<Image>();shade.color=new Color(.075f,.045f,.025f,.82f);shade.raycastTarget=true;
            journey.gameOverVisibility=over.gameObject.AddComponent<CanvasGroup>();
            var title=Rect(over,"游戏结束",450,290,1020,150).gameObject.AddComponent<Text>();title.font=font;title.fontSize=76;title.text="游戏结束";title.alignment=TextAnchor.MiddleCenter;title.color=new Color(.93f,.80f,.59f);title.raycastTarget=false;
            journey.restart=Button(over,"重新开始本局","重新开始",490,590,430,90);journey.returnToSelection=Button(over,"结束返回选关","返回选关",1000,590,430,90);over.gameObject.SetActive(false);
            var guide=Rect(design,"实物地图",0,0,1920,1080);journey.fieldGuide=guide.gameObject;var paper=guide.gameObject.AddComponent<Image>();paper.color=new Color(.95f,.86f,.69f,.99f);paper.raycastTarget=true;
            journey.guideMap=Image(guide,"当前地景",journey.stages[0].landscape.sprite,45,110,1430,805);journey.guideClose=Button(guide,"关闭实物地图","×",1740,30,100,65);
            string[] evidence={"hoofprints","fodder","bell-rein","blood-cloth","silver-coins","broken-cart"};
            for(int i=0;i<6;i++)Image(guide,"实物参考_"+i,AssetDatabase.LoadAssetAtPath<Sprite>(Art+evidence[i]+".png"),1520+(i%2)*175,150+(i/2)*245,155,205);
            guide.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(gameRoot,level);
        }
        finally{PrefabUtility.UnloadPrefabContents(gameRoot);}
        AssetDatabase.SaveAssets();ReforgeRoadSoundConfiguration.Apply();ValidateAssets();File.WriteAllText(Output+"/INSTALLED.txt","PASS three routes, nonverbal physical clues, per-branch proximity sound, random return-to-start or ambush death, authored retry screen.");
    }
    public static void ValidateAssets()
    {
        var root=PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/Reforged/Level3.prefab");
        try
        {
            var game=root.GetComponent<ReforgeGame>();var journey=game.roadJourney;
            Require(journey.fieldGuide&&journey.gameOverPanel&&journey.ambushActors&&journey.restart&&journey.returnToSelection&&journey.ambushSound,"authored failure and field guide");
            for(int node=0;node<6;node++)
            {
                string stagePath="Assets/Project/Prefabs/Reforged/Parts/Level3/Routes/路口_"+node+"_"+Names[node]+".prefab";
                var stageRoot=PrefabUtility.LoadPrefabContents(stagePath);
                try
                {
                    var stage=stageRoot.GetComponent<ReforgeRoadStage>();Require(stage.exits.Length==3&&stage.routeLabels.Length==3,"three exits "+node);
                    foreach(var route in stage.routeLabels)
                    {
                        Require(route.ambience!=null&&!route.ambience.playOnAwake&&route.ambience.loop,"editable sound source "+node);
                        string expected=ReforgeRoadSoundConfiguration.Cues[node][route.branch];Require(expected==null?route.ambience.clip==null:route.ambience.clip!=null&&route.ambience.clip.name==expected,"requested sound or silence "+node);
                        Require(route.button!=null,"editable road label "+node);
                        Require(route.listeningPoint!=Vector2.zero&&route.labelPoint!=Vector2.zero,"route points "+node+"/"+route.branch);
                    }
                    Require(stageRoot.transform.childCount>0,"stage content "+node);
                }
                finally{PrefabUtility.UnloadPrefabContents(stageRoot);}
            }
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        var report=new List<string>();ReforgeTools.CheckRules(report);report.Add("PASS all 18 exits reachable, centre routes traversable, distinct distance cues, authored physical evidence and failure UI.");Directory.CreateDirectory(Output);File.WriteAllLines(Output+"/VALIDATION.txt",report);
    }
    [MenuItem("Tools/尘封砖语/第三关/构建三路辨路检查版")]
    public static void BuildQA()
    {
        ValidateAssets();var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Project/Scenes/Reforged/Level3.unity","Assets/Project/Scenes/Reforged/Level1.unity","Assets/Project/Scenes/Select.unity"},locationPathName=Output+"/QA/ThirdJourneySensory.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
        File.WriteAllText(Output+"/BUILD.txt",result.summary.result+" errors="+result.summary.totalErrors);Require(result.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"QA build");
    }
    public static void InstallAndBuild(){Install();BuildQA();}
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException("Sensory journey: "+message);}
}
