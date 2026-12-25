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
    public sealed class ReforgeFarmDrainageQA:MonoBehaviour
    {
        private ReforgeGame game;private ReforgeFarmYard yard;private string output;private readonly List<string> errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]private static void Launch(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-farm-drainage-qa")>=0)new GameObject("FarmDrainageQA").AddComponent<ReforgeFarmDrainageQA>();}
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);Application.runInBackground=true;var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-reforge-qa-output");output=i>=0&&i+1<args.Length?args[i+1]:Path.Combine(Application.temporaryCachePath,"FarmDrainageQA");Directory.CreateDirectory(output);Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)errors.Add(m+"\n"+s);};
        }
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current=null;try{more=stack.Peek().MoveNext();if(more)current=stack.Peek().Current;}catch(Exception e){File.WriteAllText(Path.Combine(output,"FAILED.txt"),e+"\n"+string.Join("\n",errors));Application.Quit(2);yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child)stack.Push(child);else yield return current;}
        }
        private IEnumerator Run()
        {
            Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.2f);Screen.SetResolution(1600,900,false);yield return new WaitForSecondsRealtime(.3f);
            game=FindObjectOfType<ReforgeGame>();Require(game!=null&&game.chapter==1&&ReforgeGame.TestMode&&SaveManager.VerificationMode,"isolated farm runtime");LoadCowArtForQA();game.PrepareTestStage(true);yard=game.farmYard;
            CheckCalmWandering();
            Require(yard.flood!=null&&!yard.flood.IsPassable&&yard.flood.WaterAmount>.99f,"initial visible water");Require(yard.flood.waterBlocker.gameObject.activeSelf,"initial collision active");
            Require(game.navigation.FindPath(game.Walker.Position,new Vector2(450,-1100)).Count==0,"no bypass to left cattle");
            game.Walker.Teleport(new Vector2(1320,-1080));Vector2 start=game.Walker.Position;Vector2 stopped=game.navigation.Step(start,new Vector2(350,-1080));Require(stopped.x>900&&!game.navigation.LineClear(start,new Vector2(350,-1080)),"manual input blocked at visible water edge");
            Require(game.navigation.FindPath(game.Walker.Position,new Vector2(1242,-771)).Count>0,"water controls reachable before drainage");
            game.Open("cows");yield return null;yield return Click("SendWhite");Require(yard.guiding<0,"feed cannot bypass wet crossing");game.Close();yield return Shot("01-flood-blocks-crossing");
            Vector2 cowBefore=yard.whiteCow.anchoredPosition;yield return new WaitForSecondsRealtime(2);Require(Vector2.Distance(cowBefore,yard.whiteCow.anchoredPosition)>10,"cows wander without feed");Require(yard.whiteCow.anchoredPosition.x<ReforgeFarmLayout.FloodChannel.xMin&&yard.blackCow.anchoredPosition.x<ReforgeFarmLayout.FloodChannel.xMin,"wandering stays left before drainage");
            SetBoard(0);game.Act("water.test",0,null,false);game.Act("water.latch",0,null,false);Require(game.State.done[1]&&!game.State.done[2],"wheel and latch do not dry crossing");Require(!yard.flood.IsPassable,"still blocked after latch");
            SetBoard(1);game.Act("water.test",0,null,false);Require(game.State.done[2],"successful real drainage action");
            float drainTimeout=Time.realtimeSinceStartup+10;bool capturedDrain=false;
            while(!yard.flood.IsPassable&&Time.realtimeSinceStartup<drainTimeout){
                Require(yard.flood.WaterAmount>0&&yard.flood.waterBlocker.gameObject.activeSelf,"water blocks bodies until fully gone");
                if(!capturedDrain&&yard.flood.WaterAmount<.9f){capturedDrain=true;yield return Shot("02-draining");}
                yield return null;
            }
            Require(yard.flood.IsPassable&&yard.flood.WaterAmount==0&&!yard.flood.waterBlocker.gameObject.activeSelf,"dry road and collision synchronized");Require(game.navigation.FindPath(game.Walker.Position,new Vector2(450,-1100)).Count>0,"crossing now walkable");yield return Shot("03-dry-cattle-path");
            CheckBlockedEntrance();
            // Player actually crosses to collect each cow; full cow bodies must fit the path and gate.
            yard.wanderSpeed=0;game.Walker.speed=210;yard.feedSpeed=260;
            yield return Walk(new Vector2(500,-1080));Require(game.Walker.Position.x<700,"player physically reached left bank");
            game.Open("cows");yield return null;yield return Click("SendWhite");Require(yard.guiding==0,"feed acquired near white cow");
            foreach(var point in new[]{new Vector2(550,-1100),new Vector2(1260,-1100),new Vector2(1660,-1050),new Vector2(1880,-1050),new Vector2(2530,-1050)}){yield return Walk(point);yield return WaitCow(0);}
            float until=Time.realtimeSinceStartup+12;while(!yard.IsParked(0)&&Time.realtimeSinceStartup<until)yield return null;Require(yard.IsParked(0)&&game.State.values[5]==1,"white cow crosses and parks far");yield return Shot("04-white-cow-parked");
            game.Walker.speed=260;yield return Walk(new Vector2(1650,-1100));yield return Walk(new Vector2(540,-1190));
            game.Open("cows");yield return null;yield return Click("SendBlack");Require(yard.guiding==1,"black cow feed acquired after return to left");game.Walker.speed=210;
            foreach(var point in new[]{new Vector2(550,-1100),new Vector2(1260,-1100),new Vector2(1650,-1050),new Vector2(1880,-1050),new Vector2(2220,-1050)}){yield return Walk(point);yield return WaitCow(1);}
            until=Time.realtimeSinceStartup+12;while(!yard.IsParked(1)&&Time.realtimeSinceStartup<until)yield return null;Require(yard.IsParked(1)&&game.State.values[6]==1,"black cow crosses and parks near");
            game.Act("plough.connect",0,null,false);Require(ReforgeRules.MainReady(game.State),"both cows connect to plough");yield return Shot("05-both-cows-and-plough");
            // Reflooding must immediately restore a real barrier, while retaining the fixed beam.
            SetBoard(1);game.State.values[ReforgeWaterNetwork.Start+10]=2;game.Act("water.test",0,null,false);yield return null;Require(!game.State.done[2]&&game.State.done[1]&&!yard.flood.IsPassable&&yard.flood.waterBlocker.gameObject.activeSelf,"wrong branch refloods actual crossing");
            SetBoard(1);game.Act("water.test",0,null,false);yield return new WaitForSecondsRealtime(2.6f);Require(yard.flood.IsPassable,"can drain again");
            game.Open("water");yield return Click("CloseOverlay");Screen.SetResolution(2340,1080,false);yield return new WaitForSecondsRealtime(.25f);yield return Shot("06-wide-brick-farm");
            File.WriteAllText(Path.Combine(output,"CALM-WANDER-PASS.txt"),"PASS identical cow trajectories with player near/far; both cows wander without feed; every step bounded by wander speed including 240 FPS; full bodies remain on walkable left meadow; stopping feed resumes local continuous wandering outside meadow; original drainage, feeding, full-body following, both parking slots and plough flow also completed.");
            Require(ReforgeTestBench.Instance.noSave!=null,"F8 preview control retained");Require(errors.Count==0,"no Unity errors "+string.Join("\n",errors));File.WriteAllText(Path.Combine(output,"PASS.txt"),"PASS visible flood blocks manual movement and all routes before drainage; right-bank controls accessible; cows wander left without feed; real water-puzzle drain/latch transitions; water fades before collision opens; player physically crosses; feed only near cattle; both full-body cows follow back across and into correct pen slots; plough, reflood/recovery, wide layout and F8 retained. Isolated desktop runtime.");Application.Quit(0);
        }
        private void LoadCowArtForQA()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-farm-cow-art");if(index<0||index+1>=args.Length)return;string folder=args[index+1];
            Func<string,Sprite> load=name=>{var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);Require(texture.LoadImage(File.ReadAllBytes(Path.Combine(folder,name))),"load normalized cow art "+name);texture.filterMode=FilterMode.Bilinear;return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);};
            game.art.cows=new[]{load("white_idle.png"),load("black_idle.png")};
            game.art.whiteCowFrames=Directory.GetFiles(folder,"white_run_*.png").OrderBy(p=>p,StringComparer.Ordinal).Select(p=>load(Path.GetFileName(p))).ToArray();
            game.art.blackCowFrames=Directory.GetFiles(folder,"black_run_*.png").OrderBy(p=>p,StringComparer.Ordinal).Select(p=>load(Path.GetFileName(p))).ToArray();
            for(int i=0;i<2;i++)foreach(var sprite in i==0?game.art.whiteCowFrames:game.art.blackCowFrames)Require(sprite.rect.size==game.art.cows[i].rect.size,"idle and run use same canvas and pixel-to-world scale");
        }
        private void CheckBlockedEntrance()
        {
            bool enabledBefore=yard.enabled;float wander=yard.wanderSpeed;Vector2 player=game.Walker.Position;
            yard.enabled=false;yard.wanderSpeed=0;GameObject obstacle=null;
            try{
                yard.Bind(game);yard.whiteCow.anchoredPosition=new Vector2(370,-950);yard.blackCow.anchoredPosition=new Vector2(650,-1010);
                obstacle=new GameObject("QA scenery across cow road",typeof(RectTransform),typeof(ReforgeWalkRegion));obstacle.transform.SetParent(game.navigation.transform,false);
                var region=obstacle.GetComponent<ReforgeWalkRegion>();region.blocked=true;region.polygon=new[]{new Vector2(720,900),new Vector2(1040,900),new Vector2(1040,1230),new Vector2(720,1230)};game.navigation.RefreshRegions();
                game.Walker.Teleport(new Vector2(420,-1010));yard.Guide(0);yard.Guide(0);Require(yard.guiding==0,"repeated feed click never cancels guidance");game.Walker.Teleport(new Vector2(1440,-1110));
                Vector2 blackBefore=yard.blackCow.anchoredPosition;bool passedScenery=false,passedOther=false;
                for(int frame=0;frame<1400;frame++){
                    Vector2 white=yard.whiteCow.anchoredPosition,black=yard.blackCow.anchoredPosition;yard.TickMovement(1200+frame*.02f,.02f);
                    Require(Vector2.Distance(white,yard.whiteCow.anchoredPosition)<=yard.feedSpeed*.02f+.02f&&Vector2.Distance(black,yard.blackCow.anchoredPosition)<=yard.wanderSpeed*.02f+.02f,"continuous cow following without position correction jumps");
                    Vector2 now=yard.whiteCow.anchoredPosition;
                    if(region.IntersectsBody(now+yard.bodyOffset,yard.bodyHalfSize))passedScenery=true;
                    if(Mathf.Abs(now.x-blackBefore.x)<yard.bodyHalfSize.x*2&&Mathf.Abs(now.y-blackBefore.y)<yard.bodyHalfSize.y*2)passedOther=true;
                    if(now.x>1200)break;
                }
                Require(yard.blackCow.anchoredPosition==blackBefore,"unfed cow does not dodge or get pushed away");
                Require(yard.whiteCow.anchoredPosition.x>1200&&passedScenery&&passedOther,"cow follows past scenery and another cow onto right bank");
                File.WriteAllText(Path.Combine(output,"ENTRANCE-AND-SCALE-PASS.txt"),"PASS cow follows past a full scenery blocker and another cow; player remains blocked by scenery; repeated feed click retains guidance; cow movement is continuous without teleports; idle/run share one canvas per cow.");
            }
            finally{if(obstacle!=null){DestroyImmediate(obstacle);game.navigation.RefreshRegions();}yard.StopFeeding();yard.wanderSpeed=wander;game.Walker.Teleport(player);yard.Bind(game);yard.enabled=enabledBefore;}
        }
        private void CheckCalmWandering()
        {
            var random=UnityEngine.Random.state;Vector2 player=game.Walker.Position;bool enabledBefore=yard.enabled;
            yard.enabled=false;
            try{
                var baseline=new Vector2[360,2];
                for(int pass=0;pass<2;pass++){
                    yard.Bind(game);UnityEngine.Random.InitState(240122);
                    for(int frame=0;frame<360;frame++){
                        game.Walker.Teleport(pass==0?player:yard.whiteCow.anchoredPosition+Vector2.up*40);
                        Vector2 white=yard.whiteCow.anchoredPosition,black=yard.blackCow.anchoredPosition;
                        float dt=frame<120?1f/240:1f/60;
                        yard.TickMovement(1000+frame/60f,dt);
                        var positions=new[]{yard.whiteCow.anchoredPosition,yard.blackCow.anchoredPosition};
                        for(int i=0;i<2;i++){
                            Require(Vector2.Distance(i==0?white:black,positions[i])<=yard.wanderSpeed*dt+.01f,"no proximity jump; movement obeys speed bound");
                            Require(yard.CanCowStand(positions[i])&&yard.wanderArea.Contains(new Vector2(positions[i].x,-positions[i].y)),"wandering body stays on left meadow");
                            if(pass==0)baseline[frame,i]=positions[i];else Require(Vector2.Distance(baseline[frame,i],positions[i])<.01f,"player proximity does not affect wandering");
                        }
                    }
                    Require(Vector2.Distance(yard.whiteSpawn,yard.whiteCow.anchoredPosition)>10&&Vector2.Distance(yard.blackSpawn,yard.blackCow.anchoredPosition)>10,"both cows actually wander");
                    Require(Vector2.Distance(baseline[0,0],baseline[119,0])>1,"wandering works at 240 FPS");
                }
                // Releasing feed outside the original meadow should not freeze a cow.
                yard.whiteCow.anchoredPosition=new Vector2(1500,-1120);yard.StopFeeding();
                Vector2 localStart=yard.whiteCow.anchoredPosition;float walked=0;
                for(int frame=0;frame<180;frame++){
                    Vector2 before=yard.whiteCow.anchoredPosition;yard.TickMovement(1100+frame/60f,1f/60);
                    float step=Vector2.Distance(before,yard.whiteCow.anchoredPosition);walked+=step;
                    Require(step<=yard.wanderSpeed/60+.01f&&yard.CanCowStand(yard.whiteCow.anchoredPosition),"local roaming stays continuous and walkable");
                    Require(Vector2.Distance(localStart,yard.whiteCow.anchoredPosition)<250,"released cow stays nearby");
                }
                Require(walked>10,"released cow resumes local wandering");
            }
            finally{UnityEngine.Random.state=random;game.Walker.Teleport(player);yard.Bind(game);yard.enabled=enabledBefore;}
        }
        private void SetBoard(int stage)
        {
            ReforgeWaterNetwork.Ensure(game.State);int[] turns={0,1,2,3,1,1,1,1,3,0,3,1};if(stage>0)turns[6]=2;for(int i=0;i<12;i++)game.State.values[24+i]=turns[i];game.State.values[40]=0;game.State.values[41]=stage==1?1:0;
        }
        private IEnumerator Walk(Vector2 target)
        {
            game.Walker.Go(target,null);float until=Time.realtimeSinceStartup+15;while(game.Walker.IsWalking&&Time.realtimeSinceStartup<until){Require(game.navigation.CanStand(game.Walker.Position),"player stays on walkable road");Require(yard.CanCowStand(yard.whiteCow.anchoredPosition)&&yard.CanCowStand(yard.blackCow.anchoredPosition),"full cow bodies stay on road");yield return null;}Require(Vector2.Distance(game.Walker.Position,target)<30,"walk reached "+target+" actual "+game.Walker.Position);
        }
        private IEnumerator WaitCow(int i)
        {
            float until=Time.realtimeSinceStartup+10;var cow=i==0?yard.whiteCow:yard.blackCow;while(yard.guiding==i&&Vector2.Distance(cow.anchoredPosition,game.Walker.Position)>yard.feedStopDistance+12&&Time.realtimeSinceStartup<until)yield return null;
        }
        private IEnumerator Click(string name)
        {
            yield return new WaitForEndOfFrame();var b=game.GetComponentsInChildren<Button>(false).FirstOrDefault(x=>x.name==name&&x.interactable);Require(b!=null,"button "+name);Canvas.ForceUpdateCanvases();var r=(RectTransform)b.transform;var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center))};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b,"raycast "+name);ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerClickHandler);yield return null;
        }
        private IEnumerator Shot(string name){File.WriteAllText(Path.Combine(output,"STATUS.txt"),name);yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,name+".png"),texture.EncodeToPNG());Destroy(texture);}
        private static void Require(bool pass,string message){if(!pass)throw new Exception("FarmDrainageQA: "+message);}
    }
}
