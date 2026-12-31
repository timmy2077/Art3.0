using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgePlaythrough : MonoBehaviour
    {
        private static string output;
        private ReforgeGame game;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Configure()
        {
            string[] args=Environment.GetCommandLineArgs();bool enabled=Array.IndexOf(args,"-reforge-qa")>=0||Array.IndexOf(args,"-reforge-editable-qa")>=0||Array.IndexOf(args,"-reforge-magnet-qa")>=0;
            bool farm=Array.IndexOf(args,"-farm-drainage-qa")>=0;
            bool waterUI=Array.IndexOf(args,"-reforge-water-ui-qa")>=0;
            bool roadSecret=Array.IndexOf(args,"-reforge-road-secret-qa")>=0;
            bool sensory=Array.IndexOf(args,"-third-sensory-qa")>=0;
            bool thirdJourney=Array.IndexOf(args,"-third-journey-qa")>=0;
            ReforgeGame.TestMode=thirdJourney||sensory||farm;SaveManager.VerificationMode=enabled||waterUI||roadSecret||thirdJourney||sensory||farm||Array.IndexOf(args,"-reforge-nosave-qa")>=0;
            int i=Array.IndexOf(args,"-reforge-qa-output");output=i>=0&&i+1<args.Length?args[i+1]:Path.Combine(Application.temporaryCachePath,"ReforgeQA","Screens");
            SaveManager.VerificationDirectory=farm||waterUI||sensory||roadSecret||Array.IndexOf(args,"-reforge-nosave-qa")>=0?Path.Combine(output,"IsolatedSave"):null;
        }
        private IEnumerator Start()
        {
            game=GetComponent<ReforgeGame>();Directory.CreateDirectory(output);
            yield return null;yield return null;
            var stack=new System.Collections.Generic.Stack<IEnumerator>();stack.Push(Run());
            while(stack.Count>0){bool next;object current=null;try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}catch(Exception e){File.WriteAllText(Path.Combine(output,"FAILED.txt"),"chapter="+game.chapter+"\n"+e);Debug.LogException(e);Application.Quit(2);yield break;}if(!next){stack.Pop();continue;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;}
        }
        private IEnumerator SetWaterBoard(int stage)
        {
            int[] turns={0,1,2,3,1,1,1,1,3,0,3,1};if(stage>0)turns[6]=2;
            for(int i=0;i<12;i++)if(!ReforgeWaterNetwork.Fixed(i))for(int n=0;n<4&&game.State.values[24+i]!=turns[i];n++)yield return Click("WaterRotate"+i);
            for(int i=0;i<2;i++)if(game.State.values[40+i]!=(stage==1&&i==1?1:0))yield return Click("WaterGate"+i);
        }
        private IEnumerator Run()
        {
            // A resize initializes a swapchain even when Windows starts the QA window hidden.
            Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.15f);Screen.SetResolution(1600,900,false);yield return new WaitForSecondsRealtime(.3f);
            if(game.home){DataSystem.instance.ClearAllData();yield return Shot("home");yield return Click("HomeNew");yield return Click("CancelNew");yield return Click("HomeSelect");yield return Click("NameConfirm");Require(SceneManager.GetActiveScene().name=="Index","empty name rejected");var input=game.GetComponentInChildren<InputField>();Require(input!=null,"name entry opened");input.text="QA旅人";yield return Shot("name");yield return Click("NameConfirm");yield break;}
            if(game.menu){yield return Shot("selection");yield return Click("ChapterEnter1");yield break;}
            yield return Shot("chapter"+game.chapter+"-world");
            if(game.chapter==1){
                var hold=game.GetComponentsInChildren<ReforgeHold>().First(x=>x.direction==Vector2.right);Vector2 before=game.Walker.Position;var pointer=new PointerEventData(EventSystem.current);hold.OnPointerDown(pointer);yield return new WaitForSecondsRealtime(.2f);hold.OnPointerUp(pointer);Require(game.Walker.Position.x>before.x+10,"held touch movement");
                var ground=game.GetComponentInChildren<ReforgeWorldClick>();var groundRect=(RectTransform)ground.transform;before=game.Walker.Position;pointer.position=RectTransformUtility.WorldToScreenPoint(null,groundRect.TransformPoint(new Vector3(before.x+80,before.y,0)));ground.OnPointerClick(pointer);yield return new WaitForSecondsRealtime(.4f);Require(game.Walker.Position.x>before.x+40,"tap to walk");
                game.OpenMain();yield return null;yield return SetWaterBoard(0);
                yield return Click("WaterTest");Require(game.State.done[0]&&!game.State.done[1],"water starts wheel before latch");yield return Click("WaterLock");Require(game.State.done[1],"manual latch");yield return Shot("chapter1-water");
                yield return SetWaterBoard(1);yield return Click("WaterTest");Require(game.State.done[2],"drain");
                yield return SetWaterBoard(2);yield return Click("WaterTest");yield return Click("CloseOverlay");game.Open("secret");yield return null;yield return Click("SecretFarmCollect");Require(game.State.egg,"mulberry collection");
                yield return Click("CloseOverlay");game.OpenMain();yield return null;yield return Click("FarGate");yield return Click("SendWhite");yield return Click("NearGate");yield return Click("SendBlack");yield return Shot("chapter1-cows");yield return Click("ConnectPlough");
            }else if(game.chapter==2){
                game.OpenMain();yield return null;yield return SolveSmoke();yield return Click("StoveFire");Require(game.State.done[0],"stove");yield return Shot("chapter2-smoke");
                yield return Click("SmokeNext");for(int i=0;i<3;i++)yield return Click("VaseInner");for(int i=0;i<3;i++)yield return Click("VaseOuter");yield return Click("VaseOpen");yield return Click("VaseOpen");yield return Click("UseCharcoal");Require(game.State.done[3],"charcoal rubbing");yield return Shot("chapter2-rubbing");yield return Click("RubbingNext");
                for(int i=0;i<3;i++)yield return SeatGuest(i,Array.IndexOf(ReforgeRules.KitchenSeats,i));yield return Click("CheckSeats");yield return Click("NextBanquet");
                for(int i=0;i<3;i++){yield return Click("Pick"+i);yield return Click("Slot"+i);}yield return Click("CheckVessels");yield return Click("NextBanquet");for(int i=0;i<3;i++)yield return Click("BanquetAction"+i);Require(game.State.done[6],"banquet sequence");yield return Shot("chapter2-banquet");
                yield return Click("CloseOverlay");game.Open("secret");yield return null;foreach(int beat in new[]{0,1,0,0,1})yield return Click(beat==0?"DrumLeft":"DrumRight");Require(game.State.egg,"drums");yield return Click("CloseOverlay");game.Open("restore");yield return null;
            }else if(game.chapter==3){
                game.OpenMain();yield return null;yield return Click("ChooseRoad0");Require(game.State.node==0&&game.State.mistakes==1,"wrong road retains checkpoint");yield return Shot("chapter3-loop");
                for(int node=0;node<6;node++){
                    if(node>0){game.Open("roadclue");yield return null;}
                    if(node==3){yield return Click("ChooseRoad2");yield return Click("SecretRoadCollect");Require(game.State.egg,"hunting branch");yield return Click("CloseOverlay");game.Open("roadclue");yield return null;}
                    if(node==4)yield return Shot("chapter3-two-conditions");yield return Click("ChooseRoad"+ReforgeRules.RoadAnswers[node]);Require(game.State.node==node+1,"road progress "+node);
                }
            }else if(game.chapter==4){
                game.OpenMain();yield return null;yield return Click("NorthRotate");yield return Click("NorthRotate");yield return Click("NorthCheck");
                for(int slot=0;slot<4;slot++){yield return Click("PickGod"+ReforgeRules.GodPositions[slot]);yield return Click("GodSlot"+slot);}Require(ReforgeRules.PositionsReady(game.State),"god placement");yield return Shot("chapter4-dial");
                for(int animal=0;animal<4;animal++){
                    game.Open("stars",animal);
                    yield return null;
                    foreach(int node in ReforgeRules.StarLetterPaths[animal])yield return Click("StarNode"+node);yield return Click("StarCheck");Require(game.State.done[animal+1],"star trail "+animal);yield return Shot("chapter4-gallery"+animal);
                }
                game.Open("gods");yield return null;for(int animal=0;animal<4;animal++)while(game.State.values[animal+5]!=ReforgeRules.GodHeads[animal])yield return Click("TurnGod"+animal);
                yield return Click("GodCheck");Require(game.State.done[6],"star ring");yield return Click("CloseOverlay");game.Open("secret");yield return null;yield return Click("SecretFlip");yield return Snap();Require(game.State.egg,"feathered immortal");yield return Click("CloseOverlay");game.Open("restore");yield return null;
            }else if(game.chapter==5){
                yield return Click("RailMainPuzzle");for(int i=0;i<4;i++){yield return Click("PersonName"+i);yield return Click("PersonSlot"+i);}yield return Click("IdentityCheck");Require(game.State.done[0],"identities");yield return Shot("chapter5-identity");yield return Click("CloseOverlay");yield return Click("RailMainPuzzle");
                int[] levels={0,0,1,1,2};for(int i=0;i<5;i++){yield return Click("EventPick"+i);yield return Click("EventStage"+levels[i]);}yield return Click("TimelineCheck");Require(game.State.done[1],"parallel events");yield return Shot("chapter5-timeline");yield return Click("CloseOverlay");yield return Click("RailMainPuzzle");
                int[][] placements={new[]{3,0},new[]{2,1},new[]{0,1}};for(int stage=0;stage<3;stage++){for(int slot=0;slot<2;slot++){yield return Click("RestorePerson"+placements[stage][slot]);yield return Click("RestoreLocation"+slot);}yield return Click("RestoreSceneCheck");}Require(game.State.done[4],"reunion");yield return Shot("chapter5-reunion");
                yield return Click("CloseOverlay");yield return Click("RailSecret");yield return Click("GateFragment2");yield return Click("GateFragment0");yield return Click("GateFragment0");yield return Click("GateFragment1");yield return Click("SecretGateCheck");Require(game.State.egg,"phoenix gate");yield return Click("CloseOverlay");yield return Click("RailRestore");
            }
            Require(ReforgeRules.MainReady(game.State),"main ready");
            game.Open("restore");
            for(int i=0;i<9;i++)
            {
                int other=Array.IndexOf(game.State.values,i,50,9)-50;
                if(other==i)continue;
                yield return Click("JigsawPiece"+i);
                yield return Click("JigsawPiece"+other);
            }
            yield return Click("WaterTest");
            Require(game.State.complete,"collected main brick");
            Require(DataSystem.instance.IsBrickUnlocked(ReforgeRules.BrickIds[game.chapter-1])&&DataSystem.instance.IsBrickUnlocked(ReforgeRules.EggIds[game.chapter-1]),"main and optional collection persisted");
            if(game.chapter<5)Require(DataSystem.instance.IsLevelUnlocked(game.chapter+1),"next chapter unlocked");else Require(SaveManager.Instance.GetInt("Reforge.CampaignCompleted",0)==1,"campaign completion persisted");
            string json=JsonUtility.ToJson(game.State);Require(ReforgeRules.IsValid(JsonUtility.FromJson<ReforgeState>(json)),"save round trip");
            SaveManager.Instance.SetString("Reforge.v1.chapter."+game.chapter,json);Require(SaveManager.Instance.SaveNow()&&File.Exists(SaveManager.Instance.SavePath),"isolated save on disk");Require(SaveManager.Instance.GetString("Reforge.v1.chapter."+game.chapter,"")==json,"saved chapter data");
            yield return Shot("chapter"+game.chapter+"-complete");File.WriteAllText(Path.Combine(output,"chapter"+game.chapter+"-PASS.json"),json);
            if(game.chapter<5){SceneManager.LoadScene("Level"+(game.chapter+1));yield break;}
            Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.3f);game.Open("restore");yield return Shot("android-layout-1280x720");
            Screen.SetResolution(2340,1080,false);yield return new WaitForSecondsRealtime(.3f);yield return Shot("android-layout-2340x1080");
            File.WriteAllText(Path.Combine(output,"PASS.txt"),"Home, selection, five chapters and five optional collections passed through raycast-checked UI pointer events. Held touch and tap-to-walk movement, drag registration and isolated disk saves passed. Landscape captured at 1600x900, 1280x720 and 2340x1080, including wide-screen drag. Desktop simulation; not Android hardware verification.");Application.Quit(0);
        }
        private IEnumerator Click(string name)
        {
            // New graphics receive their raycast depth during the first render pass.
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();Button b=game.GetComponentsInChildren<Button>(false).FirstOrDefault(x=>x.name==name&&x.interactable);
            if(b==null)throw new Exception("UI button not found: "+name);
            var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)b.transform).TransformPoint(((RectTransform)b.transform).rect.center))};
            var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            if(hits.Count==0||hits[0].gameObject.GetComponentInParent<Button>()!=b){yield return Shot("blocked-"+name);throw new Exception("Pointer blocked: "+name+" point="+pointer.position+" rect="+((RectTransform)b.transform).rect+" color="+(b.targetGraphic!=null?b.targetGraphic.color.ToString():"none")+" cull="+(b.targetGraphic!=null&&b.targetGraphic.canvasRenderer.cull)+" hits="+string.Join(",",hits.Select(x=>x.gameObject.name)));}
            ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerClickHandler);yield return null;yield return new WaitForSecondsRealtime(.02f);
        }
        private IEnumerator Drag(string name)
        {
            yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();var token=game.GetComponentsInChildren<ReforgeDragToken>(false).FirstOrDefault(x=>x.name==name);if(token==null)throw new Exception("drag token not found: "+name);var pointer=new PointerEventData(EventSystem.current);var rect=(RectTransform)token.transform;pointer.position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));token.OnBeginDrag(pointer);var delta=token.target-rect.anchoredPosition;var canvas=token.GetComponentInParent<Canvas>();var fit=token.GetComponentInParent<ReforgeDesignFit>();pointer.delta=new Vector2(delta.x*canvas.scaleFactor*fit.transform.localScale.x,delta.y*canvas.scaleFactor*fit.transform.localScale.y);pointer.position+=pointer.delta;token.OnDrag(pointer);token.OnEndDrag(pointer);yield return null;
        }
        private IEnumerator SeatGuest(int guest,int seat)
        {
            yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();
            var token=game.GetComponentsInChildren<ReforgeGuestDrag>(false).Single(t=>t.guest==guest);
            var target=token.seats[seat];var pointer=new PointerEventData(EventSystem.current);
            pointer.position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)token.transform).TransformPoint(((RectTransform)token.transform).rect.center));
            token.OnBeginDrag(pointer);Vector2 destination=RectTransformUtility.WorldToScreenPoint(null,target.TransformPoint(target.rect.center));
            pointer.delta=destination-pointer.position;pointer.position=destination;token.OnDrag(pointer);token.OnEndDrag(pointer);
            Require(game.State.values[5+seat]==guest,"guest drag reaches seat");yield return null;
        }
        private IEnumerator SolveSmoke()
        {
            for(int i=0;i<ReforgeRules.SmokeBoardCount;i++){
                if(i==ReforgeRules.SmokeBlockedCell)continue;
                int turns=(ReforgeRules.SmokeSolution[i]-game.State.values[ReforgeRules.SmokeBoardStart+i]+4)%4;
                for(int n=0;n<turns;n++)yield return Click("SmokeRotate"+i);
            }
        }
        private IEnumerator Snap()
        {
            var token=game.GetComponentsInChildren<ReforgeDragToken>(false).FirstOrDefault();if(token==null)throw new Exception("Drag token not found");
            var e=new PointerEventData(EventSystem.current);token.OnBeginDrag(e);e.delta=(token.target-((RectTransform)token.transform).anchoredPosition)*ReforgeUI.PointerScale(token.transform);token.OnDrag(e);token.OnEndDrag(e);yield return null;
        }
        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();Texture2D image=ScreenCapture.CaptureScreenshotAsTexture();if(image==null)throw new Exception("Screenshot failed "+name);Require(image.GetPixel(image.width/2,image.height/2).maxColorComponent>.1f,"rendered screenshot "+name);File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());Destroy(image);
        }
        private static void Require(bool value,string step){if(!value)throw new Exception("Playthrough failed: "+step);}
    }
}

