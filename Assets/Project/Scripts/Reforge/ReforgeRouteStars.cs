using System;
using UnityEngine;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private static readonly string[] RoadNames={"枯柳水渠","分岔山口","林间水磨","沙地足迹","双烽渡口","驿站与客舍"};
        private static readonly string[][] RoadDetails={
            new[]{"左路旁是干沟，水声到这里便消失了。沟底留着绕回枯柳的旧脚印。","右路伴着流动水渠，远处有一座低矮石桥。"},
            new[]{"左路远景是一座圆山。","中路两座山峰在中央夹出明显的V形山口。","右路远处是一座单独废塔。"},
            new[]{"左路有规律的木轮敲击声，树隙里能看到水轮与水流。","右路有清脆金属铃声，灌木后露出羊群。"},
            new[]{"左路有一组新鲜马蹄印，右后蹄留着一处缺口。","中路是两条车辙，印痕一直延伸到卸货空地。","右路是成对分趾鹿蹄，树皮箭痕指向支路石壁。"},
            new[]{"左路在河流西岸，却从两座烽燧外侧绕过。","中路沿河岸继续向北，没有过桥，也未进入两座烽燧之间。","右路过短石桥，抵达西岸并进入两烽之间。"},
            new[]{"左路尽头门牌是一枚柳叶围住三点，门前有换马设施。","右路客舍的门牌是四瓣花，几辆商队货车停在门旁。"}
        };
        private void ChooseRoad(int branch)
        {
            if(!U.Baking&&roadJourney!=null){roadJourney.Choose(branch);return;}ResolveRoadChoice(branch);
        }
        public void ResolveRoadChoice(int branch)
        {
            Act("road.choose",branch,null,false);
            Close();
        }
        public void RevisitRoadSecret()
        {
            if(chapter!=3||roadJourney==null||State.node<4||roadJourney.Ended||roadJourney.travelling)return;
            Close();var result=Act("road.revisit",0,null,false);
            if(result.success)roadJourney.Show(State.node);
        }
        private void RoadClue()
        {
            if(State.node>=6){U.Text(content,"抵达说明","柳泉门牌与信件外封相同，信件终于送达。",50,70,1550,150,36);U.Button(content,"RoadDone","查看恢复的驿使图",100,400,900,85,()=>Open("restore"),true);return;}
            int node=State.node,count=ReforgeRules.RoadCounts[node];
            for(int i=0;i<count;i++){
                int branch=i;float x=i*(count==2?560:370);
                U.Panel(content,"道路观察卡"+i,x,0,count==2?530:350,460,new Color(.94f,.84f,.66f));
                DrawRoadGlyph(content,node,i,x+55,70);
                U.Text(content,"路线细节"+i,RoadDetails[node][Mathf.Min(i,RoadDetails[node].Length-1)],x+20,300,count==2?490:310,150,25);
                U.Button(content,"InspectRoad"+i,"调查这条路",x,485,count==2?530:350,70,()=>{if(node==3)Observe(1);else if(node==5)Observe(4);else{Act("inspect",node==4?2:0,null,false);Toast(RoadDetails[node][Mathf.Min(branch,RoadDetails[node].Length-1)]);if(node==2)Sound(branch==1);}},false,26);
                U.Button(content,"ChooseRoad"+i,count==2?(i==0?"带路走左侧":"带路走右侧"):new[]{"带路走左侧","带路走中间","带路走右侧"}[i],x,575,count==2?530:350,70,()=>ChooseRoad(branch),true,26);
            }
            Aside(node==4?"两条条件要同时成立。西岸和两烽之间，可以在残图里一同核对。":node==3?"驿使交给你的蹄铁简图留着缺口。鹿蹄支路也可探索，走完能返回主路。":"地图描绘地标与地点关系。比较实际线索，再决定向哪条路走。", "并排查看残图",()=>Open("roadmap"));
            if(State.values[1]==1)U.Text(content,"回环记忆","已走过的支路有了新记录，可据此排除。",1180,490,505,130,28,U.Rust);
        }
        private void RoadMap()
        {
            U.Panel(content,"残图纸",10,0,1110,640,new Color(.93f,.83f,.64f));
            U.Arrow(content,new Vector2(1030,130),new Vector2(1030,40),U.Ink,5);U.Text(content,"地图北","北",1000,135,80,50,28);
            string[] landmarks={"枯柳","石桥","V形双峰","水磨","沙地","双烽渡口","柳泉驿"};
            for(int i=0;i<landmarks.Length;i++){
                float x=90+(i%4)*260,y=160+(i/4)*320;
                U.Ring(content,new Vector2(x+60,y),28,U.Rust,5);U.Text(content,"地标"+i,landmarks[i],x-20,y+50,210,60,30,U.Ink,true,TextAnchor.MiddleCenter);
                if(i<landmarks.Length-1){float nextX=90+((i+1)%4)*260,nextY=160+((i+1)/4)*320;U.Arrow(content,new Vector2(x+90,y),new Vector2(nextX+30,nextY),U.LineColor,4);}
            }
            Aside("残图记着地点之间的关系。\n\n首段沿水渠至石桥。桥后辨V形双峰，之后经过水磨。\n\n后半段提示柳泉驿在西岸、两烽之间。信件封识帮助确认最终目的地。", "记录图上地标",()=>Act("inspect",State.node>=2?2:0,null,false));
            U.Button(content,"MapHorse","对照蹄铁简图",1180,480,505,65,()=>Observe(1));U.Button(content,"MapLetter","查看柳泉封识",1180,565,505,65,()=>Observe(4));
        }
        private void DrawRoadGlyph(Transform parent,int node,int branch,float x,float y)
        {
            Color ink=U.Ink;
            if(node==0){
                U.Line(parent,new Vector2(x,y+120),new Vector2(x+130,y+15),ink,7);U.Line(parent,new Vector2(x+20,y+130),new Vector2(x+150,y+25),branch==1?new Color(.30f,.46f,.48f):U.LineColor,8);
                if(branch==1){U.Line(parent,new Vector2(x+75,y+80),new Vector2(x+145,y+110),ink,8);}
            }else if(node==1){
                if(branch==1){U.Line(parent,new Vector2(x,y+150),new Vector2(x+45,y+20),ink,5);U.Line(parent,new Vector2(x+45,y+20),new Vector2(x+90,y+95),ink,5);U.Line(parent,new Vector2(x+90,y+95),new Vector2(x+145,y+5),ink,5);U.Line(parent,new Vector2(x+145,y+5),new Vector2(x+200,y+150),ink,5);}
                else if(branch==0){U.Ring(parent,new Vector2(x+95,y+100),70,ink,5);}else{U.Outline(parent,x+60,y+30,85,130,ink,5);U.Line(parent,new Vector2(x+45,y+30),new Vector2(x+160,y+30),ink,8);}
            }else if(node==2){
                if(branch==0){U.Ring(parent,new Vector2(x+90,y+85),68,ink,6);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;U.Line(parent,new Vector2(x+90,y+85),new Vector2(x+90+Mathf.Cos(a)*65,y+85+Mathf.Sin(a)*65),ink,4);}}
                else{U.Ring(parent,new Vector2(x+95,y+70),42,ink,6);U.Line(parent,new Vector2(x+55,y+85),new Vector2(x+135,y+85),ink,7);U.Line(parent,new Vector2(x+95,y+85),new Vector2(x+95,y+125),ink,5);}
            }else if(node==3){
                if(branch==1){U.Line(parent,new Vector2(x+30,y+150),new Vector2(x+80,y),ink,6);U.Line(parent,new Vector2(x+90,y+150),new Vector2(x+140,y),ink,6);}
                else for(int i=0;i<4;i++){float px=x+35+(i%2)*85,py=y+20+(i/2)*80;
                    if(branch==0){U.Ring(parent,new Vector2(px,py+20),23,ink,6);if(i==3)U.Panel(parent,"蹄缺口",px+10,py+28,20,20,U.Paper);}
                    else{U.Line(parent,new Vector2(px-10,py),new Vector2(px-5,py+36),ink,8);U.Line(parent,new Vector2(px+10,py),new Vector2(px+5,py+36),ink,8);}
                }
            }else if(node==4){
                U.Line(parent,new Vector2(x+100,y),new Vector2(x+100,y+150),new Color(.30f,.46f,.48f),13);
                U.Outline(parent,x+10,y+12,28,38,ink,4);U.Outline(parent,x+10,y+110,28,38,ink,4);
                float px=x+55,py=branch==2?y+80:y+160;U.Ring(parent,new Vector2(px,py),15,U.Rust,6);
                U.Text(parent,"岸向"+branch,"西       东",x,y+190,220,35,22,U.Muted);
            }else{
                U.Outline(parent,x+5,y+65,180,110,ink,5);U.Line(parent,new Vector2(x-5,y+65),new Vector2(x+95,y+15),ink,5);U.Line(parent,new Vector2(x+95,y+15),new Vector2(x+200,y+65),ink,5);
                if(branch==0){U.Ring(parent,new Vector2(x+95,y+105),32,U.Rust,5);for(int i=0;i<3;i++)U.Ring(parent,new Vector2(x+80+i*15,y+110),3,ink,4);}
                else{for(int i=0;i<4;i++){float a=i*Mathf.PI/2;U.Ring(parent,new Vector2(x+95+Mathf.Cos(a)*20,y+110+Mathf.Sin(a)*20),15,ink,4);}}
            }
        }

        private void GodPuzzle()
        {
            Vector2 c=new Vector2(545,280);U.Ring(content,c,200,U.Ink,7);U.Ring(content,c,100,U.LineColor,4);
            string[] dirs={"北","东","南","西"};
            for(int i=0;i<4;i++){int direction=(i+State.values[0])%4;Vector2[] labels={new Vector2(505,-8),new Vector2(880,253),new Vector2(505,530),new Vector2(130,253)};Vector2 p=labels[direction];U.Text(content,"方位"+i,dirs[i],p.x,p.y,80,55,34,U.Rust,true,TextAnchor.MiddleCenter);}
            U.Line(content,new Vector2(940,315),new Vector2(1080,315),U.Rust,7);U.Text(content,"固定北梁","北\n固定石梁",990,205,125,100,29,U.Rust,true,TextAnchor.MiddleCenter);
            Vector2[] slots={new Vector2(545,100),new Vector2(790,280),new Vector2(545,455),new Vector2(300,280)};
            for(int slot=0;slot<4;slot++){
                int position=slot;Vector2 p=slots[slot];int animal=State.values[slot+1];
                U.Button(content,"GodSlot"+slot,"",p.x-100,p.y-70,200,140,()=>{if(selected<0){Toast("先选择一块画像。");return;}Act("god.place",position*4+selected);});
                if(animal>=0&&animal<4){var image=U.Art(content,"神兽"+slot,art.gods[animal],p.x-90,p.y-63,180,126);int baseDirection=animal<2?3:1;image.rectTransform.pivot=new Vector2(.5f,.5f);image.rectTransform.anchoredPosition=new Vector2(p.x,-p.y);image.rectTransform.localEulerAngles=new Vector3(0,0,(baseDirection-State.values[animal+5])*90);}
            }
            U.Text(content,"选择画像","选择画像，再放到盘上。画像旋转以外框尖首端为准。",1150,0,570,80,26);
            for(int i=0;i<4;i++){
                int animal=i;U.Button(content,"PickGod"+i,ReforgeRules.Gods[i],1170,95+i*85,230,65,()=>{selected=animal;RenderOverlay();},selected==i);
                U.Button(content,"TurnGod"+i,"转向 "+new[]{"↑","→","↓","←"}[Mathf.Clamp(State.values[i+5],0,3)],1420,95+i*85,245,65,()=>Act("god.turn",animal));
            }
            U.Button(content,"NorthRotate","转动方位外圈",40,590,345,65,()=>Act("north.rotate"));U.Button(content,"NorthCheck","校准北向",405,590,345,65,()=>Act("north.check"),true);
            U.Button(content,"GodCheck","验算完整星轨",1170,475,495,75,()=>Act("god.check"),true);
            U.Button(content,"GodClue","查看四方残碑",1170,570,495,65,()=>Observe(1));
        }
        private void StarPuzzle()
        {
            RenderHerTreesPiecePuzzle();
        }
        private Vector2[] StarNodes(int animal)
        {
            if(animal==0)return new[]{new Vector2(120,445),new Vector2(685,260),new Vector2(390,390),new Vector2(990,260)};
            if(animal==1)return new[]{new Vector2(170,200),new Vector2(720,410),new Vector2(350,270),new Vector2(720,535),new Vector2(550,330)};
            if(animal==2)return new[]{new Vector2(985,210),new Vector2(800,490),new Vector2(420,420),new Vector2(730,310),new Vector2(430,185),new Vector2(130,420)};
            return new[]{new Vector2(150,490),new Vector2(900,180),new Vector2(320,410),new Vector2(675,315),new Vector2(790,500),new Vector2(505,390),new Vector2(900,350)};
        }
    }
}
