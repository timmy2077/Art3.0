using System;
using UnityEngine;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private int[] secretPieces={1,2,0};
        private string waterTrialMessage="点渠片旋转，点闸门开关；接好后试水。";
        private string smokeTrialMessage="烟道看起来已经接上了。先旋转转接处，再拉风箱观察烟流。";
        private bool smokeBlockedRevealed;
        private void RotatePipe(bool smoke,int id)
        {
            if(smoke)smokeTrialMessage="烟道已转动，请再次拉风箱检查。";else waterTrialMessage="画片已转动，请再次试水检查。";
            var flow=content.GetComponentInChildren<ReforgePipeFlow>(true);if(flow!=null)flow.Clear();Act(smoke?"smoke.rotate":"flow.rotate",id);
        }
        private void TestPipe(bool smoke)
        {
            var result=Act(smoke?"stove.fire":"water.test",0,null,false);
            if(smoke&&!result.success)smokeBlockedRevealed=true;
            if(smoke)smokeTrialMessage=result.message;else waterTrialMessage=result.message;
            RenderOverlay();var flow=content.GetComponentInChildren<ReforgePipeFlow>(true);
            flow.Begin(smoke?SmokeTrace.Build(State.values):ReforgePipeTrace.Build(State.values),smoke?new Color(.30f,.25f,.21f):result.success?new Color(.12f,.48f,.54f):new Color(.72f,.32f,.16f));
        }
        private void RenderPuzzle()
        {
            switch(screen){
                case "water":PipePuzzle(false);break;case "smoke":PipePuzzle(true);break;case "cows":CowPuzzle();break;
                case "vase":VasePuzzle();break;case "rubbing":RubbingPuzzle();break;case "seats":SeatsPuzzle(false);break;case "vessels":SeatsPuzzle(true);break;
                case "banquet":BanquetPuzzle();break;case "drums":DrumPuzzle();break;case "roadclue":RoadClue();break;case "roadmap":RoadMap();break;
                case "gods":GodPuzzle();break;case "stars":StarPuzzle();break;case "identity":IdentityPuzzle();break;case "timeline":TimelinePuzzle();break;
                case "memoryscene":MemoryScene();break;case "memoryrestore":MemoryRestore();break;case "evidence":EvidenceView();break;
                case "dialogue":DialogueView();break;default:U.Text(content,"调查说明","观察画面中的物件，寻找它们之间的联系。",60,60,1600,160,35);break;
            }
        }
        private void Aside(string text,string evidence=null,Action inspect=null)
        {
            U.Line(content,new Vector2(1145,0),new Vector2(1145,650),U.LineColor,2);
            U.Text(content,"观察与线索",text,1180,25,505,330,29,U.Ink);
            if(evidence!=null)U.Button(content,"InspectAside",evidence,1180,380,505,68,inspect);
        }
        private void PipePuzzle(bool smoke)
        {
            if(!smoke){RenderWaterGrid();return;}
            RenderSmokeGridLikeWater();return;
            /*
            // The old smoke prefab only authored three cells. Allow the expanded 4x4 board
            // to create its additional editable nodes on first open, then reuse them.
            bool authored=U.Baking;U.Baking=true;DrawSmokeBoard();U.Baking=authored;
            Aside(smokeBlockedRevealed?"烟流在某一段突然爆裂，说明这段烟道已经堵死。\n\n记住红色位置，旋转其他转接处，把烟改道到上方烟囱。":"烟从左下炉膛进入，目标是从上方烟囱排出。\n\n点击16个转接处旋转烟道。先试火观察烟流，哪里爆红，哪里就是需要绕开的段落。","观察烟道积灰",()=>Observe(0));
            U.Button(content,smoke?"StoveFire":"WaterTest",smoke?"拉风箱 · 点火":"试水",1180,475,505,78,()=>TestPipe(smoke),true,31);
            if(!smoke)U.Button(content,"WaterLatch","查看水轮卡扣",1180,575,505,65,()=>Observe(1));
            else U.Button(content,"SmokeNext","检查储物处酒壶",1180,575,505,65,()=>Open("vase"));
            string status=smoke?(State.done[0]?"烟道已通 · 炉火已燃 · 已取得炭":"炉火未燃 · 烟道待接通"):
                "水轮："+(State.done[2]?"已停转":State.done[0]?"已带动":"未启动")+"    卡扣："+(State.done[1]?"已锁住木梁":"未锁住")+"\n牛道："+(State.done[2]?"已退水，可引牛通行":"尚未退水");
            ReforgePipeFlow.Bind(content,smoke?smokeTrialMessage:waterTrialMessage,status);
            */
        }
        private void RenderSmokeGridLikeWater()
        {
            bool baking=U.Baking;U.Baking=true;
            var background=overlay.Find("全屏底图")?.GetComponent<Image>();
            if(background!=null){background.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-surface");background.type=Image.Type.Simple;background.color=Color.white;}
            var close=overlay.Find("CloseOverlay")?.GetComponent<Image>();
            if(close!=null){close.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-tile");close.type=Image.Type.Sliced;close.color=WaterStone;}
            U.Line(overlay,new Vector2(65,112),new Vector2(1850,112),new Color(.40f,.33f,.26f,.26f),2,"烟道页眉线");
            string goal=State.done[0]?"炉火已燃，取得冷炭":"接通烟道，让烟从上方烟囱排出";
            string statusLine="烟道 · "+(State.done[0]?"已通":"未通")+"     炉火 · "+(State.done[0]?"已燃":"未燃")+"     故障 · "+(smokeBlockedRevealed?"已显现":"待试火");
            U.Text(overlay,"本次目标",goal,650,36,780,48,29,WaterInk,true);
            U.Text(overlay,"机关现状",statusLine,650,83,800,30,21,U.Muted);
            WaterButton(overlay,"SmokeHelp","？",1470,25,70,65,()=>{smokeBlockedRevealed=!smokeBlockedRevealed;RenderOverlay();});

            // Same board geometry as the water puzzle: one large brick-backed board,
            // three pipe layers, direct cell hit areas, and the same outlet labels.
            var board=U.Rect(content,"烟道棋盘_整体缩放",245,45,1150,720);board.localScale=Vector3.one*1.13f;
            var backing=U.Panel(board,"烟道砖板承托",145,45,715,575,new Color(.43f,.37f,.29f,.18f));backing.sprite=null;backing.color=new Color(.43f,.37f,.29f,.18f);
            const float left=240,top=140,cellX=175,cellY=195;Vector2[] dirs={Vector2.up,Vector2.right,Vector2.down,Vector2.left};
            var layerRoots=new Transform[3];
            for(int layer=0;layer<3;layer++)layerRoots[layer]=U.Rect(board,new[]{"烟岸_整层","烟壁_整层","烟底_整层"}[layer],0,0,1150,720);
            for(int row=0;row<3;row++)for(int col=0;col<5;col++)
            {
                int id=row*5+col;int value=State.values[ReforgeRules.SmokeBoardStart+id];Vector2 c=new Vector2(left+col*cellX,top+row*cellY);bool red=id==ReforgeRules.SmokeBlockedCell&&smokeBlockedRevealed;int capture=id;
                var button=WaterButton(board,"SmokeRotate"+id,"",c.x-83,c.y-83,166,166,()=>RotatePipe(true,capture),false,20);button.image.color=new Color(1,1,1,0);button.transition=Selectable.Transition.None;
                for(int port=0;port<2;port++){Vector2 d=dirs[(port+value)%4];d.y=-d.y;Vector2 end=c+d*88;SmokeChannel(layerRoots,"烟管"+id+"_"+port,c,end,red);}
                U.Ring(board,c,9,red?new Color(.78f,.10f,.07f):WaterInk,4);
                U.Text(board,"烟道片标记"+id,(id+1).ToString("00"),c.x-25,c.y+48,50,26,16,red?U.Rust:U.Muted,false,TextAnchor.MiddleCenter);
                if(red)U.Text(board,"烟爆裂"+id,"!",c.x-25,c.y-40,50,70,42,Color.white,true,TextAnchor.MiddleCenter);
            }
            SmokeChannel(layerRoots,"炉膛进烟管",new Vector2(40,top+2*cellY),new Vector2(left-83,top+2*cellY),false);
            U.Text(board,"炉膛标签","炉膛进烟",-8,top+2*cellY-28,150,40,23,WaterInk);
            SmokeChannel(layerRoots,"上方烟囱管",new Vector2(left+4*cellX,top-83),new Vector2(left+4*cellX,35),false);
            U.Text(board,"烟囱标签","上方烟囱",left+4*cellX-42,-35,170,40,23,U.Rust);
            U.Ring(board,new Vector2(995,335),38,WaterInk,4);U.Ring(board,new Vector2(995,335),6,WaterInk,3);U.Text(board,"烟轮标签","烟轮",1043,316,120,40,25,WaterInk,true);
            U.Line(board,new Vector2(973,518),new Vector2(1021,530),WaterBlue,4,"烟流出口纹一");U.Line(board,new Vector2(973,531),new Vector2(1021,543),WaterBlue,4,"烟流出口纹二");
            U.Text(board,"烟道出口标签","烟气出口",1045,520,150,40,24,WaterInk,true);

            WaterButton(content,"InspectAside","观察烟道积灰",30,850,245,64,()=>Observe(0),false,26);
            WaterButton(content,"StoveFire","拉风箱 · 点火",1430,850,330,64,()=>TestPipe(true),true,30);
            U.Text(content,"试验结果",smokeTrialMessage,325,847,1090,80,24,WaterInk);
            string result=State.done[0]?"烟流已通过旁路，炉火燃起。":"烟道尚未试火。旋转管道后点火，故障段会变红。";
            ReforgePipeFlow.Bind(content,smokeTrialMessage,result);
            U.Baking=baking;
        }
        private static void SmokeChannel(Transform parent,string name,Vector2 from,Vector2 to,bool red){SmokeChannel(new[]{parent},name,from,to,red);}
        private static void SmokeChannel(Transform[] layers,string name,Vector2 from,Vector2 to,bool red)
        {
            Color[] colors=red?new[]{new Color(.83f,.22f,.16f),new Color(.66f,.12f,.08f),new Color(.88f,.30f,.22f)}:new[]{new Color(.86f,.73f,.51f),new Color(.43f,.30f,.17f),new Color(.50f,.50f,.49f)};
            float[] widths={40,34,28};
            for(int i=0;i<3;i++){
                Transform target=layers.Length>i&&layers[i]!=null?layers[i]:layers[0];string layer=name+"_层"+i;U.Line(target,from,to,colors[i],widths[i],layer);
                var line=target.Find(layer)?.GetComponent<ReforgeInkPath>();
                if(line!=null){line.smoothEdges=true;line.brushAmount=.28f;line.paintTexture=Resources.Load<Texture2D>("Reforge/Art/water-channel-pigment");line.SetVerticesDirty();}
            }
        }
        private void DrawSmokeBoard()
        {
            const int cols=4,rows=4;const float left=125,top=95,cell=205;
            Color ink=new Color(.35f,.30f,.24f);Vector2[] dirs={Vector2.up,Vector2.right,Vector2.down,Vector2.left};
            // A continuous board like the first level: pale paper cells sit under one shared pipe network.
            for(int row=0;row<rows;row++)for(int col=0;col<cols;col++)U.Panel(content,"烟道底格"+(row*cols+col),left+col*cell-91,top+row*cell-91,182,182,new Color(.88f,.78f,.58f,.28f));
            U.Line(content,new Vector2(35,top+cell*3+cell*.5f),new Vector2(left,top+cell*3+cell*.5f),ink,16);
            U.Text(content,"炉膛进烟","炉膛进烟",0,top+cell*3+cell*.5f-28,125,55,24,U.Rust);
            U.Line(content,new Vector2(left+cell*3+cell*.5f,top),new Vector2(left+cell*3+cell*.5f,35),ink,16);
            U.Text(content,"上方烟囱","上方烟囱",left+cell*3-15,0,180,45,24,U.Rust);
            for(int row=0;row<rows;row++)for(int col=0;col<cols;col++){
                int id=row*cols+col;Vector2 c=new Vector2(left+col*cell,top+row*cell);bool blocked=id==ReforgeRules.SmokeBlockedCell;
                int value=State.values[ReforgeRules.SmokeBoardStart+id];
                Color pipe=blocked&&smokeBlockedRevealed?new Color(.78f,.12f,.08f):ink;
                int capture=id;U.Button(content,"SmokeRotate"+id,"",c.x-70,c.y-70,140,140,()=>RotatePipe(true,capture));
                // The blocked segment looks identical until smoke reaches it; then the whole segment flashes red.
                for(int port=0;port<2;port++){Vector2 d=dirs[(port+value)%4];d.y=-d.y;U.Line(content,c,c+d*96,pipe,22);}
                U.Ring(content,c,11,pipe,4);if(blocked&&smokeBlockedRevealed)U.Text(content,"烟爆裂"+id,"!",c.x-25,c.y-31,50,62,42,Color.white,true,TextAnchor.MiddleCenter);
            }
            if(smokeBlockedRevealed)U.Text(content,"堵塞提示","烟流到这里爆裂\n请改走旁边管道",left+cell+35,top+cell+70,190,75,22,U.Rust,true);
        }
        private void CowPuzzle()
        {
            U.Text(content,"牛道说明","先排水露出中间牛道，再去左侧牛群旁拿饲料。带白牛进右栏远位，再带黑牛进近位。",0,0,1100,80,29);
            U.Line(content,new Vector2(160,260),new Vector2(990,260),U.Ink,13);
            U.Outline(content,470,125,225,180,U.LineColor,4);U.Outline(content,810,125,225,180,U.LineColor,4);
            U.Text(content,"近侧标记","近侧 · 深色毛纹",440,75,300,55,27);
            U.Text(content,"远侧标记","里面 · 浅色牛角",790,75,300,55,27);
            if(State.values[5]==1)U.Art(content,"白牛归位",art.cows[0],795,150,245,140);
            else U.Art(content,"白牛等候",art.cows[0],20,350,360,200);
            if(State.values[6]==1)U.Art(content,"黑牛归位",art.cows[1],455,150,245,140);
            else U.Art(content,"黑牛等候",art.cows[1],450,350,360,200);
            U.Button(content,"SendWhite",State.values[5]==1?"白牛已到里面":farmYard!=null&&farmYard.guiding==0?"正在引白牛 · 继续带路":"拿饲料 · 引白牛",25,565,400,65,()=>farmYard.Guide(0));
            U.Button(content,"SendBlack",State.values[6]==1?"黑牛已到近侧":farmYard!=null&&farmYard.guiding==1?"正在引黑牛 · 继续带路":"拿饲料 · 引黑牛",455,565,400,65,()=>farmYard.Guide(1));
            Aside(State.done[2]?"通路中的水已经退去。近侧位置若先被占住，后来的牛就过不去。\n\n牛可以退回等候区，其他进度保留。":"牛停在水边。木梁虽已拉起，通路仍需要退水。", "对照套犁残画",()=>Observe(2));
            U.Button(content,"FarGate","共用栏门  "+(State.values[3]==1||State.values[4]==1?"开":"关"),1180,450,245,62,()=>farmYard.ToggleEntrance());
            U.Button(content,"NearGate","收起饲料",1440,450,245,62,()=>farmYard.StopFeeding());
            U.Button(content,"ReturnWhite","白牛退回",1180,525,245,62,()=>farmYard.Return(0));U.Button(content,"ReturnBlack","黑牛退回",1440,525,245,62,()=>farmYard.Return(1));
            U.Button(content,"ConnectPlough","接续犁具",1180,600,505,65,()=>{Act("plough.connect");if(ReforgeRules.MainReady(State))Open("restore");},true);
        }
        private void VasePuzzle()
        {
            Vector2 center=new Vector2(505,310);U.Ring(content,center,245,U.Ink,8);U.Ring(content,center,155,U.Ink,6);U.Ring(content,center,60,U.LineColor,3);
            U.Text(content,"底座","壶底",430,280,150,65,37,U.Ink,true,TextAnchor.MiddleCenter);
            for(int i=0;i<16;i++){float a=i*Mathf.PI/8;Vector2 d=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));U.Line(content,center+d*220,center+d*235,U.LineColor,3);}
            DrawNeedle(center,State.values[3],150,30);DrawNeedle(center,State.values[4],240,65);
            U.Line(content,new Vector2(675,300),new Vector2(720,300),U.Rust,8);U.Text(content,"短刻","短刻",730,270,160,60,29,U.Rust);
            U.Line(content,new Vector2(185,320),new Vector2(255,320),U.Rust,8);U.Text(content,"长刻","长刻",70,290,150,60,29,U.Rust);
            Aside(State.done[2]?"底座已经松开。旧签墨色磨淡，浅刻仍在；覆上薄纸，用冷炭轻拓便能复制刻字。":"转动酒壶底座。壶身固定纹样的短刻和长刻，与两个转环各有对应。\n\n观察两圈接缝，让纹样接续。", "查看定位纹",()=>Observe(1));
            U.Button(content,"VaseInner","转动内圈短刻",1180,455,505,65,()=>Act("vase.inner"));U.Button(content,"VaseOuter","转动外圈长刻",1180,535,505,65,()=>Act("vase.outer"));
            U.Button(content,"VaseOpen",State.done[2]?"查看旧签":"尝试打开夹层",350,585,470,65,()=>{if(State.done[2])Open("rubbing");else Act("vase.open");},true);
        }
        private void DrawNeedle(Vector2 c,int rotation,float radius,float length)
        {float a=rotation*Mathf.PI*.5f;Vector2 d=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));U.Line(content,c+d*(radius-length),c+d*radius,U.Ink,12);}
        private void RubbingPuzzle()
        {
            var rubbingPaper=U.Panel(content,"旧签",80,40,880,475,Color.white);
            var bamboo=Resources.Load<Sprite>("Reforge/Art/KitchenPoems/"+(State.done[3]?"bamboo-rubbing":"bamboo-slip"));
            if(bamboo!=null){rubbingPaper.sprite=bamboo;rubbingPaper.type=Image.Type.Simple;rubbingPaper.preserveAspect=false;rubbingPaper.color=Color.white;}
            U.Outline(content,80,40,880,475,U.LineColor,3);
            if(bamboo!=null)HideKitchenArtBorders(4);
            string writing=State.done[3]?ReforgeRules.KitchenPoem:"墨色磨淡，浅刻犹存。\n覆纸轻拓，方见旧文。";
            var inscription=U.Text(content,"压痕文字",writing,245,120,660,285,32,State.done[3]?U.Light:U.Muted,true,TextAnchor.MiddleCenter);inscription.color=State.done[3]?U.Light:U.Muted;
            inscription.fontSize=32;inscription.resizeTextForBestFit=false;inscription.lineSpacing=1.2f;
            Aside(!State.done[2]?"你还没有取得旧签。先检查酒壶底座。":State.done[3]?"三组谜句已拓出。辨认句中的来客与食物，再观察三桌菜肴安排坐席。":"旧签有浅刻字，不能靠炭恢复墨迹。覆上薄纸，用冷炭侧锋轻拓，凹字便会留白。", "检查旧签刻痕",()=>Observe(2));
            U.Button(content,"UseCharcoal",State.done[3]?"已完成炭拓":"覆纸 · 冷炭轻拓",1180,475,505,80,()=>Act("rubbing"),true);
            U.Button(content,"RubbingNext","前往宴厅",1180,580,505,65,()=>Open("seats"));
            U.Text(content,"材料状态",State.done[1]?"随身物品  可用的炭":"随身物品  尚未取得炭",130,560,900,60,30,U.Muted);
        }
        private void SeatsPuzzle(bool vessels)
        {
            if(!vessels){RenderGuestSeating();return;}
            string[] names=vessels?new[]{"陶耳杯","食盘","烤肉炉"}:new[]{"耕民","驿使","乐师"};
            string[] slots=vessels?new[]{"斟饮的手势","托食的手势","隔热的炉台"}:new[]{"左席 · 蒸饼","中席 · 鱼","右席 · 红烧肉"};
            U.Text(content,"配对说明","先选一张牌，再点击画面中的位置。证据可以随时查阅。",0,0,1100,80,28);
            for(int i=0;i<3;i++){
                int pick=i;U.Button(content,"Pick"+i,names[i],i*350+10,95,325,80,()=>{selected=pick;RenderOverlay();},selected==i,31);
                var table=U.Panel(content,"案几"+i,i*350+10,vessels?275:225,325,vessels?180:210,new Color(.82f,.67f,.45f));U.Outline(content,i*350+10,275,325,180,U.Ink,3);
                if(!vessels){string[] pictures={"table-steamed-cakes","table-fish","table-braised-pork"};var dish=Resources.Load<Sprite>("Reforge/Art/KitchenPoems/"+pictures[i]);if(dish!=null){table.sprite=dish;table.type=Image.Type.Simple;table.preserveAspect=true;table.color=Color.white;}}
                int current=State.values[(vessels?8:5)+i];
                U.Text(content,"已放置"+i,current>=0&&current<3?names[current]:"尚未归位",i*350+28,vessels?310:415,290,vessels?70:45,34,U.Ink,true,TextAnchor.MiddleCenter);
                int slot=i;U.Button(content,"Slot"+i,slots[i],i*350+10,470,325,75,()=>{if(selected<0){Toast("先选一张牌。");return;}Act(vessels?"vessel.set":"seat.set",slot*4+selected);},false,28);
            }
            if(!vessels)HideKitchenArtBorders(12);
            Aside(vessels?"残画中的器具承接不同动作。看看杯、盘、炉各自能做什么。":"三桌主菜各不相同。对照拓片谜句，把宾客安排到喜爱的菜肴前。",vessels?"查看器物残画":"观察三桌菜肴",()=>Observe(vessels?6:4));
            if(!vessels){U.Button(content,"SeatGrain","辨认宾客随身物件",1180,460,505,60,()=>Observe(3));U.Button(content,"SeatNote","对照旧签",1180,535,505,60,()=>Open("rubbing"));}
            U.Button(content,vessels?"CheckVessels":"CheckSeats","验证归位",290,585,500,70,()=>Act(vessels?"vessel.check":"seat.check"),true,30);
            U.Button(content,"NextBanquet",vessels?"接续宴席动作":"查看器物",1180,610,505,60,()=>Open(vessels?"banquet":"vessels"));
        }
        private void HideKitchenArtBorders(int count)
        {
            // Preserve existing binding order so authored sidebar/divider nodes remain stable.
            foreach(var node in content.GetComponentsInChildren<ReforgeViewNode>(true))
                if(node.transform.parent==content)
                    for(int i=0;i<count;i++)if(node.binding=="墨线#"+i)node.gameObject.SetActive(false);
        }
        private void BanquetPuzzle()
        {
            U.Art(content,"宴席残画",art.mainBricks[1],20,0,1070,440);
            string[] actions={"侍者置盘","主人举杯","乐师奏乐"};
            for(int i=0;i<3;i++){int n=i;U.Button(content,"BanquetAction"+i,actions[i],10+i*365,500,340,80,()=>Act("banquet.beat",n),State.values[11]>i,29);}
            Aside("宾客与器具各归其位，但人物还在等候。\n\n观察残画中的动作关系，按合理的先后让它们接续。", "检查动作残画",()=>Observe(7));
            U.Button(content,"BanquetFinish","查看恢复的砖画",1180,530,505,80,()=>{if(ReforgeRules.MainReady(State))Open("restore");else Toast("动作尚未完整接续。");},true);
        }
        private void DrumPuzzle()
        {
            U.Text(content,"鼓纹提示","舞台下沿的五枚鼓纹，从左向右排列。宴席开始后，舞者等着这个节奏。",0,0,1100,100,30);
            int[] rhythm={0,1,0,0,1};for(int i=0;i<5;i++){U.Ring(content,new Vector2(125+i*195,205),60,U.Ink,6);U.Text(content,"鼓纹"+i,rhythm[i]==0?"左":"右",65+i*195,168,120,85,39,U.Rust,true,TextAnchor.MiddleCenter);}
            U.Button(content,"DrumLeft","左鼓",100,385,380,150,()=>Act("egg.drum",0),true,45);U.Button(content,"DrumRight","右鼓",610,385,380,150,()=>Act("egg.drum",1),true,45);
            Aside(State.egg?"鼓点接续，舞者完成了动作，七盘舞杂技图已经收录。":"每次敲击都留着当前节拍。断开后从头再试，宴席主线进度保留。", "记录舞台鼓纹",()=>Observe(8));
            U.Text(content,"节拍进度","已接续鼓点  "+Math.Max(0,State.values[12])+" / 5",1180,500,505,90,32,U.Rust);
        }
        private void EvidenceView()
        {
            string body=ChapterContent.evidence[detail].body;
            if(chapter==2&&detail==5&&!State.done[3])body="旧签墨色已淡，刻痕尚在。覆上薄纸，用冷炭轻拓后才能读到完整内容。";
            U.Text(content,"原始证据",body,40,40,1000,430,32);
            U.Art(content,"证据关联图",ChapterContent.evidence[detail].picture,1110,20,560,420);
            if(chapter==4&&detail>=3&&detail<=6)U.Button(content,"EvidenceGallery","回到对应外廊",1100,500,570,70,()=>Open("stars",detail-3));
            else U.Button(content,"EvidenceBackPuzzle","回到当前机关",1100,500,570,70,OpenMain);
            U.Button(content,"EvidenceJournal","查看其他证据",40,535,800,70,()=>Open("journal"));
        }
        private void DialogueView()
        {

            U.Art(content,"说话者",ChapterContent.portrait,20,20,520,550);U.Text(content,"对话内容",ChapterContent.dialogue,610,60,1070,440,33);
            U.Button(content,"DialogueContinue","继续调查",610,550,700,75,Close,true);
        }
        private void RenderSecret()
        {
            if(State.egg){U.Art(content,"已收录彩蛋",art.secretBricks[chapter-1],10,0,1110,640);U.Text(content,"彩蛋说明",ReforgeRules.EggTitles[chapter-1]+"已收录。\n\n可以在画像砖录中放大查看。",1190,70,500,200,34,U.Ink,true);return;}
            if(chapter==1){U.Text(content,"桑树线索","田边桑树仍有一段细渠。转动画片时，分水渠也能接向西侧。\n\n让水抵达桑树，再到树后查看。",50,50,1000,300,34);U.Art(content,"桑树砖角",State.done[4]?art.secretBricks[0]:art.backgrounds[0],1160,40,540,390);U.Button(content,"SecretFarmWater","查看画片",80,460,500,80,()=>Open("water"));U.Button(content,"SecretFarmCollect","调查树后砖角",700,460,750,80,()=>Act("egg.collect"),true);return;}
            if(chapter==2){DrumPuzzle();return;}
            if(chapter==3){
                U.Text(content,"鹿蹄小径",State.values[0]==1?"分趾足迹进入林间，树皮上留着向左的箭痕。绕到箭痕所指石壁背后，砖画的一角露了出来。":"沙地岔路的鹿蹄印通向支路。你可以沿树皮箭痕探索，找到砖画后回到主路。",50,40,1050,260,34);
                if(State.values[0]==1){U.Art(content,"石壁砖角",art.secretBricks[2],1050,40,640,430);U.Button(content,"SecretRoadCollect","收录《狩猎图》并返回路口",80,400,850,85,()=>{var result=Act("road.collect",0,null,false);if(result.success){if(roadJourney!=null&&roadJourney.CurrentStage!=State.node)roadJourney.Show(State.node);Close();}},true);}
                else U.Button(content,"SecretRoadRevisit",State.node>=4?"重访沙地岔路":"查看当前路口",80,400,850,85,()=>{if(State.node>=4){RevisitRoadSecret();}else if(State.node==3){Act("road.secret");}else Open("roadclue");});return;
            }
            if(chapter==4){
                U.Text(content,"装饰面线索","北廊墙面上留着羽翼与鹿角，它们与星轨不同。\n\n翻看拓片的装饰面，再让两枚定位孔与墙面重合。",40,20,1000,180,30);
                U.Button(content,"SecretFlip",State.values[20]==1?"装饰面朝上 · 翻回":"星轨面朝上 · 翻到背面",40,230,550,65,()=>Act("egg.flip"));
                OverlayTask(new Vector2(715,350),new Vector2(190,380),()=>Act("egg.overlay"),"羽翼与鹿角拓片",State.values[20]==1?art.secretBricks[3]:art.mainBricks[3]);return;
            }
            SecretGatePuzzle();
        }
        private void OverlayTask(Vector2 target,Vector2 start,Action solved,string title,Sprite sprite=null)
        {
            U.Outline(content,target.x,target.y,360,230,U.Rust,4);U.Ring(content,target+new Vector2(30,25),10,U.Rust,4);U.Ring(content,target+new Vector2(320,195),10,U.Rust,4);
            Image sheet=U.Art(content,"可拖动拓片",sprite,start.x,start.y,360,230);sheet.color=new Color(1,1,1,.65f);sheet.raycastTarget=true;
            U.Outline(sheet.transform,0,0,360,230,U.Ink,3);U.Ring(sheet.transform,new Vector2(30,25),10,U.Ink,4);U.Ring(sheet.transform,new Vector2(320,195),10,U.Ink,4);
            var drag=U.Component<ReforgeDragToken>(sheet.gameObject);drag.target=new Vector2(target.x,-target.y);drag.snapped=solved;drag.failed=()=>Toast("两枚定位孔还没有同时重合，拖动拓片再试。");
            U.Text(content,"拓片说明",title+"\n拖动，使两孔同时重合。",1140,460,540,130,28,U.Muted);
        }
        private void SecretGatePuzzle()
        {
            U.Text(content,"门阙证据","两段建筑拓片可接成屋檐与立柱，衣箱凤鸟补在中央。选择一片，再选另一片交换，接续完整构图。",0,0,1600,90,29);
            for(int row=0;row<3;row++){
                int n=row,id=secretPieces[row];int band=id==2?2:id==0?1:0;
                var r=U.Rect(content,"GateFragment"+row,100,100+row*170,820,155);var image=U.Component<RawImage>(r.gameObject);image.texture=art.secretBricks[4].texture;image.uvRect=new Rect(0,band/3f,1,1f/3);image.color=Color.white;
                var b=U.Component<Button>(r.gameObject);b.targetGraphic=image;b.onClick.RemoveAllListeners();b.onClick.AddListener(()=>{if(selected<0){selected=n;Toast("已选拓片，再选一片交换。");}else{int swap=secretPieces[selected];secretPieces[selected]=secretPieces[n];secretPieces[n]=swap;selected=-1;RenderOverlay();}});
                U.Outline(content,100,100+row*170,820,155,selected==row?U.Rust:U.Ink,selected==row?7:3);
            }
            U.Text(content,"接缝提示","观察屋檐、柱身与门扉的接缝。\n\n完成后主动核对，主线进度不受影响。",1080,140,580,220,32);
            U.Button(content,"SecretGateCheck","核对凤阙构图",1080,450,580,85,()=>Act("egg.fragments",0,secretPieces),true);
        }
    }
}
