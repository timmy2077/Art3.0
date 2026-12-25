using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgeWalker : MonoBehaviour
    {
        public ReforgeKitchenMotor kitchenMotor;
        public RectTransform area;
        public Image picture;
        public Image companion;
        public ReforgeArtCatalog art;
        public ReforgeNavigation navigation;
        public ReforgeRoadJourney journey;
        public bool blocked;
        public Vector2 touch;
        public float speed=320;
        private readonly System.Collections.Generic.List<Vector2> trail=new System.Collections.Generic.List<Vector2>();
        private System.Collections.Generic.List<Vector2> path=new System.Collections.Generic.List<Vector2>();
        private Vector2 destination;
        private Action arrived;
        private bool walkingTo;
        private float facing=-1;
        public Vector2 Position => kitchenMotor!=null?kitchenMotor.MapPosition:((RectTransform)transform).anchoredPosition;
        public bool IsWalking=>kitchenMotor!=null?kitchenMotor.Walking:walkingTo;
        public bool RouteInputLocked { get; private set; }
        public void Teleport(Vector2 p){if(kitchenMotor!=null){kitchenMotor.Teleport(p);return;}ReleaseRoute(true);((RectTransform)transform).anchoredPosition=Clamp(p);trail.Clear();if(companion!=null){companion.rectTransform.anchoredPosition=Clamp(Position+Vector2.down*80);trail.Add(companion.rectTransform.anchoredPosition);trail.Add(Position);var pose=companion.GetComponent<ReforgeCourierIdle>();if(pose!=null)pose.ResetIdle();}}
        public void Go(Vector2 position,Action action){if(kitchenMotor!=null){kitchenMotor.Go(position,action);return;}if(blocked||navigation==null||RouteInputLocked)return;FollowPath(navigation.FindPath(Position,position),action);}
        public bool FollowPath(System.Collections.Generic.IList<Vector2> points,Action action,bool protect=false)
        {
            if(blocked||RouteInputLocked||points==null||points.Count==0)return false;path=new System.Collections.Generic.List<Vector2>(points);arrived=action;walkingTo=true;RouteInputLocked=protect;if(protect)touch=Vector2.zero;return true;
        }
        public void ReleaseRoute(bool cancel=false){if(kitchenMotor!=null){kitchenMotor.Stop();return;}RouteInputLocked=false;touch=Vector2.zero;if(cancel){path.Clear();walkingTo=false;arrived=null;}}
        private Vector2 Clamp(Vector2 p){return navigation!=null?navigation.Closest(p):new Vector2(Mathf.Clamp(p.x,50,area.rect.width-50),Mathf.Clamp(p.y,-area.rect.height+30,-155));}
        private void Update()
        {
            if(kitchenMotor!=null)return;
            if(area==null||picture==null||navigation==null)return;
            var r=(RectTransform)transform;Vector2 old=r.anchoredPosition;
            bool paused=blocked||DebugUnlockPanel.BlocksGameplayInput||ReforgeTestBench.IsOpen;
            Vector2 keys=paused||RouteInputLocked?Vector2.zero:new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            if(!paused&&!RouteInputLocked&&touch.sqrMagnitude>0)keys=touch;
            if(paused&&!RouteInputLocked){walkingTo=false;arrived=null;path.Clear();}
            if(keys.sqrMagnitude>.01f){walkingTo=false;arrived=null;path.Clear();Vector2 move=keys.normalized*speed*Time.unscaledDeltaTime;Vector2 next=navigation.Step(old,old+move);if(next==old){next=navigation.Step(old,old+new Vector2(move.x,0));next=navigation.Step(next,next+new Vector2(0,move.y));}if(journey!=null&&!journey.travelling&&!journey.CanManualAdvance(next))next=old;r.anchoredPosition=next;}
            else if(!paused&&walkingTo&&path.Count>0){Vector2 next=navigation.Step(old,Vector2.MoveTowards(old,path[0],speed*Time.unscaledDeltaTime));if(!RouteInputLocked&&journey!=null&&!journey.travelling&&!journey.CanManualAdvance(next)){walkingTo=false;arrived=null;path.Clear();next=old;}r.anchoredPosition=next;if(path.Count>0&&Vector2.Distance(r.anchoredPosition,path[0])<5){path.RemoveAt(0);if(path.Count==0){walkingTo=false;Action a=arrived;arrived=null;a?.Invoke();}}}
            bool moving=Vector2.Distance(old,r.anchoredPosition)>.1f;
            if(moving&&Mathf.Abs(r.anchoredPosition.x-old.x)>.01f)facing=r.anchoredPosition.x>old.x?-1:1;
            picture.rectTransform.localScale=new Vector3(facing,1,1);
            var frames=moving?art.run:art.idle;
            if(frames!=null&&frames.Length>0)picture.sprite=frames[(int)(Time.unscaledTime*(moving?11:5))%frames.Length];
            if(trail.Count==0||Vector2.Distance(trail[trail.Count-1],Position)>8)trail.Add(Position);while(trail.Count>800)trail.RemoveAt(0);
            if(!paused&&companion!=null&&companion.gameObject.activeSelf){float distance=0;Vector2 goal=Position;for(int i=trail.Count-1;i>0;i--){distance+=Vector2.Distance(trail[i],trail[i-1]);goal=trail[i-1];if(distance>=140)break;}Vector2 current=companion.rectTransform.anchoredPosition;companion.rectTransform.anchoredPosition=navigation.Step(current,Vector2.MoveTowards(current,goal,speed*Time.unscaledDeltaTime*1.1f));}
        }
        private void OnDisable(){touch=Vector2.zero;}
        private void OnApplicationPause(bool p){if(p)touch=Vector2.zero;}
    }
}

