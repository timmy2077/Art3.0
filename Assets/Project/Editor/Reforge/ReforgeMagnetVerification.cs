using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Runs in Unity Editor play mode. Never invokes BuildPipeline or writes a player package.</summary>
[InitializeOnLoad]
public static class ReforgeMagnetVerification
{
    private const string Key="Reforge.MagnetVerification";
    private const string Output="Artifacts/Reforge/CowNavigationQA";
    private static readonly List<string> report=new List<string>();
    private static int phase;
    private static double readyAt;
    static ReforgeMagnetVerification(){EditorApplication.update+=Update;Application.logMessageReceived+=Log;}
    public static void Verify()
    {
        ReforgeMagnetTools.Apply();Directory.CreateDirectory(Output);File.WriteAllText(Output+"/STATUS.txt","Entering editor play mode; no build.");
        foreach(string file in new[]{"PASS.txt","FAILED.txt","ERRORS.txt"})if(File.Exists(Output+"/"+file))File.Delete(Output+"/"+file);
        SessionState.SetBool(Key,true);SessionState.SetString(Key+".start",DateTime.UtcNow.ToString("o"));SessionState.SetBool(Key+".stop",false);
        EditorSceneManager.OpenScene("Assets/Project/Scenes/Reforged/Level1.unity",OpenSceneMode.Single);EditorApplication.EnterPlaymode();
    }
    private static void Log(string text,string stack,LogType type)
    {
        if(SessionState.GetBool(Key,false)&&(type==LogType.Exception||type==LogType.Error||type==LogType.Assert))File.AppendAllText(Output+"/ERRORS.txt",text+"\n"+stack+"\n");
    }
    private static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;
        if(SessionState.GetBool(Key+".stop",false)){
            if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)return;bool failed=File.Exists(Output+"/FAILED.txt");SessionState.SetBool(Key,false);EditorApplication.Exit(failed?2:0);return;
        }
        DateTime started;if(DateTime.TryParse(SessionState.GetString(Key+".start",""),out started)&&(DateTime.UtcNow-started.ToUniversalTime()).TotalSeconds>180){Finish(new Exception("Editor verification timed out."));return;}
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try{
            var game=UnityEngine.Object.FindObjectOfType<ReforgeGame>();if(game==null||game.State==null||game.Walker==null||ReforgeTestBench.Instance==null)return;
            if(phase==0){if(readyAt==0){readyAt=EditorApplication.timeSinceStartup+.3;return;}if(EditorApplication.timeSinceStartup<readyAt)return;Application.runInBackground=true;Check(game);ReforgeTestBench.Instance.Toggle();phase=1;readyAt=EditorApplication.timeSinceStartup+.1;return;}
            if(phase==1&&EditorApplication.timeSinceStartup>=readyAt){var yard=game.farmYard;Vector2 before=yard.whiteCow.anchoredPosition;game.Walker.Teleport(before-Vector2.right*150);yard.TickMovement(Time.unscaledTime+100,1f/60);Require(yard.whiteCow.anchoredPosition==before,"Opening unified testbench pauses cow movement");ReforgeTestBench.Instance.Toggle();phase=2;readyAt=EditorApplication.timeSinceStartup+.1;return;}
            if(phase==2&&EditorApplication.timeSinceStartup>=readyAt){Require(!File.Exists(Output+"/ERRORS.txt"),"No Unity errors during verification");report.Add("PASS unified bench pauses play and remains the only launcher");Finish(null);}
        }catch(Exception error){Finish(error);}
    }
    private static void Check(ReforgeGame game)
    {
        Require(SaveManager.VerificationMode,"Verification uses an isolated save");DataSystem.instance.ClearAllData();game.PrepareTestStage(true);game.Walker.blocked=false;
        var bench=ReforgeTestBench.Instance;
        Require(UnityEngine.Object.FindObjectsOfType<ReforgeTestBench>().Length==1&&UnityEngine.Object.FindObjectsOfType<DebugUnlockPanel>().Length==0,"Exactly one test tool");
        Require(bench.unlockChapters.Length==5&&bench.unlockChapters.All(b=>b!=null)&&bench.unlockAll!=null,"Merged per-chapter and all-unlock controls");
        Require(bench.chapters.Length==5&&bench.chapters.All(b=>b!=null)&&bench.tools.Length==11,"Existing jump and puzzle controls retained");
        bool[] beforeBricks=ReforgeRules.BrickIds.Select(id=>DataSystem.instance.IsBrickUnlocked(id)).ToArray();
        bench.unlockChapters[4].onClick.Invoke();Require(DataSystem.instance.IsLevelUnlocked(5),"Merged unlock-five button works");bench.unlockAll.onClick.Invoke();for(int i=1;i<=5;i++)Require(DataSystem.instance.IsLevelUnlocked(i),"Unlock all works");for(int i=0;i<beforeBricks.Length;i++)Require(DataSystem.instance.IsBrickUnlocked(ReforgeRules.BrickIds[i])==beforeBricks[i],"Unlocking does not change collection rewards");
        report.Add("PASS one launcher, jump/puzzle/reset/prepare retained, per-chapter and all-unlock work without collection rewards");
        Require(game.mapDimensions==ReforgeFarmLayout.Size&&game.navigation.mapSize==game.mapDimensions,"Farm extents match compact painting");
        Require(game.mapDimensions.x*game.mapDimensions.y==2*1920*1080,"Total area is exactly twice, not four times");
        var painting=game.navigation.transform.Find("场景背景").GetComponent<Image>();
        Require(painting.rectTransform.sizeDelta==game.mapDimensions&&painting.type==Image.Type.Simple&&painting.rectTransform.localScale==Vector3.one,"One complete selected painting with no tiled extension");
        Require(game.navigation.transform.Find("地图地面")==null,"Old tiled fill removed");
        Require(((RectTransform)game.Walker.transform).sizeDelta==new Vector2(135,180),"Player retains original size");Require(game.farmYard.whiteCow.sizeDelta==new Vector2(220,130)&&game.farmYard.blackCow.sizeDelta==new Vector2(220,130),"Cows retain original size");
        var yard=game.farmYard;var fences=yard.penRoot;
        Require(fences!=null&&fences.GetComponentsInChildren<Image>(true).Any(i=>i.sprite==game.art.farmFence),"Original wood fence sprite restored");
        Require(fences.GetComponentsInChildren<ReforgeInkPath>(true).All(i=>i.name=="手绘圆纹"||i.GetComponentInParent<Button>()!=null),"Timber fence uses sprites; ink paths only mark targets and button edges");
        Require(game.navigation.regions.Count(r=>r.name.Contains("围栏"))==2,"Only two entry-side blockers; no perimeter fence");
        Require(!ReforgeFarmLayout.Pen.Contains(new Vector2(yard.whiteSpawn.x,-yard.whiteSpawn.y))&&!ReforgeFarmLayout.Pen.Contains(new Vector2(yard.blackSpawn.x,-yard.blackSpawn.y)),"Both cows start outside the small pen");
        foreach(var spot in new[]{new Vector2(.29f,.36f),new Vector2(.39f,.32f),new Vector2(.59f,.51f),new Vector2(.44f,.53f),new Vector2(.95f,.34f),new Vector2(.87f,.42f)}){
            var target=new Vector2(spot.x*game.mapDimensions.x,-spot.y*game.mapDimensions.y-95);Require(game.navigation.CanStand(target),"Hotspot arrival is traversable: "+target);Require(game.navigation.FindPath(game.playerStart,target).Count>0,"Every hotspot reachable from spawn: "+target);
        }
        Require(!game.navigation.CanStand(new Vector2(700,-300))&&!game.navigation.CanStand(new Vector2(1700,-350)),"Cannot walk through watermill or fields");
        report.Add("PASS 2700x1536 exactly twice original area; selected full painting; no tiled fill or outer fences; original wood pen; unchanged player and cow sizes; all six hotspots reachable");
        Require(yard.whiteCow.pivot==new Vector2(.5f,0)&&yard.blackCow.pivot==new Vector2(.5f,0),"Cows are anchored at feet, not above their bodies");
        Require(yard.CanCowStand(yard.whiteCow.anchoredPosition)&&yard.CanCowStand(yard.blackCow.anchoredPosition),"Both initial bodies fit walkable ground");
        float now=Time.unscaledTime+10;
        yard.whiteCow.anchoredPosition=yard.whiteSpawn;yard.blackCow.anchoredPosition=yard.blackSpawn;yard.StopFeeding();game.Walker.Teleport(yard.whiteSpawn-Vector2.right*150);Vector2 initial=yard.whiteCow.anchoredPosition;yard.TickMovement(now,1f/60);
        Vector2 wandered=yard.whiteCow.anchoredPosition;Require(Vector2.Distance(initial,wandered)<=yard.wanderSpeed/60+.01f,"Approaching cow only wanders at normal speed");Require(yard.CanCowStand(wandered),"Entire wandering cow fits ground");
        Require(!yard.CanCowStand(new Vector2(2500,-1050))&&game.navigation.CanStand(new Vector2(2500,-1050)),"Wide cow stops earlier than narrow player at right fence");
        foreach(var route in new[]{new[]{new Vector2(2250,-1050),new Vector2(2800,-1050)},new[]{new Vector2(2200,-1050),new Vector2(2200,-700)},new[]{new Vector2(2200,-1050),new Vector2(2200,-1350)}}){Vector2 end=yard.TraceCow(route[0],route[1]);Require(end!=route[1]&&yard.CanCowStand(end),"Full body cannot cross pen edge: "+end);}
        Require(yard.TraceCow(new Vector2(1500,-1050),new Vector2(2100,-1050)).x<1700,"Closed door blocks cow body before image touches timber");
        Require(yard.closedGateVisual.activeSelf&&yard.gateBlocker.gameObject.activeSelf,"Closed gate picture and collision agree");
        ReforgeCompactFarmTools.PreviewGame(game,"cow-gate-closed.png");
        var gateButton=yard.penRoot.GetComponentInChildren<ReforgeFarmGateButton>(true);Require(gateButton!=null,"Entrance has direct clickable gate control");game.Walker.Teleport(new Vector2(1500,-1050));gateButton.GetComponent<Button>().onClick.Invoke();
        Require(yard.GateOpen&&!yard.closedGateVisual.activeSelf&&!yard.gateBlocker.gameObject.activeSelf,"Direct field button opens actual visible 320-unit gap");
        Require(yard.TraceCow(new Vector2(1500,-1050),new Vector2(2100,-1050))==new Vector2(2100,-1050),"Cow body can traverse the open doorway");
        game.Walker.Teleport(yard.Entrance);gateButton.GetComponent<Button>().onClick.Invoke();Require(yard.GateOpen,"Gate cannot close on the player");
        game.Walker.Teleport(new Vector2(1500,-1050));Vector2 beforeGateTest=yard.whiteCow.anchoredPosition;yard.whiteCow.anchoredPosition=yard.Entrance;gateButton.GetComponent<Button>().onClick.Invoke();Require(yard.GateOpen,"Gate cannot close on a cow body");yard.whiteCow.anchoredPosition=beforeGateTest;
        ReforgeCompactFarmTools.PreviewGame(game,"cow-gate-open.png");
        Vector2 rootPosition=yard.penRoot.anchoredPosition,penTarget=yard.Target(0),door=yard.Entrance;Vector2 offset=new Vector2(-180,-40);yard.penRoot.anchoredPosition+=offset;
        Require(Vector2.Distance(yard.Target(0),penTarget+offset)<.05f&&Vector2.Distance(yard.Entrance,door+offset)<.05f,"Moving pen moves target and entrance markers");
        Require(!game.navigation.CanStand(new Vector2(2400,-1050))&&game.navigation.CanStand(new Vector2(2580,-1050)),"Moving pen moves real collision and releases previous fence location");
        yard.penRoot.anchoredPosition=rootPosition;
        report.Add("PASS foot anchors, full-body collision at every fence, direct visible open gate, cow-sized doorway, and pen/door/target/collision move together");
        var obstacleGo=new GameObject("QA narrow movable obstacle",typeof(RectTransform),typeof(ReforgeWalkRegion));obstacleGo.transform.SetParent(game.navigation.transform,false);var rect=(RectTransform)obstacleGo.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=game.mapDimensions;
        var obstacle=obstacleGo.GetComponent<ReforgeWalkRegion>();obstacle.blocked=true;obstacle.polygon=new[]{new Vector2(1300,830),new Vector2(1308,830),new Vector2(1308,1100),new Vector2(1300,1100)};game.navigation.RefreshRegions();
        Require(!game.navigation.CanStand(new Vector2(1304,-1000))&&!yard.CanCowStand(new Vector2(1250,-1000)),"Player and cow both use added obstacle");
        Require(yard.TraceCow(new Vector2(1100,-1000),new Vector2(1500,-1000)).x<1200,"Instant jump traces full body across narrow obstacles");
        rect.anchoredPosition=new Vector2(120,0);Require(game.navigation.CanStand(new Vector2(1304,-1000))&&!game.navigation.CanStand(new Vector2(1424,-1000)),"Moving a region changes real navigation, not only gizmos");
        UnityEngine.Object.DestroyImmediate(obstacleGo);game.navigation.RefreshRegions();
        Require(game.navigation.CanStand(new Vector2(430,-1240)),"Lower-left painted entry road is now walkable");
        report.Add("PASS player and cows share edited obstacle polygons; transformed region collision follows Scene handles; lower-left road connected");
        game.PrepareTestStage(true);yard.Guide(0);Require(yard.guiding==-1,"Food cannot bypass water/drain prerequisite");
        game.PrepareTestStage(false);game.Walker.Teleport(new Vector2(1500,-1050));yard.Guide(0);Require(yard.guiding==0&&yard.GateOpen,"White food mode selects cow and opens corresponding gate");
        Lead(game,yard,0,ref now,new Vector2(1550,-1050),new Vector2(1920,-1050),new Vector2(2250,-1050),new Vector2(2490,-1050));
        Require(game.State.values[5]==1&&yard.IsParked(0),"Food-led white cow reaches far target through doorway");
        game.Walker.Teleport(new Vector2(1540,-1220));yard.Guide(1);Require(yard.guiding==1,"Black food mode selects correct cow");
        Lead(game,yard,1,ref now,new Vector2(1550,-1070),new Vector2(1920,-1050),new Vector2(2240,-1050));
        Require(game.State.values[5]==1&&game.State.values[6]==1&&yard.IsParked(1),"Food-led black cow reaches near target without unseating white cow");
        Require(game.Act("plough.connect").success,"Feed route completes actual ordered two-cow puzzle");
        Vector2 docked=yard.whiteCow.anchoredPosition;game.Walker.Teleport(docked-Vector2.right*130);yard.TickRepulsion(now+1);Require(yard.whiteCow.anchoredPosition==docked,"Docked cow stays secured while player moves nearby");
        ReforgeCompactFarmTools.PreviewGame(game,"cow-fed-both-docked.png");
        report.Add("PASS real food following from spawns, full-body path tracing, ordered white/black entry, no cow overlap, docking and plough completion");
        game.Open("map");game.Close();game.Open("water");game.Close();game.Open("cows");game.Close();game.Open("restore");game.Close();
        report.Add("PASS map, water puzzle, cows panel and jigsaw bind existing editable prefabs");
        for(int chapter=2;chapter<=5;chapter++){
            var other=PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/Reforged/Level"+chapter+".prefab");
            try{var level=other.GetComponent<ReforgeGame>();var nav=level.navigation;nav.RefreshRegions();if(chapter==3){var stage=level.roadJourney.stages[0];foreach(var road in level.roadJourney.stages)road.gameObject.SetActive(road==stage);nav.RefreshRegions();if(!nav.CanStand(stage.entry))File.WriteAllText(Output+"/third-navigation-diagnostic.txt","entry="+stage.entry+" map="+nav.mapSize+" rootActive="+other.activeInHierarchy+" nav="+nav.gameObject.activeInHierarchy+" stage="+stage.gameObject.activeInHierarchy+"\n"+string.Join("\n",nav.regions.Select(r=>r.name+" active="+r.gameObject.activeInHierarchy+" blocked="+r.blocked+" contains="+r.Contains(stage.entry)+" first="+r.MapVertex(0)+" transform="+r.transform.localPosition+" parent="+r.transform.parent.name)));Require(nav.CanStand(stage.entry),"Chapter three entry is still traversable");foreach(var exit in stage.exits)Require(nav.FindPath(stage.entry,exit).Count>0,"Chapter three exits remain reachable");}else Require(nav.CanStand(level.playerStart),"Chapter "+chapter+" spawn remains traversable");}
            finally{PrefabUtility.UnloadPrefabContents(other);}
        }
        report.Add("PASS chapters 2/4/5 spawn navigation and chapter 3 first-road exits remain valid with local polygon transforms");
        // Leave a close unparked cow for the next editor-frame pause assertion.
        yard.Return(0);game.Walker.Teleport(yard.whiteCow.anchoredPosition-Vector2.right*150);
    }
    private static void Lead(ReforgeGame game,ReforgeFarmYard yard,int index,ref float now,params Vector2[] waypoints)
    {
        foreach(Vector2 waypoint in waypoints){
            game.Walker.Teleport(waypoint);
            for(int tick=0;tick<400&&!yard.IsParked(index);tick++){
                Vector2 before=(index==0?yard.whiteCow:yard.blackCow).anchoredPosition;now+=.05f;yard.TickRepulsion(now,.05f);Vector2 after=(index==0?yard.whiteCow:yard.blackCow).anchoredPosition;
                Require(yard.CanCowStand(after)&&yard.TraceCow(before,after)==after,"Every food-follow step respects whole-body obstacles");
                Require(Mathf.Abs(yard.whiteCow.anchoredPosition.x-yard.blackCow.anchoredPosition.x)>=yard.bodyHalfSize.x*2+9||Mathf.Abs(yard.whiteCow.anchoredPosition.y-yard.blackCow.anchoredPosition.y)>=yard.bodyHalfSize.y*2+7,"Cows do not occupy each other's bodies");
                if(Vector2.Distance(after,game.Walker.Position)<=yard.feedStopDistance+2)break;
            }
        }
    }
    private static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    private static void Finish(Exception error)
    {
        if(error!=null)File.WriteAllText(Output+"/FAILED.txt",error.ToString());else File.WriteAllLines(Output+"/PASS.txt",report.Concat(new[]{"Editor play-mode verification only. No player build or archive."}));
        SessionState.SetBool(Key+".stop",true);EditorApplication.ExitPlaymode();
    }
}





