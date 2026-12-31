using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using U=DustBricks.Reforge.ReforgeUI;
namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        // Called by the editor installer only. All created objects are saved into real prefabs.
        public void BakeEditable()
        {
            bool previousTest=TestMode;TestMode=true;U.Baking=true;U.Begin();U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;State=ReforgeRules.Create(chapter);
            BuildShell();if(home)BuildHome();else if(menu)BuildSelection();else{BuildChapter();BakeWorldGeometry();}
            string[] screens=home||menu?new[]{"pause","newgame","name","settings","collection","art"}:new[]{"pause","settings","collection","art","journal","hint","secret","restore","dialogue","evidence","water","cows","smoke","vase","rubbing","seats","vessels","banquet","drums","roadclue","roadmap","gods","stars","identity","timeline","memoryscene","memoryrestore"};
            string[] common={"pause","settings","collection","art","journal","hint","secret","restore","dialogue","evidence","map"};
            string[][] chapterScreens={new[]{"water","cows"},new[]{"smoke","vase","rubbing","seats","vessels","banquet","drums"},new[]{"roadclue","roadmap"},new[]{"gods","stars"},new[]{"identity","timeline","memoryscene","memoryrestore"}};
            if(!home&&!menu){var list=new System.Collections.Generic.List<string>(common);list.AddRange(chapterScreens[chapter-1]);screens=list.ToArray();}
            foreach(string name in screens){
                int count=name=="evidence"?ChapterContent.evidence.Length:name=="art"?10:name=="stars"?4:name=="memoryscene"?3:1;
                for(int d=0;d<count;d++){
                    for(int pass=0;pass<4;pass++){
                        State=ReforgeRules.Create(chapter);if(pass>0){for(int i=0;i<State.done.Length;i++)State.done[i]=true;for(int i=0;i<State.seen.Length;i++)State.seen[i]=true;for(int i=0;i<4;i++)State.values[i+1]=ReforgeRules.GodPositions[i];State.values[20]=pass==1?0:pass==2?2:3;State.egg=pass==3;State.complete=pass==3;State.node=pass==3?6:0;}
                        if(chapter==1&&pass>0){State.values[5]=pass==1||pass==3?1:0;State.values[6]=pass>=2?1:0;}
                        if(chapter==3&&pass>0){State.values[1]=1;if(pass==2)State.values[0]=1;}
                        if(name=="stars"&&pass==1){State.done[8]=State.done[9]=false;}
                        screen=name;detail=d;selected=pass==2?0:-1;trace.Clear();if(name=="stars"&&pass>0)trace.AddRange(ReforgeRules.StarLetterPaths[d]);U.CollectionPreviewLocked=name=="collection"&&pass%2==1;RenderOverlay();U.CollectionPreviewLocked=false;Close();
                    }
                    if(name=="roadclue")for(int node=0;node<7;node++){State=ReforgeRules.Create(chapter);State.node=node;screen=name;detail=d;RenderOverlay();Close();}
                    if(name=="memoryrestore")for(int stage=0;stage<4;stage++){State.done[0]=State.done[1]=true;State.values[20]=stage;screen=name;detail=d;RenderOverlay();Close();}
                }
            }
            State=ReforgeRules.Create(chapter);if(!home&&!menu){DrawWorldDetails();for(int i=0;i<State.done.Length;i++)State.done[i]=true;for(int i=0;i<4;i++)State.values[i+1]=ReforgeRules.GodPositions[i];DrawWorldDetails();if(chapter==3)for(int node=0;node<7;node++){State.node=node;DrawWorldDetails();}State=ReforgeRules.Create(chapter);DrawWorldDetails();if(roadJourney!=null)roadJourney.Show(0);}
            editablePrefab=true;U.Baking=false;TestMode=previousTest;
        }
        private RectTransform AuthorRoot(Transform parent,string name)
        {
            var root=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();root.SetParent(parent,false);root.anchorMin=root.anchorMax=new Vector2(0,1);root.pivot=new Vector2(0,1);root.anchoredPosition=Vector2.zero;root.sizeDelta=((RectTransform)parent).sizeDelta;return root;
        }
        private ReforgeWalkRegion Region(Transform parent,string name,Vector2[] polygon,bool blocked=false)
        {var root=AuthorRoot(parent,name);var region=root.gameObject.AddComponent<ReforgeWalkRegion>();region.polygon=polygon;region.blocked=blocked;return region;}
        private ReforgeWalkRegion RectangleRegion(Transform parent,string name,float x,float y,float w,float h,bool blocked=false)
        {return Region(parent,name,new[]{new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h)},blocked);}
        public void AuthorFarmGeometryOnly(){world=(RectTransform)navigation.transform;U.Baking=true;U.Begin();U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;try{BakeWorldGeometry();}finally{U.Baking=false;}}
        public void AuthorFarmDetailsOnly()
        {
            worldDetails=(RectTransform)navigation.transform.Find("场景状态与调查点");
            var saved=State;U.Baking=true;U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;
            try{State=ReforgeRules.Create(1);for(int pass=0;pass<2;pass++){U.Begin();DrawWorldDetails();for(int i=0;i<State.done.Length;i++)State.done[i]=true;}State=ReforgeRules.Create(1);U.Begin();DrawWorldDetails();}
            finally{State=saved;U.Baking=false;}
        }
        public void AuthorFarmMapOnly()
        {
            var saved=State;DesignRoot=GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");Walker=navigation.transform.Find("重绘主角").GetComponent<ReforgeWalker>();
            U.Baking=true;U.Begin();U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;
            try{State=ReforgeRules.Create(1);screen="map";detail=0;RenderOverlay();Close();}
            finally{State=saved;U.Baking=false;}
        }
        public void AuthorFarmCowPanelOnly()
        {
            var saved=State;DesignRoot=GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");Walker=navigation.transform.Find("重绘主角").GetComponent<ReforgeWalker>();U.Baking=true;U.Begin();U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;
            try{for(int pass=0;pass<2;pass++){State=ReforgeRules.Create(1);if(pass==1){State.done[2]=true;State.values[5]=State.values[6]=1;}screen="cows";detail=0;RenderOverlay();Close();}State=ReforgeRules.Create(1);screen="cows";detail=0;RenderOverlay();Close();}
            finally{State=saved;U.Baking=false;}
        }
        public void AuthorExpandedWaterOnly()
        {
            var saved=State;DesignRoot=GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");U.Baking=true;U.Begin();U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;
            try{State=ReforgeRules.Create(1);screen="water";detail=0;RenderOverlay();Close();}
            finally{State=saved;U.Baking=false;}
        }
        private void BakeWorldGeometry()
        {
            U.Begin();if(chapter==3){BakeRoadStages();return;}
            var geometry=AuthorRoot(world,"可编辑通行区域与障碍");
            if(chapter==1){
                RectangleRegion(geometry,"原棚屋牛群空地",80,690,650,760);
                Region(geometry,"玩家右岸与引牛道路",new[]{new Vector2(1140,590),new Vector2(1630,590),new Vector2(1800,700),new Vector2(2620,740),new Vector2(2620,1420),new Vector2(1140,1450)});
                RectangleRegion(geometry,"退水后牛道_横穿低洼地",640,910,620,310);
                RectangleRegion(geometry,"水轮东岸操作台",1135,500,410,360);
                RectangleRegion(geometry,"田埂与桑树前通道",1150,550,1490,260);
                RectangleRegion(geometry,"水轮_禁止",460,130,680,420,true);RectangleRegion(geometry,"农田_禁止",1490,220,600,325,true);RectangleRegion(geometry,"桑树_禁止",2240,190,340,330,true);RectangleRegion(geometry,"犁具_禁止",2200,570,310,110,true);
                var yard=AuthorRoot(world,"牧场_栅栏牛群与目标");farmYard=yard.gameObject.AddComponent<ReforgeFarmYard>();
                var fence=AuthorRoot(yard,"牛栏_整体移动此物体");farmYard.penRoot=fence;FarmPen(fence);
                var white=U.Art(yard,"白牛_开局空地",art.cows[0],ReforgeFarmLayout.WhiteSpawn.x,-ReforgeFarmLayout.WhiteSpawn.y,220,130);var black=U.Art(yard,"黑牛_开局空地",art.cows[1],ReforgeFarmLayout.BlackSpawn.x,-ReforgeFarmLayout.BlackSpawn.y,220,130);white.rectTransform.pivot=black.rectTransform.pivot=new Vector2(.5f,0);white.rectTransform.anchoredPosition=farmYard.whiteSpawn;black.rectTransform.anchoredPosition=farmYard.blackSpawn;farmYard.whiteCow=white.rectTransform;farmYard.blackCow=black.rectTransform;
                farmYard.whiteTargetMarker=U.Rect(fence,"白牛目标_脚底",2420,1050,0,0);farmYard.blackTargetMarker=U.Rect(fence,"黑牛目标_脚底",2060,1050,0,0);farmYard.entranceMarker=U.Rect(fence,"入口定位",1800,1020,0,0);
                U.Ring(fence,new Vector2(2420,1050),75,new Color(.55f,.37f,.20f,.45f),3);U.Text(fence,"远侧套犁位","远侧 · 白牛",2310,920,240,55,25,U.Ink,true);
                U.Ring(fence,new Vector2(2060,1050),75,new Color(.55f,.37f,.20f,.45f),3);U.Text(fence,"近侧套犁位","近侧 · 黑牛",1950,920,240,55,25,U.Ink,true);
                U.Text(fence,"入口标记","← 牛栏入口",1510,870,260,60,30,U.Rust,true);
                U.Component<ReforgeFarmGateButton>(U.Button(fence,"牛栏门开关","开 / 关栏门",1500,945,260,60,null,false,25).gameObject);
                fence.SetAsLastSibling();
                farmYard.whiteSpawn=ReforgeFarmLayout.WhiteSpawn;farmYard.blackSpawn=ReforgeFarmLayout.BlackSpawn;farmYard.wanderArea=ReforgeFarmLayout.CowMeadow;
                farmYard.feedStatus=U.Text(yard,"持饲料状态","饲料 · 白牛",0,0,250,50,25,U.Rust,true);farmYard.feedStatus.gameObject.SetActive(false);
                var penGeometry=AuthorRoot(fence,"碰撞与入口_随牛栏移动");RectangleRegion(penGeometry,"牛栏内部可走",1780,780,820,460);
                RectangleRegion(penGeometry,"目标栏上沿",1785,790,810,20,true);RectangleRegion(penGeometry,"目标栏下沿",1785,1210,810,20,true);RectangleRegion(penGeometry,"目标栏右沿",2570,800,20,420,true);
                RectangleRegion(penGeometry,"入口左上围栏",1790,800,20,60,true);RectangleRegion(penGeometry,"入口左下围栏",1790,1180,20,40,true);farmYard.gateBlocker=RectangleRegion(penGeometry,"栏门关闭时阻挡",1790,860,20,320,true);
            }else{
                RectangleRegion(geometry,"中央空地_可行走",75,420,1770,600);
                if(chapter==2){RectangleRegion(geometry,"灶台前道路",90,330,500,280);RectangleRegion(geometry,"后厨通道",600,330,900,280);RectangleRegion(geometry,"舞台_禁止",1480,140,390,270,true);RectangleRegion(geometry,"宴桌_禁止",500,435,700,95,true);RectangleRegion(geometry,"庖厨案板_禁止",630,600,560,120,true);}
                if(chapter==4){RectangleRegion(geometry,"星盘上廊",650,250,650,300);RectangleRegion(geometry,"中央石盘_禁止穿过",620,450,650,145,true);}
                if(chapter==5){RectangleRegion(geometry,"厅堂入口",1270,280,530,290);RectangleRegion(geometry,"院门道路",90,310,500,300);RectangleRegion(geometry,"车马_禁止",320,330,250,170,true);}
            }
            navigation.RefreshRegions();
        }
        private void FarmSideFence(Transform parent,string name,float x,float from,float to)
        {
            var group=AuthorRoot(parent,name);
            for(int rail=0;rail<2;rail++){var image=U.Art(group,"原版木横梁",art.farmFenceRail,x+(rail==0?-10:10),from-40,to-from,10,false);image.rectTransform.pivot=new Vector2(0,.5f);image.rectTransform.localEulerAngles=new Vector3(0,0,-90);}
            int count=Mathf.Max(1,Mathf.CeilToInt((to-from)/140));for(int i=0;i<=count;i++)U.Art(group,"原版直立木桩",art.farmFencePost,x-14,Mathf.Lerp(from,to,i/(float)count)-116,28,116,false);
        }
        private void FarmPen(Transform parent)
        {
            for(int side=0;side<2;side++)for(int piece=0;piece<2;piece++)U.Art(parent,side==0?"原版后栏":"原版前栏",art.farmFence,1783+piece*390,(side==0?800:1220)-131,433,144,false);
            FarmSideFence(parent,"右侧木栏",2580,800,1220);FarmSideFence(parent,"入口上段木栏",1800,800,860);FarmSideFence(parent,"入口下段木栏",1800,1180,1220);
            var gate=AuthorRoot(parent,"栏门_关闭显示");FarmSideFence(gate,"可开启木门",1800,860,1180);farmYard.closedGateVisual=gate.gameObject;
        }
        private void RoadSegment(Transform parent,Vector2 a,Vector2 b,float width)
        {
            U.Line(parent,a,b,new Color(.68f,.43f,.22f,.32f),width+35,"道路外缘");U.Line(parent,a,b,new Color(.96f,.79f,.49f),width,"道路主体");Vector2 normal=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
            Region(parent,"可行走道路",new[]{a+normal,b+normal,b-normal,a-normal});
        }
        private void BakeRoadStages()
        {
            var bg=world.Find("场景背景").GetComponent<Image>();bg.sprite=art.parchment;bg.type=Image.Type.Tiled;
            var bank=AuthorRoot(world,"六处独立路口");bank.SetSiblingIndex(1);roadJourney.stages=new ReforgeRoadStage[7];
            for(int node=0;node<7;node++){
                U.Begin();var root=AuthorRoot(bank,"路口_"+node+"_"+(node<6?RoadNames[node]:"柳泉驿"));var stage=root.gameObject.AddComponent<ReforgeRoadStage>();roadJourney.stages[node]=stage;stage.locationName=node<6?RoadNames[node]:"柳泉驿";
                U.Art(root,"远景地形",art.backgrounds[node==6?4:2],0,0,1920,310,false);
                int count=node<6?ReforgeRules.RoadCounts[node]:1;stage.exits=new Vector2[count];Vector2 junction=new Vector2(820+(node%3)*130,650-(node%2)*55);RoadSegment(root,new Vector2(960,1080),junction,340);
                for(int branch=0;branch<count;branch++){
                    float x=count==2?(branch==0?360:1570):count==1?960:300+branch*660;float y=310+(node%3)*45;Vector2 end=new Vector2(x,y);RoadSegment(root,junction,end,320);stage.exits[branch]=new Vector2(x,-(y+60));
                    string label=count==2?(branch==0?"左路":"右路"):count==1?"柳泉驿":new[]{"左路","中路","右路"}[branch];var button=U.Button(root,"RoadExit"+branch,label,x-100,y+90,200,65,null,true,28);var action=button.gameObject.AddComponent<ReforgeRoadExit>();action.journey=roadJourney;action.branch=branch;
                    if(node<6){DrawRoadGlyph(root,node,branch,x-100,y-180);U.Text(root,"路边痕迹"+branch,RoadDetails[node][branch],Mathf.Clamp(x-200,40,1470),y+200,400,110,24,U.Ink);}
                }
                U.Text(root,"路口进度",(node+1)+" / 7  "+stage.locationName,40,815,1200,70,40,U.Ink,true);stage.walkRegions=root.GetComponentsInChildren<ReforgeWalkRegion>();root.gameObject.SetActive(node==0);
            }navigation.RefreshRegions();
        }
        public void PrepareTestStage(bool reset)
        {
              if(home||menu)return;if(reset){State=ReforgeRules.Create(chapter);}else{for(int i=0;i<8;i++)State.done[i]=true;if(chapter==1){State.values[3]=State.values[4]=1;State.values[5]=State.values[6]=0;State.done[3]=false;}if(chapter==3)State.node=0;if(chapter==4)for(int i=0;i<4;i++)State.values[i+1]=ReforgeRules.GodPositions[i];if(chapter==5)State.values[20]=0;}
            Save();Close();DrawWorldDetails();RefreshRail();if(farmYard!=null)farmYard.Bind(this);if(roadJourney!=null)roadJourney.Show(State.node);
        }
        private void RenderMap()
        {
            var mapSprite=chapter==3&&roadJourney!=null&&roadJourney.Current!=null?roadJourney.Current.landscape.sprite:art.backgrounds[chapter-1];
            float mapHeight=chapter==1?1250*mapDimensions.y/mapDimensions.x:720;
            U.Art(content,"可编辑全景图",mapSprite,0,0,1250,mapHeight,false);
            string text=chapter==1?"左侧：原棚屋位置的牛群空地。\n\n中间：被水淹没的低洼牛道；排水后路面露出，人物与牛才能通过。\n\n右侧：水轮操作处、起点与牛栏。\n\n退水后到牛旁拿饲料，先带白牛进远位，再带黑牛进近位。没拿饲料时，牛在附近缓慢走动。":"全屏场景中的道路和空地可以通行，建筑、器物和地图外沿不可通行。\n\n点击调查点，会沿可行走区域绕开障碍。";
            U.Text(content,"地图说明",text,1300,30,410,600,28,U.Ink);
            if(chapter==1){U.Outline(content,833,370,361,195,U.Rust,4);U.Text(content,"牛栏标记","牛栏 · 套犁位",850,580,370,60,29,U.Rust,true);U.Text(content,"牛群标记","赶牛空地",440,590,350,60,30,U.Rust,true);}
            if(Walker!=null){Vector2 position=Walker.Position;Vector2 bounds=chapter==2?mapDimensions:navigation.mapSize;float x=position.x/bounds.x*1250,y=-position.y/bounds.y*mapHeight;U.Ring(content,new Vector2(x,y),15,U.Rust,7);}
        }
    }
}
