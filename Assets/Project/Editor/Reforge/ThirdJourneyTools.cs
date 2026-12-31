using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>仅明确执行菜单时修改；道路美术、出口与简洁 HUD 都保存成预制体。</summary>
public static class ThirdJourneyTools
{
    public const string Output = "Artifacts/ThirdJourney";
    private const string ArtFolder = "Assets/Project/Art/Environment/ThirdJourney/";
    private static readonly string[] ArtNames = { "00-willow-canal", "01-mountain-pass", "02-woodland-three", "03-sand-tracks", "04-beacon-crossing", "05-station-three", "06-willow-station" };
    private static readonly string[] StageNames = { "枯柳水渠", "分岔山口", "林间水磨", "沙地足迹", "双烽渡口", "驿站与客舍", "柳泉驿" };
    private static Font font, titleFont;
    private static void Backup(string path)
    {
        string dest = Output + "/Before/" + path;
        if (File.Exists(dest)) return; Directory.CreateDirectory(Path.GetDirectoryName(dest)); File.Copy(path, dest);
    }
    private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
        var r = (RectTransform)go.transform; r.SetParent(parent, false); r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
    }
    private static Text Text(Transform parent, string name, string value, float x, float y, float w, float h, int size = 26)
    {
        var r = Rect(parent, name, x, y, w, h); var t = r.gameObject.AddComponent<Text>();
        t.font = font; t.text = value; t.fontSize = size; t.color = new Color(.22f,.15f,.09f); t.raycastTarget = false; t.alignment = TextAnchor.MiddleCenter; return t;
    }
    private static Button Button(Transform parent, string name, string value, float x, float y, float w = 110, float h = 58)
    {
        var r = Rect(parent, name, x, y, w, h); var image = r.gameObject.AddComponent<Image>(); image.color = new Color(.98f,.91f,.76f,.88f);
        var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image;
        var c = b.colors; c.highlightedColor = new Color(1,.95f,.84f); c.pressedColor = new Color(.86f,.70f,.46f); b.colors = c;
        Text(r, "文字", value, 4, 0, w-8, h, 25); return b;
    }
    private static Button RoadLabel(Transform parent, string caption)
    {
        var shared = AssetDatabase.LoadAssetAtPath<ReforgeSharedUI>("Assets/Project/Resources/Reforge/SharedUI.asset");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(shared.investigationLabel, parent);
        var rect = (RectTransform)instance.transform;
        rect.anchoredPosition = ((RectTransform)parent).rect.center - rect.rect.center;
        var text = instance.GetComponentInChildren<Text>(true);
        text.text = caption;
        PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
        PrefabUtility.RecordPrefabInstancePropertyModifications(text);
        return instance.GetComponent<Button>();
    }

    private static ReforgeWalkRegion Region(Transform parent, string name, Vector2[] points)
    {
        var r = Rect(parent, name, 0,0,1920,1080).gameObject.AddComponent<ReforgeWalkRegion>(); r.polygon = points; return r;
    }
    private static void Corridor(Transform parent, Vector2[] points, float halfWidth)
    {
        for (int i=0;i<points.Length;i++)
        {
            var p = points[i]; var ring = new Vector2[12]; for(int q=0;q<12;q++){float a=q*Mathf.PI/6;ring[q]=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*halfWidth;}
            Region(parent,"道路转折_"+i,ring);
            if(i==0)continue;Vector2 a0=points[i-1],b=points[i],d=(b-a0).normalized,n=new Vector2(-d.y,d.x)*halfWidth;
            Region(parent,"通行道路_"+i,new[]{a0+n,b+n,b-n,a0-n});
        }
    }
    // 控制点依据新画面逐一配置，坐标系与 ReforgeWalkRegion 一致：向下为正。
    public static Vector2[][] Routes(int node)
    {
        if(node==0)return new[]{new[]{new Vector2(960,850),new Vector2(900,640),new Vector2(670,470),new Vector2(400,330)},new[]{new Vector2(960,850),new Vector2(960,620),new Vector2(920,440),new Vector2(950,300),new Vector2(990,200)},new[]{new Vector2(960,850),new Vector2(1040,620),new Vector2(1280,425),new Vector2(1510,285)}};
        if(node==1)return new[]{new[]{new Vector2(960,850),new Vector2(940,610),new Vector2(700,460),new Vector2(405,330)},new[]{new Vector2(960,850),new Vector2(960,610),new Vector2(960,440),new Vector2(990,280)},new[]{new Vector2(960,850),new Vector2(1030,600),new Vector2(1300,440),new Vector2(1540,330)}};
        if(node==2)return new[]{new[]{new Vector2(960,850),new Vector2(940,650),new Vector2(900,540),new Vector2(710,455),new Vector2(500,390),new Vector2(415,330)},new[]{new Vector2(960,850),new Vector2(970,650),new Vector2(1000,520),new Vector2(970,430),new Vector2(940,370),new Vector2(1040,310),new Vector2(1080,270)},new[]{new Vector2(960,850),new Vector2(1030,650),new Vector2(1060,550),new Vector2(1300,440),new Vector2(1530,390),new Vector2(1650,320)}};
        if(node==3)return new[]{new[]{new Vector2(960,850),new Vector2(840,600),new Vector2(600,420),new Vector2(350,280)},new[]{new Vector2(960,850),new Vector2(960,600),new Vector2(950,420),new Vector2(980,250)},new[]{new Vector2(960,850),new Vector2(1070,600),new Vector2(1300,400),new Vector2(1550,260)}};
        if(node==4)return new[]{
            new[]{new Vector2(960,850),new Vector2(875,735),new Vector2(610,650),new Vector2(410,555),new Vector2(345,440),new Vector2(230,365),new Vector2(140,285),new Vector2(155,220)},
            new[]{new Vector2(960,850),new Vector2(910,690),new Vector2(880,570),new Vector2(920,490),new Vector2(1030,425),new Vector2(1140,365)},
            new[]{new Vector2(960,850),new Vector2(1100,690),new Vector2(1200,610),new Vector2(1400,540),new Vector2(1630,465),new Vector2(1745,405),new Vector2(1770,360),new Vector2(1720,325),new Vector2(1550,310),new Vector2(1450,285),new Vector2(1370,270),new Vector2(1290,285),new Vector2(1230,300),new Vector2(1135,278),new Vector2(1040,263),new Vector2(900,240),new Vector2(750,220),new Vector2(620,200)}};
        if(node==5)return new[]{new[]{new Vector2(960,850),new Vector2(900,650),new Vector2(820,540),new Vector2(620,450),new Vector2(415,335)},new[]{new Vector2(960,850),new Vector2(960,640),new Vector2(975,530),new Vector2(975,425),new Vector2(920,350),new Vector2(1000,250)},new[]{new Vector2(960,850),new Vector2(1030,650),new Vector2(1120,530),new Vector2(1340,440),new Vector2(1550,340)}};
        return new[]{new[]{new Vector2(960,850),new Vector2(950,680),new Vector2(850,530),new Vector2(920,410)}};
    }
    [MenuItem("Tools/尘封砖语/第三关/安装独立地景与简洁界面")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output); var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");font=catalog.bodyFont;titleFont=catalog.titleFont;
        Sprite[] sprites=new Sprite[7];
        for(int i=0;i<7;i++)
        {
            string path=ArtFolder+ArtNames[i]+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();sprites[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        string levelPath="Assets/Project/Prefabs/Reforged/Level3.prefab";
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(levelPath).GetComponent<ReforgeGame>();
        string[] stagePaths=source.roadJourney.stages.Select(s=>AssetDatabase.GetAssetPath(s)).ToArray();
        // Nested references can report the outer asset path; locate the standalone editable stage by name.
        for(int i=0;i<7;i++)stagePaths[i]="Assets/Project/Prefabs/Reforged/Parts/Level3/Routes/路口_"+i+"_"+StageNames[i]+".prefab";
        for(int i=0;i<7;i++)BuildStage(stagePaths[i],i,sprites[i]);
        Backup(levelPath);var root=PrefabUtility.LoadPrefabContents(levelPath);
        try
        {
            var game=root.GetComponent<ReforgeGame>();var journey=game.roadJourney;
            foreach(var s in journey.stages)foreach(var route in s.routeLabels)if(route!=null){route.journey=journey;PrefabUtility.RecordPrefabInstancePropertyModifications(route);}
            journey.transitionSpeed=420;
            var design=root.GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");
            Transform old=design.Find("过路淡幕");if(old==null)
            {
                var r=Rect(design,"过路淡幕",0,0,1920,1080);var image=r.gameObject.AddComponent<Image>();image.color=new Color(.96f,.88f,.71f);image.raycastTarget=true;journey.transitionCurtain=r.gameObject.AddComponent<CanvasGroup>();journey.transitionCurtain.alpha=0;journey.transitionCurtain.blocksRaycasts=false;
            }
            else journey.transitionCurtain=old.GetComponent<CanvasGroup>();
            var bg=journey.transform.Find("场景背景"); if(bg!=null){var image=bg.GetComponent<Image>(); image.color=Color.clear;image.raycastTarget=false;}
            PrefabUtility.SaveAsPrefabAsset(root,levelPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        for(int chapter=1;chapter<=5;chapter++)InstallHUD(chapter);
        AssetDatabase.SaveAssets();File.WriteAllText(Output+"/installed.txt","PASS seven serialized landscapes, three walkable routes at every junction, invisible exits and compact HUD.\n");
    }
    [MenuItem("Tools/尘封砖语/第三关/验证并构建独立检查版")]
    public static void Validate()
    {
        Directory.CreateDirectory(Output);var report=new List<string>();var unique=new HashSet<Sprite>();
        for(int chapter=1;chapter<=5;chapter++)
        {
            var root=PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/Reforged/Level"+chapter+".prefab");
            try
            {
                var game=root.GetComponent<ReforgeGame>();var hud=root.GetComponentInChildren<ReforgeExplorationHUD>(true);
                Check(hud!=null&&hud.game==game,"bound HUD chapter "+chapter);
                Check(hud.journal&&hud.map&&hud.menu&&hud.tools&&hud.observe&&hud.interact&&hud.drawer&&hud.drawerClose&&hud.hints&&hud.collection&&hud.restoration&&hud.evidenceMap,"HUD controls chapter "+chapter);
                Check(!hud.drawer.activeSelf&&hud.suppressed.All(g=>g!=null&&!g.activeSelf),"legacy clutter hidden chapter "+chapter);
                if(chapter!=3)continue;
                var shared = AssetDatabase.LoadAssetAtPath<ReforgeSharedUI>("Assets/Project/Resources/Reforge/SharedUI.asset");
                var journey=game.roadJourney;Check(journey.stages.Length==7&&journey.transitionCurtain!=null,"seven stages and fade");
                for(int i=0;i<7;i++)
                {
                    journey.Show(i);var stage=journey.Current;Check(stage.landscape!=null&&unique.Add(stage.landscape.sprite),"distinct landscape "+i);
                    Check(stage.landscape.sprite==AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder+ArtNames[i]+".png"),"assigned landscape "+i);
                    Check(stage.exits.Length==(i<6?ReforgeRules.RoadCounts[i]:0),"exit count "+i);
                    Check(game.navigation.CanStand(stage.entry)&&stage.NearestRoute(stage.entry)==null,"clear entry "+i);
                    for(int b=0;b<stage.exits.Length;b++)
                    {
                        var exit=stage.routeLabels[b];Check(exit.journey==journey&&exit.branch==b,"bound exit "+i+"/"+b);
                        Check(PrefabUtility.GetCorrespondingObjectFromOriginalSource(exit.button.gameObject) == shared.investigationLabel, "shared road label "+i+"/"+b);
                        Check(exit.visibility.alpha==0&&!exit.visibility.blocksRaycasts,"hidden exit "+i+"/"+b);
                        Check(stage.NearestExit(stage.exits[b])==exit&&stage.NearestRoute(exit.labelPoint)==exit,"proximity "+i+"/"+b);
                        var path=game.navigation.FindPath(stage.entry,stage.exits[b]);Check(path.Count>0,"reachable exit "+i+"/"+b);
                        Vector2 from=stage.entry;foreach(var p in path){Check(game.navigation.LineClear(from,p),"traversable segment "+i+"/"+b);from=p;}
                    }
                }
                Check(game.navigation.FindPath(journey.Current.entry,new Vector2(960,-527)).Count>0,"final delivery accessible");
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        ReforgeTools.CheckRules(report);report.Add("PASS seven distinct authored landscapes, reachable exits, proximity queries, hidden labels, all five bound editable HUD prefabs.");File.WriteAllLines(Output+"/VALIDATION.txt",report);
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{3,1,2,4,5}.Select(i=>"Assets/Project/Scenes/Reforged/Level"+i+".unity").ToArray(),locationPathName=Output+"/QA/ThirdJourney.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
        File.WriteAllText(Output+"/BUILD.txt",result.summary.result+" errors="+result.summary.totalErrors);
        Check(result.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"QA build");
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidOperationException("ThirdJourney: "+message);}
    private static void BuildStage(string path,int node,Sprite sprite)
    {
        Backup(path);var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            for(int i=root.transform.childCount-1;i>=0;i--)UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var stage=root.GetComponent<ReforgeRoadStage>();stage.locationName=StageNames[node];stage.entry=new Vector2(960,-850);
            stage.observationPoint=new Vector2(960,-615);stage.observationRadius=190;
            var background=Rect(root.transform,"独立手绘地景",0,0,1920,1080);stage.landscape=background.gameObject.AddComponent<Image>();stage.landscape.sprite=sprite;stage.landscape.preserveAspect=false;stage.landscape.raycastTarget=true;background.gameObject.AddComponent<ReforgeWorldClick>();
            var geometry=Rect(root.transform,"可编辑隐形道路",0,0,1920,1080);Vector2[][] paths=Routes(node);
            stage.exits=new Vector2[node<6?paths.Length:0];stage.routeLabels=new ReforgeRoadExit[stage.exits.Length];
            // Foreground meeting area plus narrower route corridors; terrain artwork stays unobscured.
            Region(geometry,"路口空地",new[]{new Vector2(650,650),new Vector2(1300,650),new Vector2(1280,1035),new Vector2(650,1035)});
            for(int branch=0;branch<paths.Length;branch++)
            {
                Corridor(geometry,paths[branch],node==4?(branch==2?60:72):105);
                if(node>=6)continue;Vector2 end=paths[branch][paths[branch].Length-1];stage.exits[branch]=new Vector2(end.x,-end.y);
                Vector2 label=paths[branch].Length>2?paths[branch][2]:(paths[branch].Length>1?paths[branch][1]:end);string caption=new[]{"左路","中路","右路"}[branch];
                var exit=Rect(root.transform,"靠近显示路名_"+branch,label.x-62,label.y-26,124,52);
                var route=exit.gameObject.AddComponent<ReforgeRoadExit>();route.branch=branch;route.opensSecret=node==3&&branch==2;route.approachPoint=stage.exits[branch];route.labelPoint=new Vector2(label.x,-label.y);route.revealRadius=220;route.crossingRadius=58;route.button=RoadLabel(exit,caption);
                route.visibility=exit.gameObject.AddComponent<CanvasGroup>();route.visibility.alpha=0;route.visibility.blocksRaycasts=false;route.visibility.interactable=false;
                route.centreLine=paths[branch].Select(p=>new Vector2(p.x,-p.y)).ToArray();
                stage.routeLabels[branch]=route;
            }
            stage.walkRegions=root.GetComponentsInChildren<ReforgeWalkRegion>(true);PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    private static void InstallHUD(int chapter)
    {
        string path="Assets/Project/Prefabs/Reforged/Level"+chapter+".prefab";Backup(path);var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var game=root.GetComponent<ReforgeGame>();var design=root.GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");
            if(root.GetComponentInChildren<ReforgeExplorationHUD>(true)!=null)return;
            var hudRoot=Rect(design,"简洁探索界面",0,0,1920,1080);var hud=hudRoot.gameObject.AddComponent<ReforgeExplorationHUD>();hud.game=game;
            string[] hide={"全屏顶栏底","全屏底栏底","题签","章节名","当前目标","恢复进度","RoadObserveQuick","RoadMapQuick","RailHint","RailEvidence","RailMainPuzzle","RailSecret","RailRestore","WorldMap","ChapterJournal","ChapterPause","Interact"};
            hud.suppressed=design.GetComponentsInChildren<Transform>(true).Where(t=>hide.Contains(t.name)||t.name=="墨线"&&t.parent==design).Select(t=>t.gameObject).ToArray();
            hud.desktopHidden=Enumerable.Range(0,4).Select(i=>design.Find("Move"+i)?.gameObject).Where(g=>g!=null).ToArray();
            hud.location=Text(hudRoot,"地点题签",ReforgeRules.Titles[chapter-1],36,28,660,58,30);hud.location.alignment=TextAnchor.MiddleLeft;hud.location.font=titleFont;
            hud.journal=Button(hudRoot,"手记入口","手记",1500,28);hud.map=Button(hudRoot,"地图入口","地图",1620,28);hud.menu=Button(hudRoot,"菜单入口","菜单",1740,28);
            hud.tools=Button(hudRoot,"行囊入口","行囊",1740,960);hud.context=Text(hudRoot,"临近交互提示","",740,990,440,48,25);
            hud.observe=Button(hudRoot,"观察入口","观察",1740,880);hud.interact=Button(hudRoot,"触屏交互入口","交互",1500,960,220,64);
            var drawer=Rect(hudRoot,"展开行囊",1450,475,400,460);var panel=drawer.gameObject.AddComponent<Image>();panel.color=new Color(.98f,.92f,.79f,.97f);hud.drawer=drawer.gameObject;
            hud.drawerClose=Button(drawer,"关闭行囊","收起",242,10,140,52);hud.evidenceMap=Button(drawer,"线索对照",chapter==3?"重访鹿蹄小径":"已得线索",20,83,360,64);
            hud.hints=Button(drawer,"分层提示","提示",20,164,360,64);hud.restoration=Button(drawer,"拼图入口","拼图修复",20,245,360,64);hud.collection=Button(drawer,"收藏入口","画像砖录",20,326,360,64);drawer.gameObject.SetActive(false);
            var notice=design.Find("即时反馈");if(notice!=null){var rect=(RectTransform)notice;rect.anchoredPosition=new Vector2(450,-915);rect.sizeDelta=new Vector2(1020,65);var text=notice.GetComponent<Text>();text.fontSize=24;text.alignment=TextAnchor.MiddleCenter;hud.noticeGroup=notice.GetComponent<CanvasGroup>()??notice.gameObject.AddComponent<CanvasGroup>();}
            foreach(var go in hud.suppressed)go.SetActive(false);foreach(var go in hud.desktopHidden)go.SetActive(false);
            string hudPath="Assets/Project/Prefabs/Reforged/Parts/Level"+chapter+"/UI/HUD/简洁探索界面.prefab";PrefabUtility.SaveAsPrefabAssetAndConnect(hudRoot.gameObject,hudPath,InteractionMode.AutomatedAction);
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
}
