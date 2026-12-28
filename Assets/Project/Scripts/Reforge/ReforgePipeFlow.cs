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
        public static Vector2[] Build(int[] values)
        {
            var points=new List<Vector2>{new Vector2(40,-530),new Vector2(157,-530)};
            int row=2,col=0;
            points.Add(new Vector2(240+col*175,-(140+row*195)));
            // The trace is intentionally diagnostic: before success it stops at the first uncorrected turn;
            // after success it shows the alternate route around the blocked cell to the chimney.
            if(!ReforgeRules.SmokeSolved(values)){points.Add(new Vector2(300,-530));return points.ToArray();}
            int[,] route={{2,0},{2,1},{2,2},{2,3},{2,4},{1,4},{0,4}};
            for(int i=1;i<route.GetLength(0);i++)points.Add(new Vector2(240+route[i,1]*175,-(140+route[i,0]*195)));
            points.Add(new Vector2(940,-35));return points.ToArray();
        }
    }
}
