using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ReforgeRoadLabelAudioVerification
{
    private const string Key="Reforge.RoadLabelAudioVerification";
    private const string Output="Artifacts/Reforge/RoadLabelAudioQA";
    // Independent expected bindings from the user's sound map.
    private static readonly string[][] Expected={
        new[]{"sword-clash","silver-drop","hooves"}, new[]{"woodwheel","hooves","harness-bell"},
        new string[]{null,null,null}, new string[]{null,null,null},
        new[]{"beacon-fire","sword-clash",null}, new string[]{null,null,null}
    };
    private static IEnumerator runner;
    private static readonly List<string> report=new List<string>();
    static ReforgeRoadLabelAudioVerification(){EditorApplication.update+=Update;Application.logMessageReceived+=Log;}
    public static void Verify()
    {
        Directory.CreateDirectory(Output);foreach(string file in new[]{"PASS.txt","FAILED.txt","ERRORS.txt"})if(File.Exists(Output+"/"+file))File.Delete(Output+"/"+file);
        SessionState.SetBool(Key,true);SessionState.SetBool(Key+".stop",false);SessionState.SetString(Key+".start",DateTime.UtcNow.ToString("o"));EditorSceneManager.OpenScene("Assets/Project/Scenes/Reforged/Level3.unity",OpenSceneMode.Single);EditorApplication.EnterPlaymode();
    }
    private static void Log(string text,string stack,LogType type){if(SessionState.GetBool(Key,false)&&(type==LogType.Exception||type==LogType.Error||type==LogType.Assert))File.AppendAllText(Output+"/ERRORS.txt",text+"\n"+stack+"\n");}
    private static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;if(SessionState.GetBool(Key+".stop",false)){if(EditorApplication.isPlayingOrWillChangePlaymode)return;SessionState.SetBool(Key,false);EditorApplication.Exit(File.Exists(Output+"/FAILED.txt")?2:0);return;}
        DateTime start;if(DateTime.TryParse(SessionState.GetString(Key+".start",""),out start)&&(DateTime.UtcNow-start.ToUniversalTime()).TotalSeconds>120){Finish(new Exception("Label-audio check timed out."));return;}if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try{if(runner==null)runner=Run();if(!runner.MoveNext())Finish(null);}catch(Exception error){Finish(error);}
    }
    private static IEnumerator Wait(float seconds){double until=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<until)yield return null;}
    private static IEnumerator Run()
    {
        ReforgeGame game=null;while(game==null){game=UnityEngine.Object.FindObjectsOfType<ReforgeGame>().FirstOrDefault(g=>g.chapter==3&&g.State!=null&&g.Walker!=null);yield return null;}yield return null;yield return null;
        Require(SaveManager.VerificationMode,"Isolated save required");game.PrepareTestStage(true);var journey=game.roadJourney;journey.autoCrossing=false;var data=DataSystem.instance;data.SaveSettingsSFX(true);data.SaveSettingsSoundVolume(.82f);data.SaveSettingsVolume(1);
        Require(UnityEngine.Object.FindObjectsOfType<AudioListener>().Any(l=>l.enabled),"Active audio listener");
        for(int node=0;node<6;node++){
            game.State.node=node;journey.Show(node);game.Walker.Teleport(journey.Current.entry);var enter=Wait(.2f);while(enter.MoveNext())yield return null;var stage=journey.Current;
            Require(stage.routeLabels.All(r=>!r.IsRevealed&&!r.ambience.isPlaying&&r.ambience.volume==0),"No road name means no sound at entry "+node);
            foreach(var route in stage.routeLabels){
                string expected=Expected[node][route.branch];Require(route.ambience!=null,"Editable source "+node+"/"+route.branch);Require(expected==null?route.ambience.clip==null:route.ambience.clip!=null&&route.ambience.clip.name==expected,"Exact requested binding "+node+"/"+route.branch);game.Walker.Teleport(route.labelPoint);var near=Wait(.5f);while(near.MoveNext())yield return null;
                Require(route.IsRevealed&&route.visibility.alpha>.9f,"Name visible even on silent roads "+node+"/"+route.branch);Require(expected==null?!route.ambience.isPlaying&&route.ambience.volume==0:route.ambience.isPlaying&&route.ambience.volume>.05f,"Requested sound or silence "+node+"/"+route.branch);
                Require(stage.routeLabels.Where(r=>r!=route).All(r=>!r.IsRevealed&&!r.ambience.isPlaying&&r.ambience.volume==0),"Other route names and sounds remain off "+node+"/"+route.branch);
                if(expected!=null){var samples=new float[Mathf.Min(16384,route.ambience.clip.samples*route.ambience.clip.channels)];Require(route.ambience.clip.GetData(samples,0)&&samples.Any(x=>Mathf.Abs(x)>.001f),"Clip contains non-silent samples");}
                report.Add("PASS junction "+node+" route "+route.branch+": visible label / "+(expected??"SILENT")+" volume "+route.ambience.volume.ToString("F2")+", other cues stopped");
                game.Open("journal");var pause=Wait(.2f);while(pause.MoveNext())yield return null;Require(stage.routeLabels.All(r=>!r.IsRevealed&&!r.ambience.isPlaying&&r.ambience.volume==0),"Opening guide stops names and cues");game.Close();
                game.Walker.Teleport(stage.entry);var leave=Wait(.2f);while(leave.MoveNext())yield return null;Require(stage.routeLabels.All(r=>!r.IsRevealed&&!r.ambience.isPlaying&&r.ambience.volume==0),"Leaving label range stops cues without residual playback");
            }
        }
        game.State.node=0;journey.Show(0);var last=journey.Current.routeLabels.First(r=>r.branch==0);game.Walker.Teleport(last.labelPoint);var audible=Wait(.3f);while(audible.MoveNext())yield return null;Require(last.IsRevealed&&last.ambience.isPlaying,"Audible before mute");data.SaveSettingsSFX(false);var muted=Wait(.2f);while(muted.MoveNext())yield return null;Require(last.IsRevealed&&!last.ambience.isPlaying&&last.ambience.volume==0,"SFX mute respected while label remains visible");data.SaveSettingsSFX(true);
        var restored=Wait(.4f);while(restored.MoveNext())yield return null;Require(last.ambience.isPlaying,"SFX restores without leaving and reentering");Require(journey.ambushSound!=null&&journey.ambushSound.clip!=null&&journey.ambushSound.clip.name=="battle"&&!journey.ambushSound.loop,"Battle bound to ambush event only");
        var battleSamples=new float[16384];Require(journey.ambushSound.clip.GetData(battleSamples,0)&&battleSamples.Any(x=>Mathf.Abs(x)>.001f),"Battle contains non-silent PCM");
        journey.ambushProbability=1;journey.transitionSpeed=2600;game.Walker.Teleport(journey.Current.entry);journey.Choose(0);double deadline=EditorApplication.timeSinceStartup+12;
        while(!journey.ambushSound.isPlaying&&EditorApplication.timeSinceStartup<deadline)yield return null;
        Require(journey.LastOutcome=="ambush"&&journey.ambushSound.isPlaying&&journey.ambushSound.volume>.05f,"Actual bandit encounter plays battle sound");
        Require(journey.stages.Take(6).SelectMany(s=>s.routeLabels).All(r=>!r.ambience.isPlaying&&r.ambience.volume==0),"Route sounds stop during ambush");
        report.Add("PASS actual bandit encounter plays battle (one-shot); all route sounds stopped");
        while(journey.travelling&&EditorApplication.timeSinceStartup<deadline)yield return null;Require(!journey.travelling,"Ambush finishes");game.RestartRoadRun();yield return null;yield return null;Require(!journey.ambushSound.isPlaying,"Retry stops battle");
        game.State.node=6;journey.Show(6);yield return null;yield return null;Require(journey.stages.Take(6).SelectMany(s=>s.routeLabels).All(r=>!r.ambience.isPlaying),"Switching to destination stops all former route cues");
        Require(!File.Exists(Output+"/ERRORS.txt"),"No Unity errors");report.Add("PASS requested map: 8 audible / 10 silent roads, all 18 labels, entry/leave/switch, guide pause, non-silent PCM, SFX toggle, actual ambush battle and retry. Editor play mode with isolated save; no packaging. This checks engine playback, not the physical speaker output.");
    }
    private static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    private static void Finish(Exception error){if(error==null)File.WriteAllLines(Output+"/PASS.txt",report);else File.WriteAllText(Output+"/FAILED.txt",error.ToString());SessionState.SetBool(Key+".stop",true);EditorApplication.ExitPlaymode();}
}
