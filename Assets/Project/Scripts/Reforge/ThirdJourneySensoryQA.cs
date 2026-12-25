using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    public sealed class ThirdJourneySensoryQA:MonoBehaviour
    {
        private ReforgeGame game;private string output;private readonly List<string> errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-third-sensory-qa")>=0)new GameObject("SensoryQA").AddComponent<ThirdJourneySensoryQA>();}
        private void Awake(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-reforge-qa-output");output=i>=0&&i+1<args.Length?args[i+1]:Path.Combine(Application.temporaryCachePath,"SensoryQA");Directory.CreateDirectory(output);Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)errors.Add(m+"\n"+s);};}
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current=null;try{more=stack.Peek().MoveNext();if(more)current=stack.Peek().Current;}catch(Exception e){File.WriteAllText(Path.Combine(output,"FAILED.txt"),e+"\n"+string.Join("\n",errors));Application.Quit(2);yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child)stack.Push(child);else yield return current;}
        }
        private IEnumerator Run()
        {
            Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.2f);Screen.SetResolution(1600,900,false);yield return new WaitForSecondsRealtime(.3f);
            game=FindObjectOfType<ReforgeGame>();Require(ReforgeGame.TestMode&&SaveManager.VerificationMode&&game.chapter==3,"isolated run");game.PrepareTestStage(true);
            var journey=game.roadJourney;Require(Mathf.Approximately(journey.ambushProbability,.5f),"default wrong-road event 50/50");journey.autoCrossing=false;journey.transitionSpeed=2600;game.Walker.speed=2600;
            Require(game.GetComponentsInChildren<Text>(true).Where(t=>t.name=="即时反馈").All(t=>string.IsNullOrEmpty(t.text)),"legacy opening explanation cleared");
            yield return Shot("01-three-roads-physical-clues");
            for(int node=0;node<6;node++)
            {
                game.State.node=node;journey.Show(node);yield return null;var stage=journey.Current;
                Require(stage.exits.Length==3&&stage.routeLabels.Length==3,"three exits "+node);Require(stage.routeLabels.All(r=>r.button!=null&&r.button.GetComponentInChildren<Text>(true)!=null),"editable road labels "+node);
                foreach(var route in stage.routeLabels)
                {
                    game.Walker.Teleport(stage.entry);game.Walker.Go(route.approachPoint,null);float until=Time.realtimeSinceStartup+12;
                    while(game.Walker.IsWalking&&Time.realtimeSinceStartup<until){Require(game.navigation.CanStand(game.Walker.Position),"traversable player "+node+"/"+route.branch);Require(game.navigation.CanStand(game.Walker.companion.rectTransform.anchoredPosition),"traversable courier");yield return null;}
                    Require(Vector2.Distance(game.Walker.Position,route.approachPoint)<12,"walked full exit "+node+"/"+route.branch);
                    if(node==0&&route.branch==1)yield return Shot("02-centre-road-walked");
                    game.Walker.Teleport(route.labelPoint);yield return new WaitForSecondsRealtime(.6f);
                    Require(route.ambience.clip==null?!route.ambience.isPlaying&&route.ambience.volume==0:route.ambience.isPlaying&&route.ambience.volume>.05f,"near branch sound or intentional silence "+node+"/"+route.branch);
                    Require(stage.routeLabels.Where(r=>r!=route).All(r=>r.ambience.volume<.005f),"no unrelated branch sounds "+node+"/"+route.branch);
                    if(route.ambience.clip!=null)Require(route.ambience.clip.samples>20000,"real audio clip "+node+"/"+route.branch);
                    Require(stage.routeLabels.Count(r=>r.IsRevealed)<=1,"only nearest road name visible");
                    game.Walker.Teleport(route.labelPoint);yield return new WaitForSecondsRealtime(.35f);Require(route.IsRevealed&&route.visibility.alpha>.5f,"nearest road name appears "+node+"/"+route.branch);
                    game.Open("journal");yield return new WaitForSecondsRealtime(.5f);Require(journey.FieldGuideOpen,"picture guide replaces written journal");Require(!journey.fieldGuide.GetComponentsInChildren<Text>(false).Any(t=>t.text!="×"),"field guide has no written clues");Require(route.ambience.volume<.005f,"guide pauses cue");game.Close();
                    game.Walker.Teleport(stage.entry);yield return new WaitForSecondsRealtime(1.2f);Require(stage.routeLabels.All(r=>r.ambience.volume<.02f),"far cues fade out");
                }
                game.Walker.Teleport(stage.entry);yield return Shot("junction-"+node);
            }
            game.State.node=0;journey.Show(0);var first=journey.Current.routeLabels[2];game.Walker.Teleport(first.labelPoint);yield return new WaitForSecondsRealtime(.5f);
            DataSystem.instance.SaveSettingsSFX(false);yield return new WaitForSecondsRealtime(.5f);Require(first.ambience.volume<.005f,"SFX mute applies to clues");DataSystem.instance.SaveSettingsSFX(true);
            game.Walker.Teleport(journey.Current.entry);game.Open("journal");yield return Shot("03-picture-guide");game.Close();
            // Wrong choices at a late junction must return to the very first image, never a local checkpoint.
            game.State.node=4;journey.Show(4);journey.ambushProbability=0;yield return null;journey.Choose(0);yield return Travel();
            Require(game.State.node==0&&journey.CurrentStage==0&&journey.LastOutcome=="return-to-start"&&!journey.Ended&&!game.HasOpenOverlay,"wrong route returns to first scene");yield return Shot("04-wrong-road-first-scene");
            game.State.node=2;journey.Show(2);journey.ambushProbability=1;yield return null;journey.Choose(1);float deadline=Time.realtimeSinceStartup+12;while(!journey.Ended&&Time.realtimeSinceStartup<deadline)yield return null;Require(journey.Ended,"ambush triggered");
            yield return new WaitForSecondsRealtime(.8f);yield return Shot("05-bandit-attack");yield return Travel();
            Require(journey.Ended&&journey.gameOverPanel.activeSelf&&game.Walker.blocked&&game.State.node==0,"death is terminal and run resets for retry");Require(Mathf.Abs(game.Walker.picture.rectTransform.localEulerAngles.z)>60,"player fallen");
            Vector2 before=game.Walker.Position;game.Walker.Go(journey.Current.entry,null);game.Open("roadclue");yield return null;Require(game.Walker.Position==before&&!journey.FieldGuideOpen,"ended game cannot keep exploring");yield return Shot("06-game-over");
            yield return Click(journey.restart);yield return null;Require(!journey.Ended&&journey.CurrentStage==0&&!journey.gameOverPanel.activeSelf&&!game.Walker.blocked,"retry starts first junction");Require(Mathf.Abs(game.Walker.picture.rectTransform.localEulerAngles.z)<.1f,"retry restores pose");
            journey.ambushProbability=.5f;journey.autoCrossing=true;game.Walker.Teleport(journey.Current.exits[2]);yield return new WaitForSecondsRealtime(.9f);yield return Travel();Require(game.State.node==1,"walking across exit triggers progression");journey.autoCrossing=false;
            for(int node=1;node<6;node++){journey.Choose(ReforgeRules.RoadAnswers[node]);yield return Travel();Require(game.State.node==node+1&&journey.CurrentStage==node+1,"correct route progresses "+node);}
            yield return Shot("07-destination");Require(!game.HasOpenOverlay,"arrival remains explorable");
            Screen.SetResolution(2340,1080,false);yield return new WaitForSecondsRealtime(.25f);game.Open("map");yield return Shot("08-wide-picture-guide");game.Close();
            var bench=ReforgeTestBench.Instance;Require(bench.noSave!=null&&!bench.noSave.isOn,"F8 no-save toggle retained");Require(errors.Count==0,"no runtime errors: "+string.Join("\n",errors));
            File.WriteAllText(Path.Combine(output,"PASS.txt"),"PASS all 18 exits physically walked, centre roads accessible, all branch sounds near/far/guide/mute, no text clue screens, late wrong route returns to original scene, ambush attacks/fallen player/terminal game-over/retry, auto crossing, six correct stages and wide guide. F8 no-save retained. Isolated progress, desktop runtime.");Application.Quit(0);
        }
        private IEnumerator Travel(){yield return null;float until=Time.realtimeSinceStartup+16;while(game.roadJourney.travelling&&Time.realtimeSinceStartup<until){Require(game.navigation.CanStand(game.Walker.Position),"travel on road");yield return null;}Require(!game.roadJourney.travelling,"travel completes");yield return new WaitForSecondsRealtime(.2f);}
        private IEnumerator Click(Button button){yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"raycast "+button.name);ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);yield return null;}
        private IEnumerator Shot(string name){File.WriteAllText(Path.Combine(output,"STATUS.txt"),name);yield return new WaitForEndOfFrame();var im=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,name+".png"),im.EncodeToPNG());Destroy(im);}
        private static void Require(bool condition,string message){if(!condition)throw new Exception("Sensory QA: "+message);}
    }
}

