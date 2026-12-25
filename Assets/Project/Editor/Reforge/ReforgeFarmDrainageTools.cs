using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Explicit authoring only. Keeps flood appearance and collision in the same serialized prefab.</summary>
[InitializeOnLoad]
public static class ReforgeFarmDrainageTools
{
    private static double nextLiveCowReport;
    static ReforgeFarmDrainageTools(){EditorApplication.update+=ReportLiveCows;}
    [Serializable] private sealed class LiveCowReport
    {
        public string utc,scene,reason;
        public bool playing,walkerBlocked,testBenchOpen,waterPassable,waterBlockerActive,drained,bound;
        public int guiding,whiteRoutePoints,blackRoutePoints;
        public float water;
        public Vector2 player,white,black,half,offset;
        public string[] whiteBlockers,blackBlockers;
    }
    private static void ReportLiveCows()
    {
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<nextLiveCowReport)return;nextLiveCowReport=EditorApplication.timeSinceStartup+2;
        var game=UnityEngine.Object.FindObjectOfType<ReforgeGame>();if(game==null||game.chapter!=1||game.home||game.menu||game.State==null||game.farmYard==null||game.Walker==null)return;
        var yard=game.farmYard;var flood=yard.flood;var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var routes=typeof(ReforgeFarmYard).GetField("feedPaths",flags).GetValue(yard) as List<Vector2>[];
        var report=new LiveCowReport{utc=DateTime.UtcNow.ToString("o"),scene=game.gameObject.scene.path,playing=true,player=game.Walker.Position,white=yard.whiteCow.anchoredPosition,black=yard.blackCow.anchoredPosition,half=yard.bodyHalfSize,offset=yard.bodyOffset,guiding=yard.guiding,walkerBlocked=game.Walker.blocked,testBenchOpen=ReforgeTestBench.IsOpen,drained=game.State.done[2],waterPassable=yard.CrossingReady,water=flood!=null?flood.WaterAmount:-1,waterBlockerActive=flood!=null&&flood.waterBlocker.gameObject.activeInHierarchy,bound=typeof(ReforgeFarmYard).GetField("game",flags).GetValue(yard)!=null,whiteRoutePoints=routes!=null?routes[0].Count:-1,blackRoutePoints=routes!=null?routes[1].Count:-1};
        var regions=game.navigation.GetComponentsInChildren<ReforgeWalkRegion>(true);
        report.whiteBlockers=regions.Where(r=>r.blocked&&r.enabled&&r.gameObject.activeInHierarchy&&r.IntersectsBody(report.white+report.offset,report.half)).Select(r=>r.name).ToArray();
        report.blackBlockers=regions.Where(r=>r.blocked&&r.enabled&&r.gameObject.activeInHierarchy&&r.IntersectsBody(report.black+report.offset,report.half)).Select(r=>r.name).ToArray();
        report.reason=!report.bound?"cow controller lost runtime binding":report.guiding<0?"not holding feed":report.walkerBlocked||report.testBenchOpen?"movement paused by overlay or bench":!report.waterPassable?"water crossing still blocked":(report.guiding==0?report.whiteRoutePoints:report.blackRoutePoints)==0?"guided cow has no pending path":"following a path";
        const string folder="Artifacts/FarmDrainage/LiveCowState";Directory.CreateDirectory(folder);File.WriteAllText(folder+"/latest.json",JsonUtility.ToJson(report,true));File.AppendAllText(folder+"/timeline.jsonl",JsonUtility.ToJson(report)+"\n");
    }
    public const string Output="Artifacts/FarmDrainage";
    private const string Level="Assets/Project/Prefabs/Reforged/Level1.prefab";
    private const string Art="Assets/Project/Art/Environment/FirstFarm/Drainage/";
    [Serializable] private sealed class FloodContour { public Vector2[] points; }
    private static void Backup(string path){if(!File.Exists(path))return;string dest=Output+"/Before/"+path;if(File.Exists(dest))return;Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(path,dest);}
    private static RectTransform Rect(Transform parent,string name)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=ReforgeFarmLayout.Size;return rect;
    }
    [MenuItem("Tools/尘封砖语/第一关/安装砖画牛群与可排水牛道")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output);Backup(Level);Backup("Assets/Project/Resources/Reforge/Catalog.asset");
        foreach(string path in Directory.GetFiles("Assets/Project/Prefabs/Reforged/Parts/Level1/","*.prefab",SearchOption.AllDirectories))Backup(path);
        foreach(string path in Directory.GetFiles(Art,"*.png"))
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        var art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");art.backgrounds[0]=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"farm-brick-dry.png");
        if(art.backgrounds[0]==null)throw new InvalidOperationException("缺少简洁农场底图。");EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
        ReforgeCompactFarmTools.Apply();
        var root=PrefabUtility.LoadPrefabContents(Level);
        try
        {
            var game=root.GetComponent<ReforgeGame>();var world=game.navigation.transform;var old=world.Find("牛道积水与退水_可编辑");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var water=Rect(world,"牛道积水与退水_可编辑");water.SetSiblingIndex(world.Find("场景背景").GetSiblingIndex()+1);
            var controller=water.gameObject.AddComponent<ReforgeFarmFlood>();controller.game=game;controller.crossing=ReforgeFarmLayout.FloodChannel;
            var image=water.gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"cattle-flood-overlay.png");image.raycastTarget=false;image.preserveAspect=false;controller.floodWater=image;
            controller.waterVisibility=water.gameObject.AddComponent<CanvasGroup>();controller.waterVisibility.blocksRaycasts=false;controller.waterVisibility.interactable=false;
            var obstacle=Rect(water,"未排水时禁止人物和牛通过");controller.waterBlocker=obstacle.gameObject.AddComponent<ReforgeWalkRegion>();controller.waterBlocker.blocked=true;
            controller.waterBlocker.polygon=JsonUtility.FromJson<FloodContour>(File.ReadAllText(Art+"flood-contour.json")).points;
            game.farmYard.flood=controller;game.farmYard.wanderArea=ReforgeFarmLayout.CowMeadow;game.farmYard.wanderSpeed=72;PrefabUtility.RecordPrefabInstancePropertyModifications(game.farmYard);
            game.farmYard.whiteCow.anchoredPosition=ReforgeFarmLayout.WhiteSpawn;game.farmYard.blackCow.anchoredPosition=ReforgeFarmLayout.BlackSpawn;
            // The shelf objects were baked in the old backdrop; they are absent from the new sprite.
            game.navigation.RefreshRegions();PrefabUtility.SaveAsPrefabAsset(root,Level);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();Validate();File.WriteAllText(Output+"/INSTALLED.txt","PASS simple brick farm, shed removed, cows on left meadow, visible flood blocks both bodies until drainage, dry crossing connects right-bank controls and pen, wandering without feed.");
    }
    public static void Validate()
    {
        var root=PrefabUtility.LoadPrefabContents(Level);
        try
        {
            var game=root.GetComponent<ReforgeGame>();var nav=game.navigation;var yard=game.farmYard;var flood=yard.flood;
            Check(game.playerStart==ReforgeFarmLayout.Start&&yard.whiteSpawn==ReforgeFarmLayout.WhiteSpawn&&yard.blackSpawn==ReforgeFarmLayout.BlackSpawn,"spawn positions");
            Check(flood!=null&&flood.floodWater.sprite!=null&&flood.waterBlocker.blocked,"authored flood visuals and collider");
            Check(nav.CanStand(game.playerStart),"right bank spawn");Check(nav.CanStand(yard.whiteSpawn+yard.bodyOffset,yard.bodyHalfSize)&&nav.CanStand(yard.blackSpawn+yard.bodyOffset,yard.bodyHalfSize),"left bank cow bodies");
            Check(nav.FindPath(game.playerStart,new Vector2(450,-1100)).Count==0,"no pre-drain route to cattle");
            Check(nav.FindPath(game.playerStart,new Vector2(1242,-771)).Count>0,"water controls accessible from right bank");
            flood.waterBlocker.gameObject.SetActive(false);nav.RefreshRegions();
            Check(nav.FindPath(game.playerStart,new Vector2(450,-1100)).Count>0,"drained crossing accessible");
            yard.gateBlocker.gameObject.SetActive(false);nav.RefreshRegions();
            Check(nav.FindPath(yard.whiteSpawn+yard.bodyOffset,yard.Target(0)+yard.bodyOffset,yard.bodyHalfSize).Count>0,"full white cow fits crossing and pen entrance");
            Check(nav.FindPath(yard.blackSpawn+yard.bodyOffset,yard.Target(1)+yard.bodyOffset,yard.bodyHalfSize).Count>0,"full black cow fits crossing and pen entrance");
            File.WriteAllText(Output+"/VALIDATION.txt","PASS initial flood disconnects both banks; player and full cow bodies become connected after drainage; water control reachable before drainage.");
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    [MenuItem("Tools/尘封砖语/第一关/构建可排水牛道检查版")]
    public static void BuildQA()
    {
        Validate();var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Project/Scenes/Reforged/Level1.unity","Assets/Project/Scenes/Reforged/Level3.unity","Assets/Project/Scenes/Select.unity"},locationPathName=Output+"/QA/FarmDrainage.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});File.WriteAllText(Output+"/BUILD.txt",result.summary.result+" errors="+result.summary.totalErrors);Check(result.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"QA build");
    }
    public static void InstallAndBuild(){Install();BuildQA();}
    public static void Preview()
    {
        Directory.CreateDirectory(ReforgeCompactFarmTools.Output);var root=PrefabUtility.LoadPrefabContents(Level);
        try
        {
            var game=root.GetComponent<ReforgeGame>();game.farmYard.flood.waterVisibility.alpha=1;
            ReforgeCompactFarmTools.PreviewGame(game,"drainage-wet-overview.png");
            game.farmYard.flood.waterVisibility.alpha=0;
            ReforgeCompactFarmTools.PreviewGame(game,"drainage-dry-overview.png");
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    private static void Check(bool pass,string message){if(!pass)throw new InvalidOperationException("FarmDrainage: "+message);}
}
