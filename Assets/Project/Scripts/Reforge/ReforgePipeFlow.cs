using System.Collections.Generic;
using UnityEngine;

namespace DustBricks.Reforge
{
    /// <summary>Animates the existing editable ink path. No UI objects are created during play.</summary>
    [RequireComponent(typeof(ReforgeInkPath))]
    public sealed class ReforgePipeFlow:MonoBehaviour
    {
        [Min(.1f)] public float duration=1.1f;
        private ReforgeInkPath ink;
        private Vector2[] route;
        private float elapsed,totalLength;
        public bool IsAnimating { get; private set; }
        public Vector2 Endpoint=>route!=null&&route.Length>0?route[route.Length-1]:Vector2.zero;
        public void Begin(Vector2[] points,Color color)
        {
            ink=GetComponent<ReforgeInkPath>();route=points;elapsed=0;totalLength=0;for(int i=1;i<points.Length;i++)totalLength+=Vector2.Distance(points[i-1],points[i]);
            ink.color=color;IsAnimating=true;Draw(0);
        }
        public void Clear()
        {
            IsAnimating=false;route=null;if(ink==null)ink=GetComponent<ReforgeInkPath>();ink.points=new Vector2[0];ink.SetVerticesDirty();
        }
        private void Update(){if(!IsAnimating)return;elapsed+=Time.unscaledDeltaTime;float progress=Mathf.Clamp01(elapsed/duration);Draw(progress);if(progress>=1)IsAnimating=false;}
        private void OnDisable(){IsAnimating=false;}
        private void Draw(float progress)
        {
            if(route==null||route.Length==0)return;float remaining=totalLength*progress;var visible=new List<Vector2>{route[0]};
            for(int i=1;i<route.Length;i++){float length=Vector2.Distance(route[i-1],route[i]);if(remaining<length){visible.Add(Vector2.Lerp(route[i-1],route[i],length>0?remaining/length:0));break;}visible.Add(route[i]);remaining-=length;}
            ink.points=visible.ToArray();ink.SetVerticesDirty();
        }
        public static ReforgePipeFlow Bind(Transform content,string message,string status)
        {
            var rect=ReforgeUI.Rect(content,"试水流动轨迹",0,0,1100,650);ReforgeUI.Component<CanvasRenderer>(rect.gameObject);
            var ink=ReforgeUI.Component<ReforgeInkPath>(rect.gameObject);ink.width=12;ink.raycastTarget=false;
            var flow=ReforgeUI.Component<ReforgePipeFlow>(rect.gameObject);
            ReforgeUI.Text(content,"试验结果",message,1180,665,505,115,26,ReforgeUI.Ink);
            ReforgeUI.Text(content,"机关现状",status,35,650,1070,110,26,ReforgeUI.Ink);
            return flow;
        }
    }

    public static class ReforgePipeTrace
    {
        // Map the same visible N/E/S/W elbow ports used by the rules to a flow path.
        // UI coordinates here use up-positive Y, matching ReforgeInkPath.
        public static Vector2[] Build(int[] turns)
        {
            var path=new List<Vector2>{new Vector2(70,-440),new Vector2(212,-440)};
            if(turns[0]!=2&&turns[0]!=3)return path.ToArray();path.Add(new Vector2(300,-440));
            if(turns[0]==2){path.Add(new Vector2(300,-528));return path.ToArray();}
            path.Add(new Vector2(300,-263));if(turns[1]!=1&&turns[1]!=2)return path.ToArray();path.Add(new Vector2(300,-175));
            if(turns[1]==2){path.Add(new Vector2(60,-175));return path.ToArray();}
            path.Add(new Vector2(622,-175));if(turns[2]!=2&&turns[2]!=3)return path.ToArray();path.Add(new Vector2(710,-175));
            path.Add(turns[2]==2?new Vector2(710,-490):new Vector2(710,-35));return path.ToArray();
        }
    }

    public static class SmokeTrace
    {
        public const int Columns=5,Rows=3;
        public static Vector2 Center(int tile)=>new Vector2(240+tile%Columns*175,-(140+tile/Columns*195));
        public static Vector2 Inlet=>new Vector2(40,Center(10).y);
        public static Vector2 Chimney=>new Vector2(Center(4).x,-12);
        private static Vector2 Dir(int port)=>ReforgeWaterNetwork.Direction(port);
        private static float Reach(int port)=>port%2==0?97.5f:87.5f;
        public static Vector2[] Elbow(int tile,int entry,int exit)
        {
            Vector2 center=Center(tile),a=Dir(entry),b=Dir(exit);
            if((entry+2)%4==exit)return new[]{center+a*Reach(entry),center+b*Reach(exit)};
            float radius=ReforgeWaterGeometry.BendRadius;
            Vector2 origin=center+(a+b)*radius;
            float start=Mathf.Atan2(-b.y,-b.x)*Mathf.Rad2Deg;
            float end=Mathf.Atan2(-a.y,-a.x)*Mathf.Rad2Deg;
            float delta=Mathf.DeltaAngle(start,end);
            var points=new List<Vector2>{center+a*Reach(entry)};
            for(int i=0;i<=16;i++){
                float angle=(start+delta*i/16)*Mathf.Deg2Rad;
                points.Add(origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);
            }
            points.Add(center+b*Reach(exit));return points.ToArray();
        }
        private static int OtherPort(int tile,int rotation)=>(rotation+(tile==1||tile==5?2:1))%4;
        public static Vector2[] TilePath(int tile,int rotation)=>Elbow(tile,rotation,OtherPort(tile,rotation));
        public static bool TryBuild(int[] values,out Vector2[] path)=>TryBuild(values,out path,out _);
        public static bool TryBuild(int[] values,out Vector2[] path,out bool blocked)
        {
            blocked=false;
            var points=new List<Vector2>{Inlet,Center(10)+Dir(3)*Reach(3)};
            int tile=10,entry=3;var visited=new HashSet<int>();
            if(values==null||values.Length<ReforgeRules.SmokeBoardStart+ReforgeRules.SmokeBoardCount){path=points.ToArray();return false;}
            while(visited.Add(tile)){
                int first=values[ReforgeRules.SmokeBoardStart+tile],second=OtherPort(tile,first);
                if(first<0||first>3||(entry!=first&&entry!=second))break;
                if(tile==ReforgeRules.SmokeBlockedCell){blocked=true;break;}
                int exit=entry==first?second:first;
                points.AddRange(Elbow(tile,entry,exit));
                int row=tile/Columns+(exit==0?-1:exit==2?1:0);
                int col=tile%Columns+(exit==1?1:exit==3?-1:0);
                if(row<0||row>=Rows||col<0||col>=Columns){
                    if(tile==4&&exit==0){points.Add(Chimney);path=points.ToArray();return true;}
                    break;
                }
                tile=row*Columns+col;entry=(exit+2)%4;
            }
            path=points.ToArray();return false;
        }
        public static Vector2[] Build(int[] values){TryBuild(values,out var path);return path;}
    }
}
