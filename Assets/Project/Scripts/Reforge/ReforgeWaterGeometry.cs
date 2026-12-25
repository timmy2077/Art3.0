using System.Collections.Generic;
using UnityEngine;

namespace DustBricks.Reforge
{
    // Shared centre lines keep the dry channel and animated water on the same bends.
    public static class ReforgeWaterGeometry
    {
        public const float BendRadius=38;
        private const int ArcSteps=16;
        private static Vector2 Center(int tile){var p=ReforgeWaterNetwork.Center(tile);return new Vector2(p.x,-p.y);}
        private static int[] Ports(ReforgeState state,int tile)
        {
            int mask=ReforgeWaterNetwork.Ports(state,tile);var ports=new List<int>();
            for(int d=0;d<4;d++)if((mask&(1<<d))!=0)ports.Add(d);return ports.ToArray();
        }
        private static Vector2[] Arc(int tile,int first,int second)
        {
            var a=ReforgeWaterNetwork.Direction(first);var b=ReforgeWaterNetwork.Direction(second);
            var origin=Center(tile)+(a+b)*BendRadius;var normal=-b;
            float start=Mathf.Atan2(normal.y,normal.x)*Mathf.Rad2Deg;
            float end=Mathf.Atan2(-a.y,-a.x)*Mathf.Rad2Deg,delta=Mathf.DeltaAngle(start,end);
            var points=new Vector2[ArcSteps+1];
            for(int i=0;i<=ArcSteps;i++){float angle=(start+delta*i/ArcSteps)*Mathf.Deg2Rad;points[i]=origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*BendRadius;}
            return points;
        }
        public static Vector2[] TilePath(ReforgeState state,int tile,int slot)
        {
            var ports=Ports(state,tile);int current=0;
            for(int a=0;a<ports.Length;a++)for(int b=a+1;b<ports.Length;b++){
                if(current++!=slot)continue;
                int first=ports[a],second=ports[b];var center=Center(tile);
                Vector2 from=center+ReforgeWaterNetwork.Direction(first)*(first%2==0?97.5f:87.5f);
                Vector2 to=center+ReforgeWaterNetwork.Direction(second)*(second%2==0?97.5f:87.5f);
                if((first+2)%4==second)return new[]{from,to};
                var points=new List<Vector2>{from};points.AddRange(Arc(tile,first,second));points.Add(to);return points.ToArray();
            }
            return new Vector2[0];
        }
        private static Vector2[] Arm(ReforgeState state,int tile,int direction,int entry=-1,bool outgoing=false)
        {
            var ports=Ports(state,tile);
            if(ports.Length==3){
                var center=Center(tile);var branchPoint=center+ReforgeWaterNetwork.Direction(direction)*BendRadius;
                if(outgoing&&entry>=0&&entry!=direction){
                    if((entry+2)%4==direction)return new[]{center+ReforgeWaterNetwork.Direction(entry)*BendRadius,branchPoint};
                    return Arc(tile,entry,direction);
                }
                return new[]{branchPoint};
            }
            if(ports.Length!=2||(ports[0]+2)%4==ports[1])return new[]{Center(tile)};
            var arc=Arc(tile,ports[0],ports[1]);var arm=new List<Vector2>();
            if(direction==ports[0])for(int i=ArcSteps/2;i>=0;i--)arm.Add(arc[i]);
            else for(int i=ArcSteps/2;i<=ArcSteps;i++)arm.Add(arc[i]);
            return arm.ToArray();
        }
        public static int TileAt(Vector2 point)
        {
            for(int tile=0;tile<12;tile++)if((Center(tile)-point).sqrMagnitude<.01f)return tile;return -1;
        }
        public static Vector2[] JunctionPath(ReforgeState state,int tile,int slot)
        {
            var ports=Ports(state,tile);int current=0;var center=Center(tile);
            for(int a=0;a<ports.Length;a++)for(int b=a+1;b<ports.Length;b++)if(current++==slot){
                if((ports[a]+2)%4==ports[b])return new[]{center+ReforgeWaterNetwork.Direction(ports[a])*BendRadius,center+ReforgeWaterNetwork.Direction(ports[b])*BendRadius};
                return Arc(tile,ports[a],ports[b]);
            }
            return new Vector2[0];
        }
        public static Vector2[] StrokePath(ReforgeState state,ReforgeWaterReport report,ReforgeWaterStroke stroke)
        {
            if(state==null)return new[]{stroke.from,stroke.to};
            Vector2 d=stroke.to-stroke.from;
            int direction=Mathf.Abs(d.x)>Mathf.Abs(d.y)?(d.x>0?1:3):(d.y>0?0:2);
            int from=TileAt(stroke.from),to=TileAt(stroke.to);var path=new List<Vector2>();
            if(from>=0){
                int entry=-1,depth=int.MaxValue;
                foreach(var candidate in report.strokes)if(TileAt(candidate.to)==from&&candidate.depth<depth){
                    Vector2 incoming=candidate.from-candidate.to;entry=Mathf.Abs(incoming.x)>Mathf.Abs(incoming.y)?(incoming.x>0?1:3):(incoming.y>0?0:2);depth=candidate.depth;
                }
                path.AddRange(Arm(state,from,direction,entry,true));
            }else path.Add(stroke.from);
            if(to>=0){var tail=Arm(state,to,(direction+2)%4);for(int i=tail.Length-1;i>=0;i--)path.Add(tail[i]);}
            else path.Add(stroke.to);
            return path.ToArray();
        }
        public static Vector2[] Reveal(Vector2[] path,float progress)
        {
            if(progress<=0||path.Length<2)return new Vector2[0];
            if(progress>=1)return path;
            float length=0;for(int i=1;i<path.Length;i++)length+=Vector2.Distance(path[i-1],path[i]);
            float remaining=length*progress;var points=new List<Vector2>{path[0]};
            for(int i=1;i<path.Length;i++){
                float segment=Vector2.Distance(path[i-1],path[i]);if(segment<.001f)continue;
                if(remaining>=segment){points.Add(path[i]);remaining-=segment;}
                else{points.Add(Vector2.Lerp(path[i-1],path[i],remaining/segment));break;}
            }
            return points.ToArray();
        }
    }
}
