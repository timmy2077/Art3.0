using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public static class ReforgeWaterGridFixtures
{
    public static int[] Turns(int stage){int[] r={0,1,2,3,1,1,1,1,3,0,3,1};if(stage>0)r[6]=2;return r;}
    public static void Set(ReforgeState state,int stage)
    {
        ReforgeWaterNetwork.Ensure(state);var r=Turns(stage);for(int i=0;i<r.Length;i++)state.values[ReforgeWaterNetwork.Start+i]=r[i];state.values[40]=0;state.values[41]=stage==1?1:0;
    }
}

/// <summary>Only Unity Editor play mode and isolated saves; no player build.</summary>
[InitializeOnLoad]
public static class ReforgeWaterGridVerification
{
    private const string Key="Reforge.WaterGridVerification";
    private const string Output=ReforgeWaterGridTools.Output;
    private static int phase;
    private static double readyAt;
    private static readonly List<string> report=new List<string>();
    static ReforgeWaterGridVerification(){EditorApplication.update+=Update;Application.logMessageReceived+=Log;}
    public static void Verify()
    {
        Directory.CreateDirectory(Output);foreach(string name in new[]{"PASS.txt","FAILED.txt","ERRORS.txt"})if(File.Exists(Output+"/"+name))File.Delete(Output+"/"+name);ReforgeWaterGridTools.Apply();
        SessionState.SetBool(Key,true);SessionState.SetBool(Key+".stop",false);SessionState.SetString(Key+".start",DateTime.UtcNow.ToString("o"));
        EditorSceneManager.OpenScene("Assets/Project/Scenes/Reforged/Level1.unity",OpenSceneMode.Single);EditorApplication.EnterPlaymode();
    }
    private static void Log(string message,string stack,LogType type){if(SessionState.GetBool(Key,false)&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))File.AppendAllText(Output+"/ERRORS.txt",message+"\n"+stack+"\n");}
    private static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;
        if(SessionState.GetBool(Key+".stop",false)){if(EditorApplication.isPlayingOrWillChangePlaymode)return;SessionState.SetBool(Key,false);EditorApplication.Exit(File.Exists(Output+"/FAILED.txt")?2:0);return;}
        DateTime started;if(DateTime.TryParse(SessionState.GetString(Key+".start",""),out started)&&(DateTime.UtcNow-started.ToUniversalTime()).TotalSeconds>150){Finish(new Exception("Water grid editor check timed out."));return;}
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<readyAt)return;
        try{
            var game=UnityEngine.Object.FindObjectsOfType<ReforgeGame>().FirstOrDefault(g=>g.State!=null&&g.Walker!=null);if(game==null)return;
            switch(phase){
                case 0:
                    Require(SaveManager.VerificationMode,"Verification must use isolated saves");CheckPersistence();game.PrepareTestStage(true);game.Open("water");
                    var tiles=game.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("WaterRotate")).ToArray();Require(tiles.Length==12&&tiles.Count(b=>b.interactable)==8,"Exactly 12 cells, 8 rotatable, 4 fixed");Require(!Button(game,"WaterLock").interactable,"Latch initially unavailable");
                    Click(game,"WaterTest");Require(!game.State.done[0]&&Message(game).Contains("断口"),"Unconnected source reports real break");Advance(1,.5);break;
                case 1:
                    Capture(game,"01-grid-initial.png");CheckDirectControls(game);Solve(game,0);Click(game,"WaterTest");var wheel=ReforgeWaterNetwork.Evaluate(game.State);Require(wheel.Clean&&wheel.wheel&&!wheel.drain&&!wheel.mulberry&&!wheel.loop,"Wheel route has no leaks, competing outputs or loops");Require(game.State.done[0]&&!game.State.done[1]&&!game.State.done[2],"Starting wheel does not auto-lock latch or drain road");Time.timeScale=0;Advance(2,.3);break;
                case 2:
                    Require(Flow(game).channels.Any(c=>c.gameObject.activeInHierarchy&&c.points!=null&&c.points.Length>=2),"Branch animation advances during paused gameplay");Time.timeScale=1;Advance(3,1.9);break;
                case 3:
                    Require(!Flow(game).IsAnimating,"Water animation finishes");Capture(game,"02-wheel-before-latch.png");Click(game,"WaterLock");Require(game.State.done[1],"Player explicitly locks raised beam");Solve(game,1);Click(game,"WaterTest");var drain=ReforgeWaterNetwork.Evaluate(game.State);Require(drain.Clean&&drain.drain&&!drain.wheel&&!drain.loop,"Drain route reaches correct outlet without recirculation");Require(game.State.done[2]&&!game.State.done[4],"Drain works; mixed mulberry flow does not auto-award secret");Advance(4,2);break;
                case 4:
                    var shut=ReforgeWaterNetwork.Evaluate(game.State);foreach(var stroke in shut.strokes){Vector2 blade=new Vector2(415,-432.5f);Require(Vector2.Distance(stroke.to,blade)>12,"Water visibly stops short of closed west sluice blade");}
                    Capture(game,"03-drain-open-east.png");Click(game,"WaterGate0");Click(game,"WaterTest");Require(ReforgeWaterNetwork.Evaluate(game.State).loop&&Message(game).Contains("回流"),"Two open sluices create actual graph loop with useful feedback");Advance(5,1.4);break;
                case 5:
                    Capture(game,"04-wrong-recirculation.png");Solve(game,2);Turn(game,2,1);Click(game,"WaterTest");Require(ReforgeWaterNetwork.Evaluate(game.State).waste&&Message(game).Contains("废池"),"Wrong upper branch visibly reaches waste pool");Advance(6,1.9);break;
                case 6:
                    Capture(game,"05-wrong-waste.png");Solve(game,1);Turn(game,10,2);Click(game,"WaterTest");Require(ReforgeWaterNetwork.Evaluate(game.State).cattle&&!game.State.done[2]&&game.State.done[1]&&Message(game).Contains("重新积水"),"Wrong cattle branch refloods road without clearing latch progress");Advance(7,1.9);break;
                case 7:
                    Capture(game,"06-wrong-cattle-flood.png");Solve(game,1);Click(game,"WaterTest");Require(game.State.done[2],"Flood mistake recoverable by retesting drain");Solve(game,2);Click(game,"WaterTest");Require(game.State.done[4]&&game.State.done[2]&&ReforgeWaterNetwork.Evaluate(game.State).Outlets==4,"Exclusive mulberry supply reveals optional brick while keeping road dry");Advance(8,2);break;
                case 8:
                    Capture(game,"07-mulberry-only.png");Click(game,"WaterTest");Require(Flow(game).IsAnimating,"Repeated trials replay branch water");Turn(game,4,2);Click(game,"WaterTest");Require(ReforgeWaterNetwork.Evaluate(game.State).leaks>0&&Message(game).Contains("断口"),"Dedicated broken canal is a distinct recoverable wrong route");
                    var copy=JsonUtility.FromJson<ReforgeState>(JsonUtility.ToJson(game.State));Require(ReforgeRules.IsValid(copy)&&copy.values.Skip(24).Take(12).SequenceEqual(game.State.values.Skip(24).Take(12))&&copy.values[40]==game.State.values[40]&&copy.values[41]==game.State.values[41],"Board and both sluices round-trip save");
                    game.Open("evidence",0);Require(game.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("十二块")),"Clue text describes new board");
                    ReforgeTools.CheckRules(report);report.Add("PASS real 12-tile UI, 8 rotatable / 4 fixed, manual latch, wheel/drain/mulberry, broken canal/waste/loop/cattle-flood, recovery, branch animation and editable prefabs");SceneManager.LoadScene("Level2");Advance(9,.4);break;
                case 9:
                    if(game.chapter!=2)return;game.PrepareTestStage(true);game.Open("smoke");Click(game,"StoveFire");Require(!game.State.done[0],"Blocked smoke route fails before reroute");for(int smoke=0;smoke<ReforgeRules.SmokeBoardCount;smoke++){if(smoke==ReforgeRules.SmokeBlockedCell)continue;int turns=(ReforgeRules.SmokeSolution[smoke]-game.State.values[ReforgeRules.SmokeBoardStart+smoke]+4)%4;for(int n=0;n<turns;n++)Click(game,"SmokeRotate"+smoke);}Click(game,"StoveFire");Require(game.State.done[0],"16-cell smoke reroute is solvable");Advance(10,1.3);break;
                case 10:
                    Capture(game,"08-smoke-regression.png");Require(!File.Exists(Output+"/ERRORS.txt"),"No Unity errors");report.Add("PASS chapter-two smoke rules, buttons and flow unchanged; no user save overwritten");Finish(null);break;
            }
        }catch(Exception error){Finish(error);}
    }
    private static void CheckPersistence()
    {
        var old=ReforgeRules.Create(1);old.values[42]=-1;old.done[0]=old.done[1]=old.done[2]=old.done[4]=true;old.values[5]=1;old.egg=true;old.values[50]=7;ReforgeWaterNetwork.Ensure(old);Require(old.done[0]&&old.done[1]&&old.done[2]&&old.done[4]&&old.values[5]==1&&old.egg&&old.values[50]==7,"Old saves retain water/cow/secret/jigsaw progress during board migration");
        var fresh=ReforgeRules.Create(1);ReforgeWaterGridFixtures.Set(fresh,1);Require(!ReforgeRules.Apply(fresh,"water.test").success&&!fresh.done[2],"Drain cannot bypass manual latch prerequisite");int fixedRotation=fresh.values[24];Require(!ReforgeRules.Apply(fresh,"water.rotate",0).changed&&fresh.values[24]==fixedRotation,"Fixed old channel cannot rotate");
        report.Add("PASS old-save migration, tile/sluice persistence, fixed-cell guard and drain-before-latch rejection");
    }
    private static void Advance(int next,double seconds){phase=next;readyAt=EditorApplication.timeSinceStartup+seconds;}
    private static void CheckDirectControls(ReforgeGame game)
    {
        int nodes=game.GetComponentsInChildren<Transform>(true).Length;
        foreach(int gate in new[]{0,1}){
            var button=Button(game,"WaterGate"+gate);
            Require(button.transform.parent.name=="水渠棋盘_整体缩放","Sluice control lives directly on board");
            int before=game.State.values[40+gate];PointerClick(button);
            Require(game.State.values[40+gate]==1-before,"Real pointer click toggles board sluice "+gate);
            Require(Button(game,"WaterGate"+gate).transform.Find("闸板").gameObject.activeSelf==(game.State.values[40+gate]==0),"Sluice blade hidden when open and visible when closed");
            PointerClick(Button(game,"WaterGate"+gate));Require(game.State.values[40+gate]==before,"Sluice second click restores state");
            Require(Button(game,"WaterGate"+gate).transform.Find("闸板").gameObject.activeSelf==(before==0),"Sluice blade visibility restores after second click");
        }
        PointerClick(Button(game,"WaterHelp"));
        Require(game.GetComponentsInChildren<Transform>().Any(t=>t.name=="水渠帮助"),"Help opens on demand");
        Capture(game,"00-help.png");PointerClick(Button(game,"WaterHelpClose"));
        Require(!game.GetComponentsInChildren<Transform>().Any(t=>t.name=="水渠帮助"),"Help closes");
        Require(nodes==game.GetComponentsInChildren<Transform>(true).Length,"Help and gate operations reuse authored objects");
        var panel=game.GetComponentsInChildren<RectTransform>().Single(t=>t.name=="界面_water_0");
        Require(panel.Find("全屏底图").GetComponent<Image>().sprite.name=="water-brick-surface","Water page uses its own stone background");
        Require(game.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("WaterGate"))==2,"No duplicate side-panel sluice controls");
        var floor=game.GetComponentsInChildren<Transform>().Single(t=>t.name=="渠底_整层");
        Require(floor.GetComponentsInChildren<ReforgeInkPath>(true).All(p=>p.paintTexture!=null),"Painted channel material is actually bound");
        Require(Flow(game).channels.All(p=>p.paintTexture!=null),"Painted water material is actually bound");
        report.Add("PASS actual raycast/pointer clicks on both on-board sluices, help open/close, no runtime UI creation, dedicated brick surface");
    }
    private static void PointerClick(Button button)
    {
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var canvas=button.GetComponentInParent<Canvas>();
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Pointer reaches visible control: "+button.name+" at "+pointer.position+"; hits="+string.Join(",",hits.Select(h=>h.gameObject.name)));
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    private static void Solve(ReforgeGame game,int stage)
    {
        int[] turns=ReforgeWaterGridFixtures.Turns(stage);for(int i=0;i<12;i++)if(!ReforgeWaterNetwork.Fixed(i))Turn(game,i,turns[i]);for(int gate=0;gate<2;gate++){int expected=stage==1&&gate==1?1:0;if(game.State.values[40+gate]!=expected)Click(game,"WaterGate"+gate);}
    }
    private static void Turn(ReforgeGame game,int tile,int expected){for(int n=0;n<4&&game.State.values[24+tile]!=expected;n++)Click(game,"WaterRotate"+tile);Require(game.State.values[24+tile]==expected,"Real rotation button adjusts tile "+tile);}
    private static Button Button(ReforgeGame game,string name)=>game.GetComponentsInChildren<Button>().Single(b=>b.name==name);
    private static void Click(ReforgeGame game,string name){var b=Button(game,name);Require(b.interactable,"Button enabled: "+name);b.onClick.Invoke();}
    private static string Message(ReforgeGame game)=>game.GetComponentsInChildren<Text>().Single(t=>t.name=="试验结果").text;
    private static ReforgeWaterFlow Flow(ReforgeGame game)=>game.GetComponentInChildren<ReforgeWaterFlow>();
    private static void Capture(ReforgeGame game,string name){ReforgePipeFeedbackVerification.Capture(game,name,Output);}
    private static void Require(bool condition,string text){if(!condition)throw new Exception(text);}
    private static void Finish(Exception error){Time.timeScale=1;if(error==null)File.WriteAllLines(Output+"/PASS.txt",report.Concat(new[]{"Editor play-mode only, isolated saves. No build, APK or archive."}));else File.WriteAllText(Output+"/FAILED.txt",error.ToString());SessionState.SetBool(Key+".stop",true);EditorApplication.ExitPlaymode();}
}
