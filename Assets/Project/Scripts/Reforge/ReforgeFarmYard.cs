using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    public sealed class ReforgeFarmYard:MonoBehaviour
    {
        public RectTransform whiteCow,blackCow;
        public Vector2 whiteSpawn=ReforgeFarmLayout.WhiteSpawn,blackSpawn=ReforgeFarmLayout.BlackSpawn;
        [Tooltip("旧布局备用值；已设置目标标记时，以可移动牛栏内的标记为准。")]
        public Vector2 whiteTarget=ReforgeFarmLayout.WhiteTarget,blackTarget=ReforgeFarmLayout.BlackTarget;
        [Header("牛栏：整体移动这个根物体，碰撞、门和目标一起移动")]
        public RectTransform penRoot,whiteTargetMarker,blackTargetMarker,entranceMarker;
        public ReforgeWalkRegion gateBlocker;
        public GameObject closedGateVisual;
        public Text feedStatus;
        public ReforgeFarmFlood flood;
        [Header("没有拿饲料时，牛在原棚屋空地内走动")]
        public Rect wanderArea=ReforgeFarmLayout.CowMeadow;
        public float wanderSpeed=72,wanderInterval=2.5f;
        [Header("牛的身体碰撞，以脚底为定位点")]
        public Vector2 bodyHalfSize=new Vector2(112,66);
        public Vector2 bodyOffset=new Vector2(0,66);
        // Legacy serialized fields kept for existing prefabs and older editor tools.
        // Proximity no longer changes cow movement.
        [HideInInspector] public float fleeDistance,repelJump,repelCooldown;
        [Header("走动动画")]
        [Min(.05f)] public float runAnimationSeconds=.3f;
        [Header("饲料：选中一头牛后跟着角色绕障碍行走")]
        [Min(1)] public float feedSpeed=260;
        [Min(60)] public float feedStopDistance=155;
        public float targetRadius=130;
        [HideInInspector] public float cowSpeed=220;
        [HideInInspector] public Rect pasture=ReforgeFarmLayout.Pasture;
        [HideInInspector] public int guiding=-1;
        public bool GateOpen=>game!=null&&(game.State.values[3]==1||game.State.values[4]==1);
        public bool IsParked(int i)=>parked[i];
        private ReforgeGame game;
        private readonly bool[] parked=new bool[2];
        private readonly float[] runningUntil=new float[2],nextPath=new float[2];
        private readonly List<Vector2>[] feedPaths={new List<Vector2>(),new List<Vector2>()};
        private readonly Vector2[] pathGoals=new Vector2[2];
        private readonly Vector2[] wanderGoals=new Vector2[2];
        private readonly Vector2[] wanderOrigins=new Vector2[2];
        private readonly float[] nextWander=new float[2];
        public bool CrossingReady=>game!=null&&game.State.done[2]&&(flood==null||flood.IsPassable);
        public bool CanReachFeed(int i)=>game!=null&&game.Walker!=null&&Vector2.Distance(game.Walker.Position,Cow(i).anchoredPosition)<=430;
        private void Start(){if(game==null){var owner=GetComponentInParent<ReforgeGame>();if(owner!=null&&owner.State!=null)Bind(owner);}}
        public void Bind(ReforgeGame owner)
        {
            game=owner;guiding=-1;if(flood!=null)flood.Bind(owner);RefreshGate();
            for(int i=0;i<2;i++){parked[i]=game.State.values[i+5]==1;runningUntil[i]=nextPath[i]=0;feedPaths[i].Clear();Cow(i).pivot=new Vector2(.5f,0);Vector2 p=parked[i]?Target(i):Spawn(i);Cow(i).anchoredPosition=ClosestCow(p);ResetWander(i);}RefreshFeedStatus();
        }
        private RectTransform Cow(int i)=>i==0?whiteCow:blackCow;
        private Vector2 MapPoint(Transform marker)
        {
            Matrix4x4 matrix=Matrix4x4.identity;for(Transform t=marker;t!=null&&t!=game.navigation.transform;t=t.parent)matrix=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)*matrix;return matrix.MultiplyPoint3x4(Vector3.zero);
        }
        public Vector2 Target(int i){var marker=i==0?whiteTargetMarker:blackTargetMarker;return marker!=null&&game!=null?MapPoint(marker):i==0?whiteTarget:blackTarget;}
        public Vector2 Entrance=>entranceMarker!=null&&game!=null?MapPoint(entranceMarker):new Vector2(1800,-1020);
        private Vector2 Spawn(int i)=>i==0?whiteSpawn:blackSpawn;
        public void Guide(int i)
        {
            if(game==null)return;
            if(!CrossingReady){game.Toast(game.State.done[2]?"水正在退去，等牛道完全露出后再去左侧拿饲料引牛。":"左侧牛群被积水隔开。先排干中间牛道，再过去拿饲料引牛。");return;}
            if(guiding==i){game.Close();RefreshFeedStatus();game.Toast("正在用饲料引"+(i==0?"白牛":"黑牛")+"，继续带路即可。收起请点单独的「收起饲料」。");return;}
            if(!CanReachFeed(i)){game.Close();game.Toast("先沿露出的牛道走到左侧"+(i==0?"白牛":"黑牛")+"附近，再拿饲料引它。");return;}
            if(parked[i]){game.Toast("这头牛已经就位。需要重新带路时，先让它退回。");return;}
            if(!GateOpen)game.Act("gate.toggle",i,null,false);
            else if(game.State.values[i+3]!=1)game.Act("gate.toggle",i,null,false);
            if(guiding>=0)ResetWander(guiding);guiding=i;nextPath[i]=0;feedPaths[i].Clear();feedPaths[i].Add(game.Walker.Position);pathGoals[i]=game.Walker.Position;RefreshGate();game.Close();RefreshFeedStatus();
            game.Toast("拿着饲料带"+(i==0?"白牛":"黑牛")+"走：从标明的左侧入口进入牛栏，再走向套犁位。先白牛后黑牛；需要停止时，点击单独的「收起饲料」。");
        }
        private void ResetWander(int i){wanderOrigins[i]=wanderGoals[i]=Cow(i).anchoredPosition;nextWander[i]=0;}
        public void StopFeeding(){guiding=-1;for(int i=0;i<2;i++){feedPaths[i].Clear();ResetWander(i);}RefreshFeedStatus();if(game!=null)game.Toast("已收起饲料，牛会在附近缓慢走动。");}
        public void ToggleEntrance()
        {
            if(game==null)return;
            if(GateOpen){
                // A closing gate must never materialize inside a cow or the player.
                var entrance=Entrance;
                if(Mathf.Abs(game.Walker.Position.x-entrance.x)<60&&Mathf.Abs(game.Walker.Position.y-entrance.y)<170){game.Toast("先离开门口再关门。");return;}
                for(int i=0;i<2;i++)if(Mathf.Abs(Cow(i).anchoredPosition.x-entrance.x)<bodyHalfSize.x+30&&Mathf.Abs(Cow(i).anchoredPosition.y-entrance.y)<200){game.Toast("牛还在门口，暂时不能关门。");return;}
                if(game.State.values[3]==1)game.Act("gate.toggle",0,null,false);if(game.State.values[4]==1)game.Act("gate.toggle",1,null,false);
            }else{game.Act("gate.toggle",0,null,false);game.Act("gate.toggle",1,null,false);}
            RefreshGate();
        }
        public void Return(int i){if(game==null)return;guiding=-1;parked[i]=false;runningUntil[i]=nextPath[i]=0;feedPaths[i].Clear();Cow(i).anchoredPosition=ClosestCow(Spawn(i));ResetWander(i);game.Act("cow.return",i);}
        public void RefreshGate(){if(game==null)return;bool closed=!GateOpen;if(gateBlocker!=null)gateBlocker.gameObject.SetActive(closed);if(closedGateVisual!=null)closedGateVisual.SetActive(closed);}
        private Vector2 ClosestCow(Vector2 p)=>game.navigation.Closest(p+bodyOffset,bodyHalfSize)-bodyOffset;
        public void ClearFloodedPositions()
        {
            guiding=-1;
            for(int i=0;i<2;i++){feedPaths[i].Clear();if(!CanCowStand(Cow(i).anchoredPosition))Cow(i).anchoredPosition=ClosestCow(Cow(i).anchoredPosition);ResetWander(i);}
        }
        public bool CanCowStand(Vector2 feet)
        {
            if(game==null||feet.x<bodyHalfSize.x||feet.x>game.mapDimensions.x-bodyHalfSize.x||feet.y<-game.mapDimensions.y||feet.y>-bodyHalfSize.y*2)return false;
            // Cows ignore scenery, fences and one another. Undrained water remains a puzzle gate.
            return flood==null||flood.waterBlocker==null||!flood.waterBlocker.gameObject.activeInHierarchy||!flood.waterBlocker.IntersectsBody(feet+bodyOffset,bodyHalfSize);
        }
        public Vector2 TraceCow(Vector2 from,Vector2 to,int index=-1)
        {
            int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)/8));Vector2 result=from;
            for(int step=1;step<=count;step++){
                Vector2 p=Vector2.Lerp(from,to,step/(float)count);if(!CanCowStand(p))break;
                result=p;
            }
            return result;
        }
        private void RefreshFeedStatus(){if(feedStatus==null)return;feedStatus.gameObject.SetActive(guiding>=0);if(guiding>=0&&game!=null&&game.Walker!=null){feedStatus.text="饲料 · "+(guiding==0?"白牛":"黑牛");feedStatus.rectTransform.anchoredPosition=game.Walker.Position+new Vector2(70,125);}}
        private void Update(){TickMovement(Time.unscaledTime,Mathf.Min(Time.unscaledDeltaTime,.05f));RefreshFeedStatus();}
        // Compatibility for existing editor verification tools.
        public void TickRepulsion(float now){TickMovement(now,1f/60);}
        public void TickRepulsion(float now,float deltaTime){TickMovement(now,deltaTime);}
        public void TickMovement(float now,float deltaTime)
        {
            if(game==null||game.Walker==null||game.navigation==null)return;RefreshGate();if(game.Walker.blocked||ReforgeTestBench.IsOpen||DebugUnlockPanel.BlocksGameplayInput)return;
            // Safety net for the farm interaction: after drainage, approaching an unparked cow
            // automatically keeps it in the feed-follow state even if the overlay button click
            // was missed or the panel closed during input. The cow never follows before drainage.
            if(guiding<0&&CrossingReady){
                int nearest=-1;float distance=430;
                for(int candidate=0;candidate<2;candidate++)if(!parked[candidate]){float d=Vector2.Distance(game.Walker.Position,Cow(candidate).anchoredPosition);if(d<distance){distance=d;nearest=candidate;}}
                if(nearest>=0){guiding=nearest;nextPath[nearest]=0;feedPaths[nearest].Clear();feedPaths[nearest].Add(game.Walker.Position);pathGoals[nearest]=game.Walker.Position;RefreshFeedStatus();}
            }
            for(int i=0;i<2;i++){
                var cow=Cow(i);if(cow==null)continue;Vector2 before=cow.anchoredPosition,next=before;
                if(guiding==i&&!parked[i])next=FollowFeed(i,now,Mathf.Clamp(deltaTime,0,.1f));
                else if(!parked[i])next=Wander(i,now,Mathf.Clamp(deltaTime,0,.1f));
                if(Vector2.Distance(before,next)>.001f){
                    cow.anchoredPosition=next;runningUntil[i]=now+runAnimationSeconds;cow.localScale=new Vector3(next.x>before.x?-1:1,1,1);
                    bool released=parked[i];if(released){parked[i]=false;if(!game.State.complete)game.Act("cow.return",i,null,false);}
                    if(!released)TryPark(i);
                }else if(guiding==i)TryPark(i);
                var image=cow.GetComponent<Image>();if(image==null)continue;var frames=i==0?game.art.whiteCowFrames:game.art.blackCowFrames;
                image.sprite=now<runningUntil[i]&&frames!=null&&frames.Length>0?frames[(int)(now*12)%frames.Length]:game.art.cows[i];
            }
        }
        private Vector2 Wander(int i,float now,float dt)
        {
            Vector2 current=Cow(i).anchoredPosition;
            var origin=new Vector2(wanderOrigins[i].x,-wanderOrigins[i].y);
            Rect area=wanderArea.Contains(origin)?wanderArea:new Rect(origin.x-220,origin.y-220,440,440);
            if(now>=nextWander[i]||Vector2.Distance(current,wanderGoals[i])<12)
            {
                nextWander[i]=now+wanderInterval+Random.value*2;
                wanderGoals[i]=new Vector2(Mathf.Clamp(current.x+Random.Range(-135,135),area.xMin+bodyHalfSize.x,area.xMax-bodyHalfSize.x),-Mathf.Clamp(-current.y+Random.Range(-135,135),area.yMin+bodyHalfSize.y,area.yMax-bodyHalfSize.y));
            }
            return TraceCow(current,Vector2.MoveTowards(current,wanderGoals[i],wanderSpeed*dt),i);
        }
        private Vector2 FollowFeed(int i,float now,float dt)
        {
            Vector2 current=Cow(i).anchoredPosition,goal=game.Walker.Position,target=Target(i);
            if(!CrossingReady)return current;
            // Finish the short docking approach smoothly instead of snapping onto the target.
            if(game.State.values[i+3]==1&&Vector2.Distance(current,target)<=targetRadius+50&&Vector2.Distance(goal,target)<=targetRadius+feedStopDistance)
                return Vector2.MoveTowards(current,target,feedSpeed*dt);
            var path=feedPaths[i];
            if(path.Count==0||Vector2.Distance(pathGoals[i],goal)>10){path.Add(goal);pathGoals[i]=goal;}
            // Follow the leader's sampled footprints, not a new straight route through the bank.
            // No scenery or cow collision query is made while following.
            float remaining=0;Vector2 previous=current;
            foreach(var point in path){remaining+=Vector2.Distance(previous,point);previous=point;}
            float budget=Mathf.Min(feedSpeed*dt,Mathf.Max(0,remaining-feedStopDistance));
            while(path.Count>0&&budget>.001f){
                float distance=Vector2.Distance(current,path[0]);
                if(distance<.01f){current=path[0];path.RemoveAt(0);continue;}
                float step=Mathf.Min(distance,budget);current=Vector2.MoveTowards(current,path[0],step);budget-=step;
                if(step>=distance-.001f)path.RemoveAt(0);
            }
            return current;
        }
        private void TryPark(int i)
        {
            Vector2 target=Target(i);
            if(parked[i]||!CrossingReady||game.State.values[i==0?3:4]!=1||Vector2.Distance(Cow(i).anchoredPosition,target)>.01f||!CanCowStand(target)||TraceCow(Cow(i).anchoredPosition,target,i)!=target)return;
            var result=game.Act("cow.send",i,null,false);if(result.success){parked[i]=true;Cow(i).anchoredPosition=target;guiding=-1;}
        }
        private void OnDrawGizmosSelected()
        {
            var owner=GetComponentInParent<ReforgeGame>();if(owner==null||owner.navigation==null)return;Gizmos.color=Color.cyan;
            foreach(var cow in new[]{whiteCow,blackCow})if(cow!=null){Vector2 p=cow.anchoredPosition+bodyOffset;var m=Gizmos.matrix;Gizmos.matrix=owner.navigation.transform.localToWorldMatrix;Gizmos.DrawWireCube(p,bodyHalfSize*2);Gizmos.matrix=m;}
        }
    }
}
