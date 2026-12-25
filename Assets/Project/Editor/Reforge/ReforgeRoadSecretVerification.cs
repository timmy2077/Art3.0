using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ReforgeRoadSecretVerification
{
    private const string Key="Reforge.RoadSecretVerification", Output="Artifacts/Reforge/RoadSecretQA";
    private static IEnumerator runner;
    private static readonly List<string> report=new List<string>();
    static ReforgeRoadSecretVerification(){EditorApplication.update+=Update;Application.logMessageReceived+=Log;}
    public static void Verify()
    {
        Directory.CreateDirectory(Output);foreach(string name in new[]{"PASS.txt","FAILED.txt","ERRORS.txt"})if(File.Exists(Output+"/"+name))File.Delete(Output+"/"+name);
        SessionState.SetBool(Key,true);SessionState.SetBool(Key+".stop",false);SessionState.SetString(Key+".start",DateTime.UtcNow.ToString("o"));
        EditorSceneManager.OpenScene("Assets/Project/Scenes/Reforged/Level3.unity",OpenSceneMode.Single);EditorApplication.EnterPlaymode();
    }
    private static void Log(string message,string stack,LogType type){if(SessionState.GetBool(Key,false)&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))File.AppendAllText(Output+"/ERRORS.txt",message+"\n"+stack+"\n");}
    private static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;
        if(SessionState.GetBool(Key+".stop",false)){if(EditorApplication.isPlayingOrWillChangePlaymode)return;SessionState.SetBool(Key,false);EditorApplication.Exit(File.Exists(Output+"/FAILED.txt")?2:0);return;}
        DateTime start;if(DateTime.TryParse(SessionState.GetString(Key+".start",""),out start)&&(DateTime.UtcNow-start.ToUniversalTime()).TotalSeconds>160){Finish(new Exception("Secret check timed out"));return;}
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try{if(runner==null)runner=Run();if(!runner.MoveNext())Finish(null);}catch(Exception error){Finish(error);}
    }
    private static IEnumerator Wait(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
    private static IEnumerator Travel(ReforgeGame game)
    {
        double end=EditorApplication.timeSinceStartup+15;yield return null;
        while(game.roadJourney.travelling){Require(EditorApplication.timeSinceStartup<end,"Travel completes");Require(game.navigation.CanStand(game.Walker.Position),"Player on authored road");yield return null;}yield return null;
    }
    private static void Click(Button button)
    {
        Require(button!=null&&button.gameObject.activeInHierarchy&&button.interactable,"Visible clickable button");Canvas.ForceUpdateCanvases();
        var rect=(RectTransform)button.transform;var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);
        Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Pointer raycast reaches "+button.name+"; hits="+string.Join(",",hits.Select(h=>h.gameObject.name+":"+(h.gameObject.GetComponentInParent<Button>()!=null?h.gameObject.GetComponentInParent<Button>().name:"no-button"))));
        ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);
    }
    private static Button Visible(ReforgeGame game,string name)=>game.GetComponentsInChildren<Button>(false).Single(b=>b.name==name);
    private static IEnumerator Run()
    {
        ReforgeGame game=null;while(game==null){game=UnityEngine.Object.FindObjectsOfType<ReforgeGame>().FirstOrDefault(g=>g.chapter==3&&g.State!=null&&g.Walker!=null);yield return null;}yield return null;yield return null;
        Require(SaveManager.VerificationMode&&!ReforgeGame.TestMode,"Isolated persisted save, real collection path");
        Require(SaveManager.Instance.SavePath.Contains("IsolatedSave"),"Dedicated disposable save");
        game.PrepareTestStage(true);var journey=game.roadJourney;journey.autoCrossing=false;journey.transitionSpeed=2400;journey.transitionSeconds=.08f;journey.ambushProbability=1;
        Require(journey.stages.SelectMany(s=>s.routeLabels).Count(r=>r.opensSecret)==1,"Exactly one authored secret exit");
        var route=journey.stages[3].routeLabels.Single(r=>r.branch==2);Require(route.opensSecret&&route.ambience.clip==null,"Sand right is secret and remains silent");
        game.State.node=3;journey.Show(3);yield return null;game.Walker.Teleport(route.labelPoint);var reveal=Wait(.3f);while(reveal.MoveNext())yield return null;
        Require(route.IsRevealed,"Right route visible near entrance");int mistakes=game.State.mistakes;Click(route.button);Require(journey.travelling&&game.Walker.RouteInputLocked,"Pointer starts physical walk");
        var travel=Travel(game);while(travel.MoveNext())yield return null;
        Require(journey.LastOutcome=="secret"&&!journey.Ended&&game.State.node==3&&game.State.mistakes==mistakes,"Secret overrides guaranteed ambush without resetting progress");
        Require(game.HasOpenOverlay&&game.State.values[0]==1&&!game.State.egg&&game.Walker.blocked,"Discovery does not auto-collect");
        Require(game.GetComponentsInChildren<Image>(false).Any(i=>i.name=="石壁砖角"&&i.sprite==game.art.secretBricks[2]),"Authored hunting brick displayed");
        Require(journey.stages.SelectMany(s=>s.routeLabels).All(r=>!r.ambience.isPlaying),"No route sounds in secret view");
        Click(Visible(game,"CloseOverlay"));journey.autoCrossing=true;var idle=Wait(1.1f);while(idle.MoveNext())yield return null;
        Require(!game.HasOpenOverlay&&!journey.travelling&&game.State.node==3&&!game.State.egg&&!game.Walker.blocked&&Vector2.Distance(game.Walker.Position,journey.Current.entry)<5,"Close without collecting returns safely, no auto-entry loop");
        report.Add("PASS real right-road pointer walk opens existing full-screen secret prefab, silent; guaranteed ambush bypassed; closing without collection returns to junction safely");
        journey.autoCrossing=false;game.Walker.Teleport(route.labelPoint);yield return null;yield return null;game.InteractNearby();travel=Travel(game);while(travel.MoveNext())yield return null;
        Require(journey.LastOutcome=="secret"&&game.HasOpenOverlay,"E/touch interaction uses the same secret exit");Click(Visible(game,"SecretRoadCollect"));yield return null;yield return null;
        Require(game.State.egg&&!game.HasOpenOverlay&&!game.Walker.blocked&&game.State.node==3,"Collect returns control to sand junction");
        Require(DataSystem.instance.IsBrickUnlocked("yishi_secret_shoulie"),"Hunting brick unlocked in collection");
        var stored=JsonUtility.FromJson<ReforgeState>(SaveManager.Instance.GetString("Reforge.v1.chapter.3",""));Require(stored!=null&&stored.egg&&stored.node==3&&ReforgeRules.IsValid(stored),"Collect saved to isolated chapter state");
        game.LoadState();journey.Show(game.State.node);yield return null;Require(game.State.egg,"Reload retains collected brick");
        journey.Choose(2);travel=Travel(game);while(travel.MoveNext())yield return null;
        Require(game.HasOpenOverlay&&game.GetComponentsInChildren<Image>(false).Any(i=>i.name=="已收录彩蛋"),"Repeat visit shows collected art without duplicate collection");
        Click(Visible(game,"CloseOverlay"));journey.Choose(0);travel=Travel(game);while(travel.MoveNext())yield return null;
        Require(game.State.node==4&&journey.CurrentStage==4&&game.State.egg,"Main left route continues after collecting");
        report.Add("PASS E/touch entry, explicit collection, collection unlock, persisted reload, repeat visit and left-road main progression");
        game.State.node=3;journey.Show(3);journey.Choose(1);travel=Travel(game);while(travel.MoveNext())yield return null;
        Require(journey.Ended&&journey.LastOutcome=="ambush","Middle remains a wrong road with ambush");game.RestartRoadRun();yield return null;
        Require(game.State.node==0&&game.State.egg,"Retry keeps collected hunting brick");
        report.Add("PASS ordinary wrong road still triggers ambush; retry preserves collected brick");
        game.PrepareTestStage(true);game.State.node=6;game.State.complete=true;game.State.done[20]=true;journey.Show(6);game.Act("inspect",0,null,false);yield return null;yield return null;
        var hud=game.GetComponentInChildren<ReforgeExplorationHUD>(true);Click(hud.tools);var drawerWait=Wait(.35f);while(drawerWait.MoveNext())yield return null;Require(hud.evidenceMap.gameObject.activeInHierarchy,"Late revisit button visible in satchel");Click(hud.evidenceMap);yield return null;yield return null;
        Require(game.State.node==3&&journey.CurrentStage==3&&game.State.values[3]==6&&game.State.complete&&game.State.done[20],"Revisit shows actual sand stage and preserves completed checkpoint/puzzle");
        journey.Choose(2);travel=Travel(game);while(travel.MoveNext())yield return null;Click(Visible(game,"SecretRoadCollect"));yield return null;yield return null;
        Require(game.State.egg&&game.State.node==3&&journey.CurrentStage==3&&game.State.values[3]==6&&game.State.complete&&game.State.done[20]&&!game.HasOpenOverlay,"Late collection returns to sand with checkpoint and puzzle retained");
        journey.Choose(0);travel=Travel(game);while(travel.MoveNext())yield return null;
        Require(game.State.node==6&&journey.CurrentStage==6&&game.State.complete&&game.State.done[20],"Left road resumes original checkpoint after late collection");
        report.Add("PASS satchel revisit at destination, actual sand stage refresh, collection returns to SAND; left road resumes checkpoint with completion and puzzle intact");
        Require(!File.Exists(Output+"/ERRORS.txt"),"No runtime errors");report.Add("PASS Editor play mode; pointer raycasts and shared E/touch action, authored prefabs, dedicated persisted test save; no player build or archive.");
    }
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    private static void Finish(Exception error){if(error==null)File.WriteAllLines(Output+"/PASS.txt",report);else File.WriteAllText(Output+"/FAILED.txt",error.ToString()+"\n"+string.Join("\n",report));SessionState.SetBool(Key+".stop",true);EditorApplication.ExitPlaymode();}
}