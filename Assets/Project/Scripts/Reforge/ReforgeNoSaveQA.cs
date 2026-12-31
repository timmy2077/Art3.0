using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    public sealed class ReforgeNoSaveQA:MonoBehaviour
    {
        private string output;
        private ReforgeGame game;
        private readonly List<string> errors=new List<string>();
        private string[] diskPaths,diskBefore;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-reforge-nosave-qa")>=0)new GameObject("NoSaveQA").AddComponent<ReforgeNoSaveQA>();}
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);Application.runInBackground=true;var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-reforge-qa-output");output=i>=0&&i+1<args.Length?args[i+1]:Path.Combine(Application.temporaryCachePath,"NoSaveQA");Directory.CreateDirectory(output);
            Application.logMessageReceived+=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);};
        }
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>();stack.Push(Run());
            while(stack.Count>0)
            {
                bool more;object current=null;
                try{more=stack.Peek().MoveNext();if(more)current=stack.Peek().Current;}
                catch(Exception e){File.WriteAllText(Path.Combine(output,"FAILED.txt"),e+"\n"+string.Join("\n",errors));Application.Quit(2);yield break;}
                if(!more){stack.Pop();continue;}if(current is IEnumerator child)stack.Push(child);else yield return current;
            }
        }
        private IEnumerator Run()
        {
            Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.2f);Screen.SetResolution(1600,900,false);yield return new WaitForSecondsRealtime(.3f);
            var save=SaveManager.Instance;var data=DataSystem.instance;Require(SaveManager.VerificationMode&&!ReforgeGame.TestMode,"isolated save with normal gameplay persistence");
            var bench=ReforgeTestBench.Instance;Require(bench!=null&&bench.noSave!=null&&!bench.noSave.isOn&&!ReforgeTestBench.NoSaveEnabled,"default off");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-reforge-nosave-restart-check")>=0)
            {
                game=FindObjectOfType<ReforgeGame>();Require(game.State.node==6&&game.State.complete&&game.State.mistakes==7,"completed checkpoint survived quit");
                Require(data.GetPlayerName()=="正式旅人"&&!data.IsLevelUnlocked(4)&&!data.IsBrickUnlocked(ReforgeRules.EggIds[2]),"temporary profile and rewards discarded on quit");
                Require(save.GetInt("NoSaveQA.ResumeProbe")==9&&!save.HasKey("NoSaveQA.QuitProbe"),"only normal save persisted");
                bench.Toggle();yield return Shot("restart-default-off");Require(errors.Count==0,"no runtime errors");File.WriteAllText(Path.Combine(output,"RESTART-PASS.txt"),"PASS process restart: toggle defaults off, original completed chapter/profile/unlocks restored, no quit-time temporary write.");Application.Quit(0);yield break;
            }
            // Seed only the dedicated QA save, representing a player who has completed chapter 3.
            data.ClearAllData();data.SavePlayerName("正式旅人");data.SaveSettingsMusicVolume(.67f);data.UnlockLevel(3);data.UnlockBrick(ReforgeRules.BrickIds[2]);
            var original=ReforgeRules.Create(3);original.node=6;original.complete=true;original.done[20]=true;original.mistakes=7;
            string originalJson=JsonUtility.ToJson(original);save.SetString("Reforge.v1.chapter.3",originalJson);save.SetString("Game.ResumeScene","Level3");save.SetInt("Game.Started",1);Require(save.SaveNow(),"seed save");
            SceneManager.LoadScene("Level3");yield return Settle();Require(game.State.complete&&game.roadJourney.CurrentStage==6,"completed chapter loaded");
            bench.Toggle();yield return Shot("01-f8-default-off");
            diskPaths=new[]{save.SavePath,save.SavePath+".bak",save.SavePath+".tmp"};diskBefore=diskPaths.Select(Fingerprint).ToArray();
            yield return Click(bench.noSave.gameObject);yield return Settle();Require(ReforgeTestBench.NoSaveEnabled&&game.State.node==0&&!game.State.complete&&game.roadJourney.CurrentStage==0,"completed chapter replays fresh");
            bench.Toggle();yield return Shot("02-f8-no-save-on");bench.Toggle();yield return Shot("03-replay-from-start");
            // Includes the reset-all backup path, cache mutations, rewards and lifecycle flush requests.
            data.ClearAllData();data.SavePlayerName("临时旅人");data.SaveSettingsMusicVolume(.15f);bench.UnlockAll();data.UnlockBrick(ReforgeRules.EggIds[2]);
            for(int i=0;i<6;i++)game.ResolveRoadChoice(ReforgeRules.RoadAnswers[i]);
            for(int i=0;i<9;i++)game.State.values[50+i]=i;
            game.State.done[20]=true;game.Open("restore");yield return null;yield return Click(game.GetComponentsInChildren<Button>(false).First(b=>b.name=="WaterTest").gameObject);
            Require(game.State.complete&&data.IsLevelUnlocked(4),"temporary completion works");
            save.SendMessage("OnApplicationPause",true);Require(save.SaveNow(),"temporary autosave accepts progress");CheckDisk("reset, completion, unlocks, settings, pause and explicit save");
            bench.Jump("Level1");yield return Settle();Require(ReforgeTestBench.NoSaveEnabled&&bench.noSave.isOn,"mode persists across jump");
            game.PrepareTestStage(false);game.PrepareTestStage(true);CheckDisk("other chapter reset and prepare");
            bench.Jump("Level3");yield return Settle();Require(game.State.complete&&game.State.mistakes==0,"temporary progress stays in memory across scenes");bench.Toggle();
            yield return Click(bench.noSave.gameObject);yield return Settle();Require(!ReforgeTestBench.NoSaveEnabled&&game.State.complete&&game.State.mistakes==7,"toggle off restores completed checkpoint");
            Require(save.GetString("Reforge.v1.chapter.3")==originalJson,"exact original chapter restored");Require(data.GetPlayerName()=="正式旅人"&&Mathf.Abs(data.GetSettingsMusicVolume()-.67f)<.001f&&!data.IsLevelUnlocked(4)&&!data.IsBrickUnlocked(ReforgeRules.EggIds[2]),"profile, audio, unlock and collection caches restored");CheckDisk("disable restores without flushing temporary mutations");
            bench.Toggle();yield return Shot("04-f8-restored-off");bench.Toggle();
            save.SetInt("NoSaveQA.ResumeProbe",9);Require(save.SaveNow(),"normal saving resumes");Require(Fingerprint(save.SavePath)!=diskBefore[0],"normal save writes again");
            Require(errors.Count==0,"no runtime errors: "+string.Join("\n",errors));
            // Quit with preview still active; a separate launch checks that OnApplicationQuit did not leak data.
            bench.SetNoSave(true);yield return Settle();data.SavePlayerName("退出时临时旅人");data.UnlockLevel(4);save.SetInt("NoSaveQA.QuitProbe",123);game.Act("inspect",0);
            File.WriteAllLines(Path.Combine(output,"QUIT-FINGERPRINT.txt"),diskPaths.Select(p=>p+"|"+Fingerprint(p)));
            File.WriteAllText(Path.Combine(output,"PASS.txt"),"PASS actual toggle pointer clicks, completed chapter replay, in-memory completion/rewards, jump/reset/prepare, reset-all backup protection, profile/audio/cache restoration, normal saving resumes. Primary, backup and temporary files unchanged during preview (content and timestamps). Quits with preview active for restart check.");Application.Quit(0);
        }
        private IEnumerator Settle(){yield return new WaitForSecondsRealtime(.35f);game=FindObjectOfType<ReforgeGame>();Require(game!=null&&game.State!=null,"scene initialized");}
        private static string Fingerprint(string path){if(!File.Exists(path))return "missing";using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)))+":"+File.GetLastWriteTimeUtc(path).Ticks;}
        private void CheckDisk(string context){for(int i=0;i<diskPaths.Length;i++)Require(Fingerprint(diskPaths[i])==diskBefore[i],"unchanged file "+diskPaths[i]+" after "+context);}
        private IEnumerator Click(GameObject target)
        {
            yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();var rect=(RectTransform)target.transform;
            var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Selectable>()==target.GetComponent<Selectable>(),"raycast "+target.name);ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerClickHandler);yield return null;
        }
        private IEnumerator Shot(string name){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());Destroy(image);}
        private static void Require(bool value,string message){if(!value)throw new Exception("NoSave QA: "+message);}
    }
}
