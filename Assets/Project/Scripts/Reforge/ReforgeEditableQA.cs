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
    public sealed class ReforgeEditableQA:MonoBehaviour
    {
        private string output;
        private ReforgeGame game;
        private readonly List<string> failures=new List<string>();
        private Vector2 editedButtonPosition;
        private void EditBeforeStart(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="Level2")return;var root=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ReforgeGame>(true)).FirstOrDefault();if(root==null)return;
            var label=root.GetComponentsInChildren<Text>(true).First(t=>t.name=="入口标签");label.text="可编辑烟道标记";
            var button=root.GetComponentsInChildren<Button>(true).First(b=>b.name=="StoveFire");var rect=(RectTransform)button.transform;rect.anchoredPosition+=new Vector2(25,-15);editedButtonPosition=rect.anchoredPosition;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]private static void Launch(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-reforge-editable-qa")>=0)new GameObject("EditableQA").AddComponent<ReforgeEditableQA>();}
        private void Awake(){Application.runInBackground=true;DontDestroyOnLoad(gameObject);output=Path.Combine(Application.dataPath,"..","EditableQA");var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-reforge-qa-output");if(n>=0&&n+1<args.Length)output=args[n+1];Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"STATUS.txt"),"boot");Application.logMessageReceived+=Log;}
        private void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)failures.Add(message+"\n"+stack);}
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool next;object current=null;try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}catch(Exception e){File.WriteAllText(Path.Combine(output,"FAILED.txt"),e+"\n"+string.Join("\n",failures));Application.Quit(2);yield break;}if(!next){stack.Pop();continue;}if(current is IEnumerator child)stack.Push(child);else yield return current;}
        }
        private IEnumerator Run()
        {
            Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.3f);Screen.SetResolution(1600,900,false);yield return new WaitForSecondsRealtime(.3f);
            SceneManager.sceneLoaded+=EditBeforeStart;
            yield return Load("Index");Require(game.editablePrefab,"home editable");yield return Shot("home");
            yield return Load("Select");var pages=FindObjectOfType<UIPageSwitch>(true);Require(pages!=null&&pages.uiPanels.Length==5,"original selection restored");DataSystem.instance.UnlockLevel(5);pages.SwitchToPage(4);yield return new WaitForEndOfFrame();yield return Shot("original-selection-page5");
            var bench=FindObjectOfType<ReforgeTestBench>();Require(bench!=null,"testbench exists");bench.Toggle();yield return Shot("testbench");bench.Toggle();
            for(int chapter=1;chapter<=5;chapter++){
                yield return Load("Level"+chapter);game.PrepareTestStage(true);yield return new WaitForEndOfFrame();Require(game.editablePrefab,"chapter prefab "+chapter);Require(game.GetComponentsInChildren<CanvasRenderer>(true).Length>100,"serialized graphics "+chapter);
                foreach(var ink in game.GetComponentsInChildren<ReforgeInkPath>(true))Require(ink.GetComponent<CanvasRenderer>()!=null,"ink canvas renderer");
                Require(game.navigation.CanStand(game.Walker.Position),"spawn traversable "+chapter);Require(!game.navigation.CanStand(new Vector2(10,-10)),"map boundary blocks "+chapter);
                yield return Shot("chapter"+chapter+"-world");
                string[] screens=chapter==1?new[]{"water","cows"}:chapter==2?new[]{"smoke","vase","rubbing","seats","vessels","banquet","drums"}:chapter==3?new[]{"roadclue","roadmap"}:chapter==4?new[]{"gods","stars"}:new[]{"identity","timeline","memoryscene","memoryrestore"};
                foreach(string screen in screens){game.Open(screen);yield return new WaitForEndOfFrame();if(chapter==2&&screen=="smoke"){Require(game.GetComponentsInChildren<Text>(false).Any(t=>t.text=="可编辑烟道标记"),"authored text preserved");var button=game.GetComponentsInChildren<Button>(false).First(b=>b.name=="StoveFire");Require(Vector2.Distance(((RectTransform)button.transform).anchoredPosition,editedButtonPosition)<.1f,"authored button layout preserved");}yield return Shot("chapter"+chapter+"-"+screen+"-initial");game.Close();}
                game.Open("journal");yield return new WaitForEndOfFrame();game.Close();game.Open("hint");yield return new WaitForEndOfFrame();game.Close();
                if(chapter==1){
                    Require(game.navigation.mapSize.x==5760&&game.navigation.mapSize.y==3240,"farm three times dimensions");Require(Vector2.Distance(game.farmYard.whiteCow.anchoredPosition,game.farmYard.whiteTarget)>1000,"cow starts outside target");
                    game.PrepareTestStage(false);game.Walker.speed=2500;game.farmYard.cowSpeed=2500;game.farmYard.fleeDistance=0;
                    for(int cow=0;cow<2;cow++){
                        Vector2 spawn=cow==0?game.farmYard.whiteSpawn:game.farmYard.blackSpawn,target=cow==0?game.farmYard.whiteTarget:game.farmYard.blackTarget;
                        game.Walker.Teleport(spawn+new Vector2(130,0));game.Open("cows");yield return Click(cow==0?"SendWhite":"SendBlack");Require(game.State.values[5+cow]==0,"guide does not teleport cow");game.Walker.Go(target,null);float deadline=Time.realtimeSinceStartup+15;while(game.State.values[5+cow]!=1&&Time.realtimeSinceStartup<deadline){Require(game.navigation.CanStand(game.Walker.Position),"player stays in farm");yield return null;}Require(game.State.values[5+cow]==1,"physical cow reaches target "+cow);
                    }game.Act("plough.connect");yield return Shot("farm-physical-herding");
                }else if(chapter==3){
                    game.roadJourney.transitionSpeed=3500;for(int node=0;node<6;node++){
                        var stage=game.roadJourney.stages[node];Require(game.roadJourney.CurrentStage==node&&stage.gameObject.activeSelf,"correct scene active "+node);Require(stage.exits.Length==ReforgeRules.RoadCounts[node],"route count "+node);Vector2 old=game.Walker.companion.rectTransform.anchoredPosition;
                        yield return Shot("road-stage"+node);game.roadJourney.Choose(ReforgeRules.RoadAnswers[node]);float deadline=Time.realtimeSinceStartup+12;bool moved=false;while(game.roadJourney.travelling&&Time.realtimeSinceStartup<deadline){moved|=Vector2.Distance(old,game.Walker.companion.rectTransform.anchoredPosition)>10;Require(game.navigation.CanStand(game.Walker.Position),"player on road "+node);Require(game.navigation.CanStand(game.Walker.companion.rectTransform.anchoredPosition),"courier on road "+node);yield return null;}Require(moved,"courier moves along road "+node);Require(game.State.node==node+1&&game.roadJourney.CurrentStage==node+1,"new route loaded "+node);game.Close();
                    }
                }else{
                    for(int i=0;i<8;i++)game.State.done[i]=true;if(chapter==5){game.State.done[4]=true;game.State.values[20]=3;}if(chapter==4){for(int i=0;i<4;i++)game.State.values[i+1]=ReforgeRules.GodPositions[i];game.State.done[8]=game.State.done[9]=true;
                        Screen.SetResolution(2340,1080,false);yield return new WaitForSecondsRealtime(.2f);game.State.done[8]=false;game.Open("stars",1);yield return new WaitForEndOfFrame();var drag=game.GetComponentInChildren<ReforgeDragToken>();Require(drag!=null,"editable drag exists");var pointer=new PointerEventData(EventSystem.current);drag.OnBeginDrag(pointer);var delta=drag.target-((RectTransform)drag.transform).anchoredPosition;var canvas=drag.GetComponentInParent<Canvas>();var fit=drag.GetComponentInParent<ReforgeDesignFit>();pointer.delta=new Vector2(delta.x*canvas.scaleFactor*fit.transform.localScale.x,delta.y*canvas.scaleFactor*fit.transform.localScale.y);drag.OnDrag(pointer);drag.OnEndDrag(pointer);Require(game.State.done[8],"wide-screen drag registration");yield return Shot("full-screen-wide-stars");game.Close();Screen.SetResolution(1600,900,false);yield return new WaitForSecondsRealtime(.2f);
                    }
                }
                game.Open("restore");yield return new WaitForEndOfFrame();Require(ReforgeRules.MainReady(game.State),"main ready "+chapter);
                for(int i=0;i<9;i++)
                {
                    int other=Array.IndexOf(game.State.values,i,50,9)-50;
                    if(other==i)continue;
                    yield return Click("JigsawPiece"+i);
                    yield return Click("JigsawPiece"+other);
                }
                Require(game.State.done[20],"nine-piece restoration "+chapter);
                yield return Shot("chapter"+chapter+"-jigsaw");
                yield return Click("WaterTest");
                Require(game.State.complete,"chapter finished "+chapter);Require(SaveManager.Instance.SaveNow(),"saved chapter "+chapter);
            }
            Require(failures.Count==0,"no Unity errors: "+string.Join("\n",failures));File.WriteAllText(Path.Combine(output,"PASS.txt"),"PASS original selection, visible testbench, serialized prefab UI, no missing CanvasRenderer, five full-screen chapters, three-times farm, physical cow guiding, six distinct road stages, courier movement constrained to roads, nine-piece restoration and saves in all five chapters, wide-screen drag. Desktop run; Android hardware not tested.");Application.Quit(0);
        }
        private IEnumerator Load(string scene){File.WriteAllText(Path.Combine(output,"STATUS.txt"),"loading "+scene);SceneManager.LoadScene(scene);yield return new WaitForSecondsRealtime(.4f);game=FindObjectOfType<ReforgeGame>();}
        private IEnumerator Click(string name){yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();var button=game.GetComponentsInChildren<Button>(false).FirstOrDefault(b=>b.name==name&&b.interactable);Require(button!=null,"button "+name);var point=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));var pointer=new PointerEventData(EventSystem.current){position=point};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"raycast "+name+(hits.Count>0?" hit="+hits[0].gameObject.name:""));ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);yield return null;}
        private IEnumerator Shot(string name){yield return new WaitForEndOfFrame();var screenshot=ScreenCapture.CaptureScreenshotAsTexture();Require(screenshot!=null&&screenshot.GetPixel(screenshot.width/2,screenshot.height/2).maxColorComponent>.05f,"rendered "+name);File.WriteAllBytes(Path.Combine(output,name+".png"),screenshot.EncodeToPNG());Destroy(screenshot);}
        private static void Require(bool pass,string message){if(!pass)throw new Exception(message);}
    }
}
