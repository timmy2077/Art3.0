using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    /// <summary>Only enabled by an explicit QA flag; never reads or writes player progress.</summary>
    public sealed class ThirdJourneyQA:MonoBehaviour
    {
        private ReforgeGame game;
        private string output;
        private readonly List<string> errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-third-journey-qa")>=0)new GameObject("ThirdJourneyQA").AddComponent<ThirdJourneyQA>();}
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);Application.runInBackground=true;
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-reforge-qa-output");output=i>=0&&i+1<args.Length?args[i+1]:Path.Combine(Application.dataPath,"..","Screens");Directory.CreateDirectory(output);
            Application.logMessageReceived+=Log;
        }
        private void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>();stack.Push(Run());
            while(stack.Count>0)
            {
                bool next;object current=null;
                try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}
                catch(Exception e){File.WriteAllText(Path.Combine(output,"FAILED.txt"),e+"\n"+string.Join("\n",errors));Application.Quit(2);yield break;}
                if(!next){stack.Pop();continue;}if(current is IEnumerator child)stack.Push(child);else yield return current;
            }
        }
        private IEnumerator Run()
        {
            Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.25f);Screen.SetResolution(1600,900,false);yield return new WaitForSecondsRealtime(.4f);
            game=FindObjectOfType<ReforgeGame>();Require(game!=null&&game.chapter==3&&ReforgeGame.TestMode&&SaveManager.VerificationMode,"isolated QA starts in level 3");
            game.PrepareTestStage(true);yield return null;var journey=game.roadJourney;var hud=game.GetComponentInChildren<ReforgeExplorationHUD>(true);
            yield return Shot("01-first-landscape");
            Require(journey.Current.routeLabels.All(r=>!r.IsRevealed&&r.visibility.alpha==0),"no distant labels");
            var route=journey.Current.routeLabels[1];Vector2 near=route.approachPoint+new Vector2(-110,-65);game.Walker.Teleport(near);yield return new WaitForSecondsRealtime(.25f);
            Require(journey.Current.routeLabels.Count(r=>r.IsRevealed)==1&&route.IsRevealed,"only nearest road label");yield return Shot("02-near-right-road");
            game.Open("journal");yield return new WaitForSecondsRealtime(.25f);Require(journey.Current.routeLabels.All(r=>!r.IsRevealed),"overlay hides road labels");game.Close();
            game.Walker.Teleport(journey.Current.entry);yield return new WaitForSecondsRealtime(.25f);Require(journey.Current.routeLabels.All(r=>!r.IsRevealed&&r.visibility.alpha==0),"leaving hides labels");
            yield return Click(hud.tools);Require(hud.drawer.activeSelf,"bag opens");yield return Shot("03-compact-bag");yield return Click(hud.evidenceMap);Require(game.HasOpenOverlay,"bag map opens");game.Close();
            journey.transitionSpeed=2400;
            // Check both direct road interaction and the observation panel's original route buttons.
            game.Open("roadclue");yield return null;yield return Click(game.GetComponentsInChildren<Button>(false).First(b=>b.name=="ChooseRoad0"));yield return Travel();
            Require(game.State.node==0&&game.State.mistakes==1&&game.HasOpenOverlay,"wrong road retains checkpoint");game.Close();
            // Interrupt walking by opening a journal; the next attempt must still work.
            journey.Choose(1);yield return new WaitForSecondsRealtime(.08f);game.Open("journal");yield return new WaitForSecondsRealtime(.1f);Require(!journey.travelling,"overlay interrupts approach");game.Close();yield return null;
            for(int node=0;node<6;node++)
            {
                Require(journey.CurrentStage==node,"stage before crossing "+node);
                if(node==3)
                {
                    journey.Choose(2);yield return Travel();Require(game.State.node==3&&game.HasOpenOverlay&&game.State.values[0]==1,"secret route retained");game.Close();game.State.values[0]=0;yield return null;
                }
                // Walk through the trigger for one crossing; other crossings use E's public interaction path.
                var selected=journey.Current.routeLabels[ReforgeRules.RoadAnswers[node]];
                if(node==1){game.Walker.Teleport(selected.approachPoint);yield return new WaitForSecondsRealtime(.75f);}
                else
                {
                    game.Walker.Teleport(selected.approachPoint+(journey.Current.entry-selected.approachPoint).normalized*125);yield return null;
                    game.InteractNearby();
                }
                yield return Travel();Require(game.State.node==node+1&&journey.CurrentStage==node+1,"changed landscape "+node);Require(!game.HasOpenOverlay,"exploration remains visible "+node);
                yield return Shot("stage-"+(node+1));
            }
            // Delivery remains available in the final authored landscape.
            var delivery=game.GetComponentsInChildren<Button>(false).First(b=>b.name=="RoadArrival");yield return Click(delivery);
            float until=Time.realtimeSinceStartup+10;while(!game.HasOpenOverlay&&Time.realtimeSinceStartup<until)yield return null;Require(game.HasOpenOverlay,"delivery opens restoration");game.Close();
            Screen.SetResolution(2340,1080,false);yield return new WaitForSecondsRealtime(.25f);yield return Shot("04-wide-final");Screen.SetResolution(1600,900,false);
            foreach(int chapter in new[]{1,2,4,5})
            {
                SceneManager.LoadScene("Level"+chapter);yield return new WaitForSecondsRealtime(.4f);game=FindObjectOfType<ReforgeGame>();hud=game.GetComponentInChildren<ReforgeExplorationHUD>(true);
                Require(hud.game==game&&hud.suppressed.All(g=>!g.activeSelf),"compact HUD bindings "+chapter);yield return Shot("chapter-"+chapter+"-compact");
                yield return Click(hud.journal);Require(game.HasOpenOverlay,"journal "+chapter);game.Close();yield return null;
                yield return Click(hud.map);Require(game.HasOpenOverlay,"map "+chapter);game.Close();yield return null;
                yield return Click(hud.tools);Require(hud.drawer.activeSelf,"bag "+chapter);yield return Click(hud.drawerClose);Require(!hud.drawer.activeSelf,"bag closes "+chapter);
            }
            Require(errors.Count==0,"no Unity errors: "+string.Join("\n",errors));File.WriteAllText(Path.Combine(output,"PASS.txt"),"PASS: seven distinct runtime landscapes; distant/near/leave/overlay road label behavior; raycast-checked bag, journal and map; wrong road, interrupted travel, optional branch, auto crossing, E interaction, six successful transitions, final delivery and wide screen; compact HUD in five chapters. Isolated progress, desktop simulation.");Application.Quit(0);
        }
        private IEnumerator Travel()
        {
            yield return null;float until=Time.realtimeSinceStartup+15;
            while(game.roadJourney.travelling&&Time.realtimeSinceStartup<until)
            {
                Require(game.navigation.CanStand(game.Walker.Position),"player stays on corridor");
                if(game.Walker.companion!=null)Require(game.navigation.CanStand(game.Walker.companion.rectTransform.anchoredPosition),"courier stays on corridor");yield return null;
            }
            Require(!game.roadJourney.travelling,"crossing finishes");yield return new WaitForSecondsRealtime(.2f);
        }
        private IEnumerator Click(Button b)
        {
            yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();Require(b!=null&&b.gameObject.activeInHierarchy&&b.interactable,"active button");
            var rect=(RectTransform)b.transform;var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b,"raycast "+b.name+" hits="+string.Join(",",hits.Select(h=>h.gameObject.name)));
            ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerClickHandler);yield return null;
        }
        private IEnumerator Shot(string name)
        {
            File.WriteAllText(Path.Combine(output,"STATUS.txt"),name);yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();Require(image!=null,"screenshot "+name);File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());Destroy(image);
        }
        private static void Require(bool value,string message){if(!value)throw new Exception("ThirdJourney QA: "+message);}
    }
}
