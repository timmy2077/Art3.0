using System.Collections.Generic;
using UnityEngine;

namespace DustBricks.Reforge
{
    public sealed class ReforgeWaterStroke
    {
        public Vector2 from,to;
        public int depth;
        public bool bad;
    }
    public sealed class ReforgeWaterReport
    {
        public bool wheel,drain,mulberry,waste,cattle,loop;
        public int leaks,closedGates;
        public readonly List<ReforgeWaterStroke> strokes=new List<ReforgeWaterStroke>();
        public int Outlets=>(wheel?1:0)|(drain?2:0)|(mulberry?4:0)|(waste?8:0)|(cattle?16:0);
        public bool Clean=>leaks==0&&!waste&&!cattle;
    }
    public static class ReforgeWaterNetwork
    {
        public const int Count=12,Start=24,GateStart=40,Schema=42,Revision=3;
        // Clockwise N/E/S/W bit masks. Four anchored old channels provide stable clues.
        private static readonly int[] shapes={3,5,3,3,3,7,7,5,3,3,7,5};
        private static readonly int[] initial={0,1,0,1,0,3,0,1,1,2,1,1};
        public static bool Fixed(int tile)=>tile==0||tile==1||tile==7||tile==11;
        public static string Name(int tile)=>new[]{"甲","乙","丙"}[tile/4]+new[]{"一","二","三","四"}[tile%4];
        public static Vector2 Center(int tile)=>new Vector2(240+(tile%4)*175,140+(tile/4)*195);
        public static Vector2 Direction(int direction)=>new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left}[direction];
        public static void Ensure(ReforgeState state)
        {
            if(state.chapter!=1||state.values[Schema]==Revision)return;
            for(int i=0;i<Count;i++)state.values[Start+i]=initial[i];state.values[GateStart]=state.values[GateStart+1]=1;state.values[Schema]=Revision;state.values[43]=state.values[44]=0;
            // Old puzzle/cow/collection progress stays intact; only the new board is initialized.
        }
        public static int Ports(ReforgeState state,int tile)
        {
            int rotation=Fixed(tile)?initial[tile]:state.values[Start+tile];int bits=shapes[tile];return ((bits<<rotation)|(bits>>(4-rotation)))&15;
        }
        public static int Gate(int tile,int direction)
        {
            if((tile==5&&direction==2)||(tile==9&&direction==0))return 0;
            if((tile==6&&direction==2)||(tile==10&&direction==0))return 1;return -1;
        }
        public static ReforgeWaterReport Evaluate(ReforgeState state)
        {
            Ensure(state);var result=new ReforgeWaterReport();var queue=new Queue<int>();var depth=new int[Count];var visited=new bool[Count];var edges=new HashSet<int>();
            Vector2 source=Center(8);source.y=-source.y;Vector2 inlet=new Vector2(40,source.y);
            bool accepts=(Ports(state,8)&8)!=0;result.strokes.Add(new ReforgeWaterStroke{from=inlet,to=accepts?source:source+Vector2.left*78,depth=0,bad=!accepts});
            if(!accepts){result.leaks=1;return result;}visited[8]=true;queue.Enqueue(8);depth[8]=1;
            while(queue.Count>0){
                int tile=queue.Dequeue();int ports=Ports(state,tile);Vector2 center=Center(tile);center.y=-center.y;
                for(int dir=0;dir<4;dir++){
                    if((ports&(1<<dir))==0||(tile==8&&dir==3))continue;
                    Vector2 d=Direction(dir);int gate=Gate(tile,dir);
                    if(gate>=0&&state.values[GateStart+gate]==0){result.closedGates++;result.strokes.Add(new ReforgeWaterStroke{from=center,to=center+d*83.5f,depth=depth[tile]});continue;}
                    int x=tile%4+(dir==1?1:dir==3?-1:0),y=tile/4+(dir==2?1:dir==0?-1:0);
                    if(x<0||x>=4||y<0||y>=3){
                        bool bad=false;float distance=150;
                        if(tile==7&&dir==1){result.wheel=true;distance=230;}
                        else if(tile==11&&dir==1){result.drain=true;distance=230;}
                        else if(tile==0&&dir==0){result.mulberry=true;distance=145;}
                        else if(tile==3&&dir==0){result.waste=true;bad=true;distance=145;}
                        else if(tile==10&&dir==2){result.cattle=true;bad=true;distance=150;}
                        else{result.leaks++;bad=true;}
                        result.strokes.Add(new ReforgeWaterStroke{from=center,to=center+d*distance,depth=depth[tile],bad=bad});continue;
                    }
                    int next=y*4+x;int edge=Mathf.Min(tile,next)*16+Mathf.Max(tile,next);if(!edges.Add(edge))continue;
                    bool connected=(Ports(state,next)&(1<<((dir+2)%4)))!=0;
                    Vector2 destination=Center(next);destination.y=-destination.y;
                    result.strokes.Add(new ReforgeWaterStroke{from=center,to=connected?destination:destination-d*78,depth=depth[tile],bad=!connected});
                    if(!connected){result.leaks++;continue;}
                    if(visited[next])result.loop=true;else{visited[next]=true;depth[next]=depth[tile]+1;queue.Enqueue(next);}
                }
            }
            return result;
        }
        public static ReforgeResult Act(ReforgeState state,string action,int value)
        {
            Ensure(state);
            if(action=="water.rotate"||action=="flow.rotate"){
                if(value<0||value>=Count)return new ReforgeResult(false,"画片位置无效。",false);
                if(Fixed(value))return new ReforgeResult(false,"带钉的古渠不能转动，它是接续残画的参照。",false);
                state.values[Start+value]=(state.values[Start+value]+1)%4;return new ReforgeResult(true,Name(value)+"画片已转动，再次试水查看各条支路。");
            }
            if(action=="water.gate"){
                if(value<0||value>1)return new ReforgeResult(false,"分水闸位置无效。",false);int index=GateStart+value;state.values[index]=1-state.values[index];return new ReforgeResult(true,(value==0?"西":"东")+"分水闸已"+(state.values[index]==1?"开启，水会进入下方旧渠。":"关闭，水在这道闸前停住。"));
            }
            var flow=Evaluate(state);
            if(action=="water.latch"){
                if(state.done[1])return new ReforgeResult(true,"卡扣已经锁住，木梁不会随水轮停下而回落。",false);
                if(!state.done[0]||!flow.wheel||flow.drain||flow.mulberry||flow.loop||!flow.Clean)return new ReforgeResult(false,"先让水流完整抵达水轮、拉起木梁，再锁住卡扣。",false);
                state.done[1]=true;return new ReforgeResult(true,"卡扣咔哒一声锁住木梁。现在可以停止供水，改道排干牛道。");
            }
            state.values[43]=flow.Outlets;state.values[44]=flow.Clean?0:1;
            if(flow.cattle){state.done[2]=false;return new ReforgeResult(false,"水流误入牛道，路面重新积水。调整丙三附近的支渠；其他机关和牛的位置保留。");}
            if(flow.waste)return new ReforgeResult(false,"水被引入上方废池，白白流走。废池不是泄水沟，检查上排画片的分流方向。");
            if(flow.loop)return new ReforgeResult(false,"水从下方旧渠绕回主渠，形成回流。两道分水闸不宜同时放开，先截断回流再试水。");
            if(flow.leaks>0)return new ReforgeResult(false,"水在 "+flow.leaks+" 处断口流失。试水已标出停住的位置；三岔渠的每条开口都要接好或用闸截住。");
            if(flow.wheel){
                if(flow.drain||flow.mulberry)return new ReforgeResult(false,"水同时流向别的出口，水轮得不到足流。先关掉多余支路，再带动木梁。");
                state.done[0]=true;state.done[2]=false;return new ReforgeResult(true,state.done[1]?"水轮重新转动，卡扣仍锁着木梁。要让牛通行，还需改道泄水。":"水轮转动，木梁已经升起。趁木梁抬起，手动锁住卡扣，再考虑如何退水。");
            }
            if(flow.drain){
                if(!state.done[1])return new ReforgeResult(false,"水已流向泄水沟，但木梁还没固定。先让水轮拉起木梁并锁住卡扣，再来排水。");
                state.done[2]=true;return new ReforgeResult(true,flow.mulberry?"水从泄水沟排走，牛道已经退水，木梁由卡扣固定。上方还有一条旧渠通向桑树，值得单独调查。":"水从泄水沟排走，牛道已经退水。木梁仍由卡扣固定，可以拿饲料引牛了。");
            }
            if(flow.mulberry){state.done[4]=true;return new ReforgeResult(true,"水单独流进桑树旧渠，枝叶恢复颜色，树后露出采桑图的一角。");}
            return new ReforgeResult(false,"水停在关闭的闸前，还没有抵达出口。观察分水闸和相邻画片，再试一次。");
        }
    }
}
