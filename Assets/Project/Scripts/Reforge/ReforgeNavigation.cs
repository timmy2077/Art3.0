using System.Collections.Generic;
using UnityEngine;
namespace DustBricks.Reforge
{
    public sealed class ReforgeNavigation:MonoBehaviour
    {
        public Vector2 mapSize=new Vector2(1920,1080);
        public float agentRadius=16,gridSize=55;
        public ReforgeWalkRegion[] regions;
        public int PathSearchCount { get; private set; }
        public int LastSearchExpanded { get; private set; }
        private readonly Dictionary<ReforgeWalkRegion,Shape> cache=new Dictionary<ReforgeWalkRegion,Shape>();
        private readonly List<Shape> allowed=new List<Shape>(),obstacles=new List<Shape>();
        private Vector2 Radius=>new Vector2(agentRadius,agentRadius);
        public void RefreshRegions(){regions=GetComponentsInChildren<ReforgeWalkRegion>(true);cache.Clear();}
        private void Prepare()
        {
            allowed.Clear();obstacles.Clear();if(regions==null)RefreshRegions();
            foreach(var region in regions){
                if(region==null||!region.enabled||!region.gameObject.activeInHierarchy||region.polygon==null||region.polygon.Length<3)continue;
                Shape shape;if(!cache.TryGetValue(region,out shape)){shape=new Shape();cache.Add(region,shape);}shape.Refresh(region);
                (region.blocked?obstacles:allowed).Add(shape);
            }
        }
        public bool CanStand(Vector2 point)=>CanStand(point,Radius);
        public bool CanStand(Vector2 point,Vector2 half){Prepare();return Stand(point,half);}
        private bool Stand(Vector2 p,Vector2 half)
        {
            if(p.x<half.x||p.x>mapSize.x-half.x||p.y>-half.y||p.y<-mapSize.y+half.y)return false;
            foreach(var shape in obstacles)if(shape.Intersects(p,half))return false;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                Vector2 q=p+new Vector2(x*half.x,y*half.y);bool found=false;foreach(var shape in allowed)if(shape.Contains(q)){found=true;break;}if(!found)return false;
            }
            return true;
        }
        public Vector2 Step(Vector2 from,Vector2 to)=>Step(from,to,Radius);
        public Vector2 Step(Vector2 from,Vector2 to,Vector2 half)
        {
            Prepare();int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)/8));Vector2 result=from;
            for(int i=1;i<=count;i++){Vector2 q=Vector2.Lerp(from,to,i/(float)count);if(!Stand(q,half))break;result=q;}return result;
        }
        public Vector2 Closest(Vector2 point)=>Closest(point,Radius);
        public Vector2 Closest(Vector2 point,Vector2 half){Prepare();return Nearest(point,half);}
        private Vector2 Nearest(Vector2 p,Vector2 half)
        {
            if(Stand(p,half))return p;
            for(float radius=gridSize;radius<mapSize.magnitude;radius+=gridSize)for(int i=0;i<24;i++){float a=i*Mathf.PI/12;Vector2 q=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;if(Stand(q,half))return q;}return p;
        }
        public bool LineClear(Vector2 from,Vector2 to)=>LineClear(from,to,Radius);
        public bool LineClear(Vector2 from,Vector2 to,Vector2 half){Prepare();return Clear(from,to,half);}
        private bool Clear(Vector2 from,Vector2 to,Vector2 half)
        {int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)/8));for(int i=0;i<=count;i++)if(!Stand(Vector2.Lerp(from,to,i/(float)count),half))return false;return true;}
        public bool PathClear(Vector2 start,IList<Vector2> path)
        {Prepare();return ClearPath(start,path,Radius);}
        private bool ClearPath(Vector2 start,IList<Vector2> path,Vector2 half)
        {foreach(var point in path){if(!Clear(start,point,half))return false;start=point;}return true;}
        // Route buttons use the authored road centreline; A* is needed only to rejoin it from an unusual position.
        public bool TryRoadPath(Vector2 start,IList<Vector2> centerLine,Vector2 exit,out List<Vector2> path)
        {
            Prepare();path=new List<Vector2>();Vector2 half=Radius;if(!Stand(start,half)||!Stand(exit,half))return false;
            if(centerLine!=null&&centerLine.Count>1){
                int segment=-1;Vector2 join=start;float closest=float.MaxValue;
                for(int i=0;i<centerLine.Count-1;i++){
                    Vector2 a=centerLine[i],d=centerLine[i+1]-a;float t=d.sqrMagnitude>.001f?Mathf.Clamp01(Vector2.Dot(start-a,d)/d.sqrMagnitude):0;Vector2 p=a+d*t;float distance=(p-start).sqrMagnitude;
                    if(distance<=closest&&Clear(start,p,half)){closest=distance;segment=i;join=p;}
                }
                if(segment>=0){
                    if((start-join).sqrMagnitude>1)path.Add(join);for(int i=segment+1;i<centerLine.Count;i++)if(path.Count==0||(path[path.Count-1]-centerLine[i]).sqrMagnitude>1)path.Add(centerLine[i]);
                    if(path.Count==0||(path[path.Count-1]-exit).sqrMagnitude>1)path.Add(exit);
                    if(ClearPath(start,path,half))return true;
                }
            }
            path=FindPath(start,exit,half);return path.Count>0&&Vector2.Distance(path[path.Count-1],exit)<1;
        }
        public List<Vector2> FindPath(Vector2 start,Vector2 target)=>FindPath(start,target,Radius);
        public List<Vector2> FindPath(Vector2 start,Vector2 target,Vector2 half)=>FindPath(start,target,half,null);
        public List<Vector2> FindPath(Vector2 start,Vector2 target,Vector2 half,Rect? temporaryObstacle)
        {
            Prepare();PathSearchCount++;LastSearchExpanded=0;
            System.Func<Vector2,bool> stand=p=>Stand(p,half)&&(!temporaryObstacle.HasValue||!temporaryObstacle.Value.Overlaps(new Rect(p-half,half*2)));
            System.Func<Vector2,Vector2,bool> clear=(a,b)=>{
                int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/8));for(int i=0;i<=count;i++)if(!stand(Vector2.Lerp(a,b,i/(float)count)))return false;return true;
            };
            target=Nearest(target,half);
            if(!stand(target)&&temporaryObstacle.HasValue){
                bool found=false;Vector2 origin=target;
                for(float radius=gridSize;radius<mapSize.magnitude&&!found;radius+=gridSize)for(int i=0;i<24;i++){
                    float angle=i*Mathf.PI/12;Vector2 p=origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                    if(stand(p)){target=p;found=true;break;}
                }
                if(!found)return new List<Vector2>();
            }
            if(clear(start,target))return new List<Vector2>{target};
            int w=Mathf.CeilToInt(mapSize.x/gridSize)+1,h=Mathf.CeilToInt(mapSize.y/gridSize)+1;
            System.Func<Vector2,int> index=p=>Mathf.Clamp(Mathf.RoundToInt(-p.y/gridSize),0,h-1)*w+Mathf.Clamp(Mathf.RoundToInt(p.x/gridSize),0,w-1);
            System.Func<int,Vector2> point=i=>new Vector2(i%w*gridSize,-(i/w)*gridSize);int first=index(start),last=index(target);
            var open=new List<int>{first};var previous=new Dictionary<int,int>();var scores=new Dictionary<int,float>{{first,0}};var closed=new HashSet<int>();
            while(open.Count>0&&closed.Count<15000){
                int best=0;float cost=float.MaxValue;for(int i=0;i<open.Count;i++){float f=scores[open[i]]+Vector2.Distance(point(open[i]),target);if(f<cost){cost=f;best=i;}}
                int current=open[best];open.RemoveAt(best);LastSearchExpanded++;
                if((current==last||Vector2.Distance(point(current),target)<gridSize*1.4f)&&clear(current==first?start:point(current),target)){
                    var result=new List<Vector2>{target};while(current!=first){result.Add(point(current));current=previous[current];}result.Reverse();return result;
                }
                closed.Add(current);
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
                    if(dx==0&&dy==0)continue;int x=current%w+dx,y=current/w+dy;if(x<0||x>=w||y<0||y>=h)continue;int next=y*w+x;
                    if(closed.Contains(next)||!stand(point(next))||!clear(current==first?start:point(current),point(next)))continue;
                    float score=scores[current]+Vector2.Distance(point(current),point(next)),old;if(!scores.TryGetValue(next,out old)||score<old){scores[next]=score;previous[next]=current;if(!open.Contains(next))open.Add(next);}
                }
            }
            return new List<Vector2>();
        }
        private sealed class Shape
        {
            private Vector2[] vertices;
            private Matrix4x4 matrix;
            private int fingerprint;
            private Rect bounds;
            public void Refresh(ReforgeWalkRegion region)
            {
                var points=region.polygon;var current=region.MapTransform;int hash=17;unchecked{foreach(var p in points)hash=hash*31+p.GetHashCode();}
                if(vertices!=null&&vertices.Length==points.Length&&matrix==current&&fingerprint==hash)return;
                matrix=current;fingerprint=hash;if(vertices==null||vertices.Length!=points.Length)vertices=new Vector2[points.Length];
                Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
                for(int i=0;i<points.Length;i++){Vector3 p=matrix.MultiplyPoint3x4(new Vector3(points[i].x,-points[i].y,0));vertices[i]=p;min=Vector2.Min(min,p);max=Vector2.Max(max,p);}bounds=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            }
            public bool Contains(Vector2 p)
            {
                if(p.x<bounds.xMin||p.x>bounds.xMax||p.y<bounds.yMin||p.y>bounds.yMax)return false;bool inside=false;
                for(int i=0,j=vertices.Length-1;i<vertices.Length;j=i++){Vector2 a=vertices[i],b=vertices[j];if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;
            }
            public bool Intersects(Vector2 center,Vector2 half)
            {
                var box=new Rect(center-half,half*2);if(box.xMax<bounds.xMin||box.xMin>bounds.xMax||box.yMax<bounds.yMin||box.yMin>bounds.yMax)return false;if(Contains(center))return true;
                for(int i=0;i<vertices.Length;i++){
                    Vector2 a=vertices[i],b=vertices[(i+1)%vertices.Length];if(box.Contains(a))return true;float low=0,high=1;Vector2 d=b-a;
                    if(Clip(-d.x,a.x-box.xMin,ref low,ref high)&&Clip(d.x,box.xMax-a.x,ref low,ref high)&&Clip(-d.y,a.y-box.yMin,ref low,ref high)&&Clip(d.y,box.yMax-a.y,ref low,ref high))return true;
                }
                return false;
            }
            private static bool Clip(float p,float q,ref float low,ref float high)
            {if(Mathf.Abs(p)<.0001f)return q>=0;float t=q/p;if(p<0){if(t>high)return false;low=Mathf.Max(low,t);}else{if(t<low)return false;high=Mathf.Min(high,t);}return true;}
        }
    }
}
