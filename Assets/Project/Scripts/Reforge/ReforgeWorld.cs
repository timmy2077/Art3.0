using System;
using UnityEngine;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private string Opening()
        {
            string[] text={"耕民望着停下的犁。渠口断了，木梁横着，两头牛仍在等候。先看看田边残画。","庖长：客人已经到了，可这场宴席怎么也开不了。后厨、酒壶与宴厅都可调查。","风沙吹散了领路人。驿使将残图交给你，请你走在前面带路。","四神星室沉寂，中央星盘的方位已经错乱。右侧石梁仍留着一个清楚的字。","车马已经备好。护送墓主出游，先从空地出发，穿过泥地和窄桥，抵达远处的宅院。"};return text[chapter-1];
        }
        private string Objective()
        {
            if(State.complete)return "主砖已收录。\n\n仍可探索场景，寻找尚未发现的彩蛋，或回到选关重访其他画卷。";
            if(ReforgeRules.MainReady(State))return "画中世界已经恢复。\n\n查看修复成果，补上最后残片，将主砖收进画像砖录。";
            switch(chapter){
                case 1:if(!State.done[0])return "连接残渠、控制分流，让足流抵达水轮。\n\n四块固定古渠是参照，试水会显示断口与错路。";if(!State.done[1])return "水轮已经抬起木梁。\n\n先亲手锁住卡扣，再改变水流方向。";if(!State.done[2])return "木梁已被卡扣固定。\n\n改道通往右下泄水沟，排干牛道，避免回流与积水支路。";return "安排两头牛进入套犁位置。\n\n里面与近侧共用窄道，留意顺序，最后接上犁具。";
                case 2:if(!State.done[0])return "先让灶台通风。\n\n旋转烟道，拉动风箱检查积灰与断口。";if(!State.done[2])return "炉火已经恢复。\n\n储物处的酒壶底座似乎有夹层。";if(!State.done[3])return "旧签墨淡，浅刻仍在。\n\n覆上薄纸，用冷炭轻拓显字。";if(!State.done[4]||!State.done[5])return "解读拓片谜句，对照三桌菜肴安排宾客；器物用途另有残画可查。\n\n所有依据都在宴厅里。";return "宾客与器物已归位。\n\n观察残画中的动作先后，让宴席开始。";
                case 3:return State.node>=6?"驿使已经抵达柳泉驿。":"路口 "+(State.node+1)+" / 6\n"+RoadNames[State.node]+"\n\n调查附近线索，对照残图，再带驿使选择道路。";
                case 4:if(!State.done[0])return "先确定真实北向。\n\n右侧石梁与底座刻线，是不会跟着外圈转动的参照。";if(!ReforgeRules.PositionsReady(State))return "依照四方残碑安放画像。\n\n放对位置会开启外廊，朝向证据在外廊里。";return "四神已归位。\n\n调查星轨和残纹，调整画像整体朝向，最后验算环形星路。";
                case 5:
                    if(!State.done[0])return "出游队伍还没有启程。\n\n在空地接好车驾，认识乘车者、御者和随行者。";
                    if(!State.done[1])return "车轮陷进泥地。\n\n找木板铺到轮下，让御者控马、随行者推车。";
                    if(!State.done[2])return "窄桥损坏。\n\n把七块木板分别拖到桥面缺口，车马才有路通过。";
                    if(!State.done[3])return "宅院就在前方。\n\n完成最后一段行进，让人物进入院内休息。";
                    if(!State.done[20])return "车马已抵达宅院。打开拼图，复原墓主出游图。";
                    return "旅程完成。\n\n仍可回到宅院寻找凤阙图彩蛋。";
            }return "调查场景。";
        }
        private string Ending()
        {
            string[] text={"水穿过田口，\n犁接上双牛。\n\n一幅春耕图，\n重新向前。","置盘、举杯、奏乐，\n停住的宴席有了声音。\n\n器物与劳作，\n留下生活的痕迹。","风沙尽头，\n家书终于送达。\n\n一人一骑，\n连起远方与归途。","四方归位，\n星轨接续。\n\n古人对天地的想象，\n在砖面上重新发亮。","车马穿过泥地与窄桥，\n终于抵达宅院。\n\n砖上留下的，\n是曾经有人出游的世界。"};return text[chapter-1];
        }
        private void Observe(int i){Act("inspect",i,null,false);Open("evidence",i);}
        private void RefreshScene(){DrawWorldDetails();RefreshRail();}
        private void Spot(string id,string title,float x,float y,Action action,bool primary=false)
        {
            float px=x*1275,py=y*850;var scale=worldDetails.GetComponent<ReforgeCoordinateSpace>().scale;Vector2 point=new Vector2(px*scale.x,-py*scale.y-95);bool dynamicJourneySpot=chapter==5&&!U.Baking;bool previousBaking=U.Baking;if(dynamicJourneySpot)U.Baking=true;var b=U.Button(worldDetails,id,title,px-90/scale.x,py-28/scale.y,180,56,()=>Walker.Go(point,action),primary,23,outline:chapter!=1 && !UsesCompactHUD && !dynamicJourneySpot);
            if(dynamicJourneySpot)U.Baking=previousBaking;
            if (!UsesCompactHUD)
                U.Ring(worldDetails,new Vector2(px,py-42),11,primary?U.Rust:U.Ink,3);
            else if (id == "FarmFarmer")
                b.transform.Find("手绘圆纹").gameObject.SetActive(true);
            else
            {
                var visual = b.transform.Find("调查标记");
                if (visual == null)
                {
                    var label = CreateInvestigationLabel(b.transform, title, () => b.onClick.Invoke());
                    visual = label.transform;
                    var rect = (RectTransform)visual;
                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = ((RectTransform)b.transform).sizeDelta;
                    b.image.color = Color.clear;
                }
                foreach (var node in visual.GetComponentsInChildren<ReforgeViewNode>(true))
                    node.gameObject.SetActive(true);
                visual.GetComponentInChildren<Text>(true).text = title;
                b.transform.Find("Label").gameObject.SetActive(false);
            }
            hotspots.Add(new Hotspot{point=point,action=action,title=title});
        }
        private void Actor(int index,float x,float y,float w=170,float h=210)
        {if(art.actors[index]!=null)U.Art(worldDetails,"画中人物",art.actors[index],x,y,w,h);}
        private void DrawWorldDetails()
        {
            if(chapter==2&&kitchenScene!=null){kitchenScene.RefreshState();return;}
            if(worldDetails==null||State==null)return;U.Clear(worldDetails);hotspots.Clear();
            switch(chapter){
                case 1:
                    Actor(0,650,340,185,205);
                    if(State.done[3]){U.Text(worldDetails,"春耕恢复","双牛合耕，田野恢复生息",780,730,520,55,30,U.Rust,true);}
                    Spot("FarmWater","水轮与排水",.46f,.44f,()=>Open("water"),true);Spot("FarmLatch","查看卡扣",.49f,.37f,()=>Observe(1));
                    Spot("FarmCows","牛道与引牛",.47f,.63f,()=>Open("cows"),true);Spot("FarmFarmer","与耕民交谈",.56f,.52f,()=>Open("dialogue"));
                    Spot("FarmTree","桑树细渠",.95f,.34f,()=>{Observe(3);});Spot("FarmPlough","接续犁具",.87f,.42f,()=>{Act("plough.connect");if(ReforgeRules.MainReady(State))Open("restore");});break;
                case 2:
                    U.Art(worldDetails,"庖厨案板",art.chefParts[2],425,480,520,145);
                    U.Art(worldDetails,"庖厨甲",art.chefParts[0],425,340,250,180);
                    U.Art(worldDetails,"庖厨乙",art.chefParts[1],600,340,250,180);
                    if(State.done[0])U.Text(worldDetails,"炉火","炉火已燃",120,330,300,45,28,U.Rust,true);
                    if(State.done[6])U.Text(worldDetails,"宴席恢复","宴席开始 · 舞台有了鼓声",660,590,570,65,31,U.Rust,true);
                    Spot("KitchenStove","灶台烟道",.18f,.36f,()=>Open("smoke"),true);Spot("KitchenVase","检查酒壶",.48f,.29f,()=>Open("vase"));
                    Spot("KitchenPaper","拓印旧签",.28f,.68f,()=>Open("rubbing"));Spot("KitchenSeats","宴厅座次",.76f,.41f,()=>Open("seats"),true);
                    Spot("KitchenVessels","器物残画",.79f,.60f,()=>Open("vessels"));Spot("KitchenChef","与庖长交谈",.48f,.71f,()=>Open("dialogue"));
                    Spot("KitchenStage","舞台与鼓纹",.91f,.22f,()=>Open("drums"));break;
                case 3:
                    if(State.node<6){
                    }else{Spot("RoadArrival","交付信件",.50f,.40f,()=>Open("restore"),true);}break;
                case 4:
                    Spot("StarsDial","中央星盘",.50f,.54f,()=>Open("gods"),true);Spot("StarsNorth","右侧北梁",.89f,.35f,()=>Observe(0));
                    Spot("Stars碑","四方残碑",.19f,.35f,()=>Observe(1));
                    for(int i=0;i<4;i++){int animal=i;float[] xs={.50f,.18f,.50f,.80f};float[] ys={.72f,.50f,.27f,.50f};int slot=Array.IndexOf(ReforgeRules.GodPositions,i);bool open=State.done[0]&&State.values[slot+1]==i;
                        if(open)Spot("Gallery"+i,ReforgeRules.Gods[i]+"廊",xs[i],ys[i],()=>Open("stars",animal));
                    }
                    if(State.done[6])U.Text(worldDetails,"内门状态","星轨闭合 · 内门开启",380,80,680,70,37,U.Rust,true);break;
                case 5:
                    Spot("MemoryCarriage","车马归途",.20f,.36f,()=>Open("memoryscene",0));Spot("MemoryCourtyard","内院送信",.52f,.34f,()=>Open("memoryscene",1));
                    Spot("MemoryFeast","厅堂家宴",.81f,.36f,()=>Open("memoryscene",2));Spot("MemoryIdentity","人物身份板",.36f,.65f,()=>Open("identity"),true);
                    Spot("MemoryTimeline","事件关系板",.69f,.65f,()=>Open("timeline"),true);Spot("MemoryRestore","接续画中动作",.54f,.80f,()=>Open("memoryrestore"));
                    Spot("MemoryGate","入口残阙",.09f,.55f,()=>Open("secret"));break;
            }
        }
        internal void OpenMain()
        {
            if(chapter==1)Open(State.done[2]?"cows":"water");
            if(chapter==2)Open(!State.done[0]?"smoke":!State.done[2]?"vase":!State.done[3]?"rubbing":!State.done[4]?"seats":!State.done[5]?"vessels":"banquet");
            if(chapter==3)Open("roadclue");if(chapter==4)Open("gods");
            if(chapter==5)Open(!State.done[0]?"identity":!State.done[1]?"timeline":"memoryrestore");
        }


        private void RenderJournal()
        {
            RectTransform list;U.Scroll(content,"证据列表",0,0,560,650,out list);int count=0;
            for(int i=0;i<ChapterContent.evidence.Length;i++){int id=i;if(State.seen[i]){if(!U.Baking)ReforgeSharedView.EnsureEvidenceRow(list,i);U.Button(list,"Evidence"+i,ChapterContent.evidence[i].title,0,count*85,530,70,()=>Open("evidence",id));count++;}}
            list.sizeDelta=new Vector2(560,Mathf.Max(650,count*85));
            U.Text(content,"手记提示",count==0?"手记还没有线索。\n\n走近画中的物件，看看它们的纹样、痕迹和状态。":"已调查的原始信息都保留在这里。\n\n你可以返回现场，也可以并排对照关键材料。",620,35,1050,150,31,U.Muted);
            U.Art(content,"手记主砖",art.mainBricks[chapter-1],650,230,1000,400);
        }
        private void RenderHint()
        {
            string[][] hints={
                new[]{"先对照四块固定古渠，观察三岔口会把水分到哪里。试水后沿着水迹找断口，不要只盯着出口。","水轮需要足流，先截住下方多余分支。启动后手动锁卡扣，再改上排画片和支闸，让水去右下泄水沟。","泉水由丙一向上，经乙一进入中段。先关两道分水闸，让中段向右带动水轮；锁卡扣后，让乙三改向上、下分流，接好上排旧渠与丙三向右的泄水通路，只开东闸、关西闸。排水后关东闸，单独向桑树供水可发现藏画。"},
                new[]{"观察烟迹停止的位置，旋转烟道接头。壶底两圈纹样各有一个固定对位刻记。","旧签有浅刻，先覆薄纸、用冷炭拓字。每组谜句前句辨人，后句辨菜；席位由菜肴决定。","观察长柄木具、缚绳信筒与多弦木琴的用途，再对照拓片里的意象。辨清每桌菜肴后，每个空位只放一位来客。接通左下入口和右上烟囱，壶内圈向右、外圈向左；杯盘炉归位后，置盘、举杯、奏乐。"},
                new[]{"先在路口观察，再对照手记。正确道路要与当前证据相符，声音也有可视来源。","图上山口是V形双峰，水磨是木轮声。足迹要比较右后蹄缺口；渡口必须同时满足西岸、两烽之间。","六处主路依次为右、中、左、左、右、左。第四处右侧鹿蹄是彩蛋支路，可探索后返回。"},
                new[]{"校准北向后再看四方。圆形端点为尾，尖形端点为首，拓片也要对北。","东青龙、西白虎、南朱雀、北玄武。朝向则需要读取各廊星轨，不能只凭名字判断。","北在屏幕右侧。上白虎、右玄武、下青龙、左朱雀。龙首向右，鸟首向下，虎首向左，玄武整体首端向上，再验算星盘。"},
                new[]{"先从空地调查车驾和三个人的位置。乘车者在车内，御者在马前，随行者在车后。","把木板拖到车轮下，再把三个人移到车后。走到车后，一起推车。","窄桥共有七处缺口。每一块木板都要落在桥面对应位置，七块全部铺好后车马才能通过。抵达宅院后，交换九块残片完成拼图。"}
            };
            if (content.Find("地图说明") != null)
            {
                ShowChapterHint(hints[chapter-1][hintLevel]);
                return;
            }
            U.Text(content,"提示层级","提示 "+(hintLevel+1)+" / 3",65,35,1200,60,34,U.Rust,true);
            U.Text(content,"提示内容",hints[chapter-1][hintLevel],65,145,1570,300,34);
            U.Button(content,"NextHint",hintLevel<2?"再给一点提示":"回到第一层提示",65,515,600,75,()=>{hintLevel=(hintLevel+1)%3;RenderOverlay();});
        }
        private string PuzzleTitle()
        {
            switch(screen){case "water":return "画片与水路";case "cows":return "两牛合耕";case "smoke":return "烟道与风箱";case "vase":return "壶底夹层";case "rubbing":return "旧签上的谜句";case "seats":return "三位宾客";case "vessels":return "器物与用途";case "banquet":return "让宴席开始";case "drums":return "舞台的鼓点";case "roadclue":return State.node<6?RoadNames[State.node]:"柳泉驿";case "roadmap":return "残图与驿路";case "gods":return "四神星盘";case "stars":return ReforgeRules.Gods[detail]+"廊";case "identity":return "归来的人是谁";case "timeline":return "两条生活线";case "memoryrestore":return "让画中人重逢";case "memoryscene":return new[]{"车马归途","内院送信","厅堂家宴"}[detail];case "evidence":return ChapterContent.evidence[detail].title;case "dialogue":return ChapterContent.speaker;default:return "调查近景";}
        }
    }
}
