using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ReforgeRoadTravelVerification
{
    private const string Key="Reforge.RoadTravelVerification";
    private const string Output="Artifacts/Reforge/RoadTravelQA";
    private static IEnumerator runner;
    private static readonly List<string> report=new List<string>();
    private static readonly List<double> timings=new List<double>();
    static ReforgeRoadTravelVerification(){EditorApplication.update+=Update;Application.logMessageReceived+=Log;}
    public static void Verify()
    {
        Directory.CreateDirectory(Output);foreach(string name in new[]{"PASS.txt","FAILED.txt","ERRORS.txt"})if(File.Exists(Output+"/"+name))File.Delete(Output+"/"+name);
        CheckAuthoring();SessionState.SetString(Key+".authoring",report.Last());SessionState.SetBool(Key,true);SessionState.SetBool(Key+".stop",false);SessionState.SetString(Key+".start",DateTime.UtcNow.ToString("o"));
        EditorSceneManager.OpenScene("Assets/Project/Scenes/Reforged/Level3.unity",OpenSceneMode.Single);EditorApplication.EnterPlaymode();
    }
    private static void CheckAuthoring()
    {
        var root=PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/Reforged/Level3.prefab");
        try{
            var game=root.GetComponent<ReforgeGame>();var stage=game.roadJourney.stages[0];foreach(var s in game.roadJourney.stages)s.gameObject.SetActive(s==stage);
            var region=ReforgeRegionAuthoring.Add(game.navigation,stage,true);Require(region.transform.IsChildOf(stage.transform),"Added blocker belongs only to chosen junction");
            Vector2 point=stage.entry;region.polygon=new[]{new Vector2(point.x-40,-point.y-40),new Vector2(point.x+40,-point.y-40),new Vector2(point.x+40,-point.y+40),new Vector2(point.x-40,-point.y+40)};
            Require(!game.navigation.CanStand(point),"New editor blocker updates collision");((RectTransform)region.transform).anchoredPosition=new Vector2(300,0);Require(game.navigation.CanStand(point),"Moving blocker invalidates cached geometry immediately");
            UnityEngine.Object.DestroyImmediate(region.gameObject);report.Add("PASS new road-stage blocker is scoped to selected junction; editor movement updates cached collision immediately");
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    private static void Log(string message,string stack,LogType type){if(SessionState.GetBool(Key,false)&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))File.AppendAllText(Output+"/ERRORS.txt",message+"\n"+stack+"\n");}
    private static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;
        if(SessionState.GetBool(Key+".stop",false)){if(EditorApplication.isPlayingOrWillChangePlaymode)return;SessionState.SetBool(Key,false);EditorApplication.Exit(File.Exists(Output+"/FAILED.txt")?2:0);return;}
        DateTime start;if(DateTime.TryParse(SessionState.GetString(Key+".start",""),out start)&&(DateTime.UtcNow-start.ToUniversalTime()).TotalSeconds>200){Finish(new Exception("Road travel verification timed out."));return;}
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try{if(runner==null)runner=Run();if(!runner.MoveNext())Finish(null);}catch(Exception error){Finish(error);}
    }
    private static IEnumerator Run()
    {
        ReforgeGame game=null;while(game==null){game=UnityEngine.Object.FindObjectsOfType<ReforgeGame>().FirstOrDefault(g=>g.chapter==3&&g.State!=null&&g.Walker!=null);yield return null;}yield return null;yield return null;
        Require(SaveManager.VerificationMode,"Only isolated save may be used");report.Add(SessionState.GetString(Key+".authoring",""));Application.runInBackground=true;var journey=game.roadJourney;var walker=game.Walker;game.PrepareTestStage(true);journey.autoCrossing=false;journey.ambushProbability=0;journey.transitionSpeed=1600;journey.transitionSeconds=.08f;
        Require(journey.stages.All(s=>s.landscape!=null&&s.landscape.sprite!=null),"All seven real landscape sprites must be present");Capture(game,"start.png");
        for(int node=0;node<6;node++)for(int branch=0;branch<journey.stages[node].routeLabels.Length;branch++){
            game.State.node=node;game.Close();journey.Show(node);yield return null;yield return null;var stage=journey.Current;var route=stage.routeLabels[branch];walker.Teleport(route.labelPoint);yield return null;
            route.SetRevealed(true,true);int plans=journey.RoutePlanCount,searches=game.navigation.PathSearchCount;route.button.onClick.Invoke();
            Require(journey.travelling&&walker.RouteInputLocked,"Route button starts protected travel "+node+"/"+branch);timings.Add(journey.LastRoutePlanMilliseconds);
            route.button.onClick.Invoke();journey.Choose(branch);Require(journey.RoutePlanCount==plans+1,"Repeat clicks do not replan");walker.touch=Vector2.left;walker.Go(stage.entry,null);
            Require(game.navigation.PathSearchCount-searches<=1&&walker.IsWalking,"Ground taps do not trigger another search or cancel travel");
            if(node==0&&branch==2){game.Open("pause");Vector2 paused=walker.Position;yield return null;yield return null;Require(walker.Position==paused&&walker.IsWalking&&walker.RouteInputLocked,"Pause preserves protected route without moving");game.Close();}
            var wait=Travel(game);while(wait.MoveNext())yield return null;
            bool secret=node==3&&route.opensSecret;int expected=secret?node:branch==ReforgeRules.RoadAnswers[node]?node+1:0;Require(game.State.node==expected&&journey.CurrentStage==expected,"Physical route arrives and switches correctly "+node+"/"+branch);Require(!walker.RouteInputLocked,"Input released after transition");if(secret){Require(game.HasOpenOverlay&&journey.LastOutcome=="secret"&&!journey.Ended,"Secret opens without wrong-road outcome");game.Close();}
            File.WriteAllText(Output+"/STATUS.txt","Completed junction "+node+", branch "+branch+"; plan "+journey.LastRoutePlanMilliseconds.ToString("F2")+" ms");
        }
        report.Add("PASS all 18 route buttons physically traverse on walkable ground and switch scenes; held touch, ground taps, repeated clicks and pause cannot interrupt travel");
        game.State.node=0;journey.Show(0);yield return null;yield return null;var detour=journey.Current.routeLabels[2];Vector2 obstruction=detour.centreLine[1];
        var obstacle=new GameObject("QA road detour blocker",typeof(RectTransform),typeof(ReforgeWalkRegion));obstacle.transform.SetParent(journey.Current.transform.Find("可编辑隐形道路"),false);var obstacleRect=(RectTransform)obstacle.transform;obstacleRect.anchorMin=obstacleRect.anchorMax=obstacleRect.pivot=new Vector2(0,1);obstacleRect.anchoredPosition=Vector2.zero;obstacleRect.sizeDelta=game.mapDimensions;
        var blocker=obstacle.GetComponent<ReforgeWalkRegion>();blocker.blocked=true;blocker.polygon=new[]{new Vector2(obstruction.x-18,-obstruction.y-22),new Vector2(obstruction.x+18,-obstruction.y-22),new Vector2(obstruction.x+18,-obstruction.y+22),new Vector2(obstruction.x-18,-obstruction.y+22)};game.navigation.RefreshRegions();
        int beforeDetour=game.navigation.PathSearchCount;journey.Choose(2);Require(journey.travelling&&game.navigation.PathSearchCount==beforeDetour+1,"An edited blocker uses exactly one fallback search");timings.Add(journey.LastRoutePlanMilliseconds);var detouring=Travel(game);while(detouring.MoveNext())yield return null;Require(game.State.node==1,"Fallback physically walks around edited obstacle");UnityEngine.Object.DestroyImmediate(obstacle);game.navigation.RefreshRegions();report.Add("PASS moved/added road obstacle triggers one fallback search and is physically avoided");
        game.State.node=0;journey.Show(0);yield return null;yield return null;var invalid=journey.Current.routeLabels[0];walker.Teleport(invalid.labelPoint);var target=journey.Current.exits[0];journey.Current.exits[0]=new Vector2(2,-2);invalid.SetRevealed(true,true);invalid.button.onClick.Invoke();
        Require(!journey.travelling&&!walker.RouteInputLocked&&journey.LastOutcome=="blocked-route"&&invalid.button.GetComponentInChildren<Text>().text.Contains("走不通"),"Invalid edited exit fails promptly with visible feedback");journey.Current.exits[0]=target;
        journey.ambushProbability=1;game.State.node=0;journey.Show(0);yield return null;yield return null;journey.Choose(0);var ambush=Travel(game);while(ambush.MoveNext())yield return null;Require(journey.Ended&&journey.gameOverPanel.activeSelf,"Wrong-route ambush/game-over behavior retained");
        game.RestartRoadRun();journey.ambushProbability=0;yield return null;yield return null;
        for(int node=0;node<6;node++){
            var route=journey.Current.routeLabels[ReforgeRules.RoadAnswers[node]];route.SetRevealed(true,true);route.button.onClick.Invoke();Require(journey.travelling,"Full route starts from entrance");timings.Add(journey.LastRoutePlanMilliseconds);walker.touch=Vector2.right;
            var wait=Travel(game);while(wait.MoveNext())yield return null;Require(game.State.node==node+1,"Six correct junctions advance continuously "+node);
        }
        Require(game.State.node==6&&journey.CurrentStage==6&&!journey.Ended,"Reached final station");Capture(game,"destination.png");
        report.Add("PASS complete six-junction correct route reaches destination; wrong-road reset, ambush, retry and invalid-exit feedback retained");
        double max=timings.Max(),average=timings.Average();Require(max<100,"No blocking route-plan stall; maximum "+max.ToString("F2")+" ms");report.Add("PERF "+timings.Count+" real route clicks: average "+average.ToString("F2")+" ms, maximum "+max.ToString("F2")+" ms on this machine");
        Require(!File.Exists(Output+"/ERRORS.txt"),"No Unity runtime errors");
    }
    private static IEnumerator Travel(ReforgeGame game)
    {
        float deadline=Time.realtimeSinceStartup+18;yield return null;
        while(game.roadJourney.travelling){Require(Time.realtimeSinceStartup<deadline,"Travel finishes without getting stuck");Require(game.navigation.CanStand(game.Walker.Position),"Player stays on authored road");yield return null;}
        yield return null;
    }
    private static void Capture(ReforgeGame game,string file)
    {
        var canvasGo=new GameObject("QA road preview",typeof(RectTransform),typeof(Canvas));var cameraGo=new GameObject("QA road camera",typeof(Camera));var previous=RenderTexture.active;RenderTexture texture=null;Texture2D pixels=null;
        try{
            canvasGo.layer=30;var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var rect=(RectTransform)canvasGo.transform;rect.pivot=new Vector2(0,1);rect.sizeDelta=game.mapDimensions;rect.position=Vector3.zero;
            var clone=UnityEngine.Object.Instantiate((RectTransform)game.navigation.transform,rect,false);clone.anchoredPosition=Vector2.zero;clone.localScale=Vector3.one;foreach(var t in clone.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            var camera=cameraGo.GetComponent<Camera>();camera.cullingMask=1<<30;camera.orthographic=true;camera.orthographicSize=game.mapDimensions.y/2;camera.aspect=game.mapDimensions.x/game.mapDimensions.y;camera.nearClipPlane=.01f;camera.farClipPlane=5000;camera.transform.position=new Vector3(game.mapDimensions.x/2,-game.mapDimensions.y/2,-10);canvas.worldCamera=camera;
            texture=new RenderTexture(1280,720,24);camera.targetTexture=texture;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=texture;pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();File.WriteAllBytes(Output+"/"+file,pixels.EncodeToPNG());
        }finally{RenderTexture.active=previous;cameraGo.GetComponent<Camera>().targetTexture=null;if(texture!=null){texture.Release();UnityEngine.Object.DestroyImmediate(texture);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(canvasGo);UnityEngine.Object.DestroyImmediate(cameraGo);}
    }
    private static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    private static void Finish(Exception error){if(error==null)File.WriteAllLines(Output+"/PASS.txt",report.Concat(new[]{"Editor play mode, isolated save; no player build or archive."}));else File.WriteAllText(Output+"/FAILED.txt",error.ToString());SessionState.SetBool(Key+".stop",true);EditorApplication.ExitPlaymode();}
}
