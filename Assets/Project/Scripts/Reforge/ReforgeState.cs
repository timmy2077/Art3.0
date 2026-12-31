using System;
using System.Collections.Generic;

namespace DustBricks.Reforge
{
    [Serializable]
    public sealed class ReforgeState
    {
        public int version = 1;
        public int chapter;
        public int node;
        public int moves;
        public int mistakes;
        public int[] values = new int[80];
        public bool[] seen = new bool[96];
        public bool[] done = new bool[24];
        public bool egg;
        public bool complete;
    }

    public struct ReforgeResult
    {
        public bool changed;
        public bool success;
        public string message;
        public ReforgeResult(bool ok, string text, bool mutate = true)
        { changed = mutate; success = ok; message = text; }
    }

    public static class ReforgeRules
    {
        public const string KitchenPoem = "一犁春雨翻新垄，半笼晴云裹麦香。\n\n七弦声里知流水，一箸霜鳞别故江。\n\n马蹄踏尽长亭月，偏恋盘中琥珀方。";
        public static readonly int[] KitchenSeats = { 0, 2, 1 }; // left bread / middle fish / right braised pork
        public const int SmokeBoardStart = 16;
        public const int SmokeBoardCount = 15;
        public const int SmokeBlockedCell = 6;
        public const int SmokeBlockRevealed = 21;
        public const string SmokeBlockedMessage = "有一处管道堵塞，请换其他管道。";
        // Example route from the lower-left inlet to the upper-right chimney.
        public static readonly int[] SmokeSolution = { 1, 1, 2, 1, 3, 0, 2, 0, 3, 0, 3, 1, 1, 1, 0 };
        public static readonly int[] SmokeScreenshotLayout = { 3, 3, 2, 1, 0, 0, 2, 1, 0, 0, 1, 1, 1, 1, 0 };
        public static readonly string[] Titles = { "被打乱的春耕图", "一场未开的宴席", "驿路寻踪", "四方星室", "墓主出游图" };
        public static readonly string[] BrickIds = { "gengzhong", "paochu", "yishi", "sishen", "muzhu" };
        public static readonly string[] EggIds = { "farming_secret_caisang", "paochu_secret_baixi", "yishi_secret_shoulie", "sishen_secret_yuren", "muzhu_secret_fengque" };
        public static readonly string[] EggTitles = { "采桑图", "七盘舞杂技图", "狩猎图", "羽人神兽图", "凤阙图" };
        public static readonly int[] RoadCounts = { 3, 3, 3, 3, 3, 3 };
        public static readonly int[] RoadAnswers = { 2, 1, 0, 0, 2, 0 };
        public static readonly int[] GodPositions = { 2, 3, 0, 1 }; // screen top/right/bottom/left
        public static readonly int[] GodHeads = { 1, 2, 3, 0 }; // dragon/bird/tiger/tortoise, 0=screen up
        public static readonly string[] Gods = { "青龙", "朱雀", "白虎", "玄武" };
        public static readonly string[] People = { "景和", "阿宁", "驿使", "御者" };
        public static readonly int[][] StarPaths = {
            new[] { 0, 2, 1, 3 }, new[] { 0, 2, 4, 1, 3 },
            new[] { 0, 3, 2, 5 }, new[] { 0, 2, 5, 3, 6, 1 }
        };
        // A-I keypad paths used by the four outer-corridor prototypes.
        // Cells are row-major: A B C / D E F / G H I.
        public static readonly int[][] StarLetterPaths = {
            new[] { 7, 0, 5, 6, 1, 8 }, // 青龙：H → A → F → G → B → I
            new[] { 1, 2, 8, 6 }, // 朱雀：B → C → I → G
            new[] { 7, 1, 3, 0 }, // 白虎：H → B → D → A
            new[] { 3, 4, 7 } // 玄武：D → E → H
        };

        public static ReforgeState Create(int chapter)
        {
            if (chapter < 1 || chapter > 5) throw new ArgumentOutOfRangeException(nameof(chapter));
            var s = new ReforgeState { chapter = chapter };
            for (int i = 0; i < s.values.Length; i++) s.values[i] = -1;
            if (chapter == 1) { s.values[0] = 1; s.values[1] = 3; s.values[2] = 0; for (int i = 3; i < 7; i++) s.values[i] = 0; ReforgeWaterNetwork.Ensure(s); }
            if (chapter == 2) { s.values[0] = 1; s.values[1] = 0; s.values[2] = 2; s.values[3] = 2; s.values[4] = 0; s.values[11] = s.values[12] = 0; for(int i=0;i<SmokeBoardCount;i++)s.values[SmokeBoardStart+i]=SmokeScreenshotLayout[i]; }
            if (chapter == 3) { s.values[0] = s.values[1] = s.values[2] = 0; s.seen[0] = true; }
            if (chapter == 4) { s.values[0] = 3; for (int i = 5; i <= 8; i++) s.values[i] = 2; s.values[20] = 0; }
            if (chapter == 5) s.values[20] = 0;
            int[] pieces={1,2,0,3,5,4,7,8,6};for(int i=0;i<9;i++)s.values[50+i]=pieces[i];
            return s;
        }

        public static bool IsValid(ReforgeState s)
        {
            if (s == null || s.version != 1 || s.chapter < 1 || s.chapter > 5 || s.node < 0 || s.node > 6 ||
                s.values == null || s.values.Length != 80 || s.seen == null || s.seen.Length != 96 || s.done == null || s.done.Length != 24) return false;
            for (int i = 0; i < 80; i++) {
                if (s.values[i] < -1 || s.values[i] > 100) return false;
            }
            if (s.chapter <= 2) for (int i = 0; i < 3; i++) if (s.values[i] < 0 || s.values[i] > 3) return false;
            if (s.chapter == 2) for (int i = 0; i < SmokeBoardCount; i++) if (s.values[SmokeBoardStart+i] < 0 || s.values[SmokeBoardStart+i] > 3) return false;
            if(s.chapter==1&&s.values[ReforgeWaterNetwork.Schema]==ReforgeWaterNetwork.Revision){for(int i=0;i<ReforgeWaterNetwork.Count;i++)if(s.values[ReforgeWaterNetwork.Start+i]<0||s.values[ReforgeWaterNetwork.Start+i]>3)return false;for(int i=0;i<2;i++)if(s.values[ReforgeWaterNetwork.GateStart+i]<0||s.values[ReforgeWaterNetwork.GateStart+i]>1)return false;}
            if (s.chapter == 4 && (s.values[0] < 0 || s.values[0] > 3)) return false;
            return true;
        }

        public static int WaterDestination(int[] r)
        {
            // Three elbows occupy bottom-left, top-left and top-right cells.
            // Their visible ports use N/E/S/W=0/1/2/3 and rotate clockwise.
            if (r[0] != 3) return 0;
            if (r[1] == 2) return 3; // westward mulberry branch
            if (r[1] != 1) return 0;
            if (r[2] == 2) return 1; // south to field/wheel
            if (r[2] == 3) return 2; // north to drainage/chimney
            return 0;
        }

        public static bool SmokeSolved(int[] values)
        {
            return SmokeTrace.TryBuild(values,out _);
        }

        public static bool PositionsReady(ReforgeState s)
        {
            for (int i = 0; i < 4; i++) if (s.values[i + 1] != GodPositions[i]) return false;
            return true;
        }

        public static bool MainReady(ReforgeState s)
        {
            switch (s.chapter) {
                case 1: return s.done[3];
                case 2: return s.done[6];
                case 3: return s.node == 6;
                case 4: return s.done[6];
                case 5: return s.done[4];
                default: return false;
            }
        }

        public static int Progress(ReforgeState s)
        {
            if (s.complete) return 100;
            switch (s.chapter) {
                case 1: return (s.done[0] ? 25 : 0) + (s.done[2] ? 25 : 0) + (s.values[5] == 1 ? 15 : 0) + (s.values[6] == 1 ? 15 : 0) + (s.done[3] ? 15 : 0);
                case 2: return (s.done[0] ? 15 : 0) + (s.done[2] ? 15 : 0) + (s.done[3] ? 15 : 0) + (s.done[4] ? 20 : 0) + (s.done[5] ? 15 : 0) + (s.done[6] ? 15 : 0);
                case 3: return s.node * 15;
                case 4: int n = s.done[0] ? 10 : 0; for (int i = 0; i < 4; i++) { if (s.values[i + 1] == GodPositions[i]) n += 8; if (s.done[i + 1]) n += 10; } return n + (s.done[6] ? 13 : 0);
                case 5: return (s.done[0] ? 25 : 0) + (s.done[1] ? 25 : 0) + Math.Min(3, s.values[20]) * 15;
                default: return 0;
            }
        }

        public static ReforgeResult Apply(ReforgeState s, string action, int value = 0, int[] payload = null)
        {
            if (!IsValid(s)) return new ReforgeResult(false, "进度数据无法读取，请返回选关。", false);
            var result = Dispatch(s, action, value, payload);
            if (result.changed) s.moves++;
            return result;
        }

        private static ReforgeResult Dispatch(ReforgeState s, string action, int value, int[] payload)
        {
            if(action=="jigsaw.swap"){
                if(!MainReady(s))return No("先完成本关任务，取得最后一块残片。",false);
                int a=value/9,b=value%9;if(a<0||a>8||b<0||b>8)return No("拼图位置无效。",false);
                if(s.values[50]<0){int[] order={1,2,0,3,5,4,7,8,6};for(int i=0;i<9;i++)s.values[50+i]=order[i];}
                int swap=s.values[50+a];s.values[50+a]=s.values[50+b];s.values[50+b]=swap;s.done[20]=true;for(int i=0;i<9;i++)if(s.values[50+i]!=i)s.done[20]=false;
                return Ok(s.done[20]?"九块残片全部接续，画像砖复原。":"已交换两块残片。");
            }
            if (action == "inspect" && value >= 0 && value < s.seen.Length) { s.seen[value] = true; return Ok("已记入手记，可随时对照。"); }
            if (action == "finish")
            {
                if (!MainReady(s) || !s.done[20]) return No("请先完成任务并复原九宫格砖画。", false);
                s.complete = true;
                return Ok("画面恢复，主砖已收录。");
            }
            if (s.chapter == 1) return Farm(s, action, value);
            if (s.chapter == 2) return Kitchen(s, action, value);
            if (s.chapter == 3) return Road(s, action, value);
            if (s.chapter == 4) return Stars(s, action, value, payload);
            if (s.chapter == 5) return Memory(s, action, value, payload);
            return No("这里暂时没有变化。", false);
        }

        private static ReforgeResult Farm(ReforgeState s, string a, int v)
        {
            if(a=="flow.rotate"||a=="water.rotate"||a=="water.gate"||a=="water.latch"||a=="water.test")return ReforgeWaterNetwork.Act(s,a,v);
            if (a == "gate.toggle" && v >= 0 && v < 2) { s.values[3 + v] = 1 - s.values[3 + v]; return Ok(s.values[3 + v] == 1 ? "栏门打开。" : "栏门关闭。"); }
            if (a == "cow.return" && v >= 0 && v < 2) { s.values[5 + v] = 0; s.done[3] = false; return Ok("这头牛退回等候区，水路和其他进度保留。"); }
            if (a == "cow.send" && v >= 0 && v < 2) {
                if (!s.done[2]) return No("牛停在水边。先让通路中的水退去。", false);
                if (s.values[3 + v] != 1) return No("对应的栏门还关着。", false);
                if (v == 0 && s.values[6] == 1) return No("近处的黑牛挡住了窄道。可以让它先退回等候区。");
                s.values[5 + v] = 1; return Ok(v == 0 ? "白牛穿过近侧位置，来到里面的套犁处。" : "黑牛进入近侧位置。");
            }
            if (a == "plough.connect") {
                if (s.values[5] != 1 || s.values[6] != 1) return No("两处套犁位置还没有全部就绪。", false);
                s.done[3] = true; return Ok("轭与犁梁接续，农夫开始耕作。田野恢复了生机。");
            }
            if (a == "egg.collect") { if (!s.done[4]) return No("树后仍被枯枝遮住。对照固定古渠，把水单独引向桑树旧渠。", false); s.egg = true; return Ok("发现采桑图，已加入画像砖录。"); }
            return No("试着观察附近的渠口、栏门或卡扣。", false);
        }

        private static ReforgeResult Kitchen(ReforgeState s, string a, int v)
        {
            if (a == "smoke.rotate" && v >= 0 && v < SmokeBoardCount) {
                if(v==SmokeBlockedCell&&s.done[SmokeBlockRevealed])return No(SmokeBlockedMessage,false);
                int index=SmokeBoardStart+v;s.values[index]=(s.values[index]+1)%4;return Ok("烟道已转动，接通入口和烟囱后试火。");
            }
            if (a == "stove.fire") {
                bool firstTrial=!s.done[SmokeBlockRevealed];
                s.done[SmokeBlockRevealed]=true;
                if (!SmokeTrace.TryBuild(s.values,out _,out bool blocked)) return No(firstTrial||blocked?SmokeBlockedMessage:"烟还没有到达烟囱。沿烟迹检查没有接通的管口。");
                s.done[0] = s.done[1] = true; return Ok("烟顺利排出，炉火燃起。你取得一块可用的炭。");
            }
            if (a == "vase.inner" || a == "vase.outer") { int i = a == "vase.inner" ? 3 : 4; s.values[i] = (s.values[i] + 1) % 4; return Ok("壶底纹样转动，留意两圈接缝和壶身的定位刻记。"); }
            if (a == "vase.open") { if (s.values[3] != 1 || s.values[4] != 3) return No("纹样的两段仍未与定位刻记接续。"); s.done[2] = true; return Ok("底座打开，夹层里是一枚墨色磨淡、浅刻仍在的旧签。"); }
            if (a == "rubbing") {
                if (!s.done[2]) return No("先找到旧签。检查酒壶底座。", false);
                if (!s.done[1]) return No("刻痕仍在。需要薄纸与冷炭，才能把凹字轻拓下来。", false);
                s.done[3] = true; s.seen[5] = true; return Ok("薄纸覆签，炭色渐匀，三组谜句显现。对照人物与桌上菜肴安排坐席。");
            }
            if (a == "seat.set" && v >= 0 && v < 12 && v % 4 < 3) {
                int target=v/4,guest=v%4,previous=-1;
                for(int i=0;i<3;i++)if(s.values[5+i]==guest)previous=i;
                if(previous==target)return new ReforgeResult(true,"宾客仍在这个席位。",false);
                if(previous>=0)s.values[5+previous]=s.values[5+target];
                s.values[5+target]=guest;s.done[4]=false;
                return Ok("宾客已入席，对照拓片与桌上菜肴后验证。");
            }
            if (a == "seat.remove" && v >= 0 && v < 3) {
                for(int i=0;i<3;i++)if(s.values[5+i]==v)s.values[5+i]=-1;
                s.done[4]=false;return Ok("宾客已回到上方，可重新安排。");
            }
            if (a == "seat.check") {
                if (!s.done[3]) return No("先覆纸炭拓，辨清旧签上的谜句。", false);
                if (s.values[5] != KitchenSeats[0] || s.values[6] != KitchenSeats[1] || s.values[7] != KitchenSeats[2]) return No("尚有宾客未与喜爱的菜肴相合。再对照每组谜句中的人物与食物意象。");
                s.done[4] = true; return Ok("三位来客各归其席，画中的宴席渐渐恢复了生气。");
            }
            if (a == "vessel.set" && v >= 0 && v < 12) { s.values[8 + v / 4] = v % 4; s.done[5] = false; return Ok("器物已放置，留意器物用途与残画手势。"); }
            if (a == "vessel.check") {
                if (s.values[8] != 0 || s.values[9] != 1 || s.values[10] != 2) return No("其中有器物与用途不符。杯承饮、盘承食，炉需远离传菜位置。");
                s.done[5] = true; return Ok("器物归位，宴席已备。残画里还留着动作的先后关系。");
            }
            if (a == "banquet.beat" && v >= 0 && v < 3) {
                if (!s.done[0] || !s.done[4] || !s.done[5]) return No("炉火、座次与食器仍需就绪。", false);
                if (v != s.values[11]) { s.values[11] = 0; return No("动作接不上。侍者尚未置盘时，举杯和奏乐都在等候。"); }
                s.values[11]++; if (s.values[11] == 3) { s.done[6] = true; return Ok("置盘、举杯、奏乐接续，宴席真正开始了。"); }
                return Ok(v == 0 ? "侍者置盘。主人抬起了手。" : "主人举杯。乐师准备奏乐。");
            }
            if (a == "egg.drum" && v >= 0 && v < 2) {
                if (!s.done[6]) return No("舞台还在等候宴席开始。", false);
                int[] beats = { 0, 1, 0, 0, 1 }; int step = Math.Max(0, s.values[12]);
                if (v != beats[step]) { s.values[12] = 0; return No("节奏断开了。看舞台残纹里五个鼓点的顺序。"); }
                s.values[12] = step + 1;
                if (s.values[12] == beats.Length) { s.values[12] = 0; s.egg = true; return Ok("舞者接上了鼓点，暗格打开，发现七盘舞杂技图。"); }
                return Ok("鼓点接续。");
            }
            return No("观察器物的接缝、压痕和人物动作。", false);
        }

        private static ReforgeResult Road(ReforgeState s, string a, int v)
        {
            if (a == "road.revisit") { if (s.node < 4) return No("先走到沙地岔路。", false); s.values[3] = s.node; s.node = 3; return Ok("你重访沙地岔路，已完成的路段检查点保留。"); }
            if (a == "road.secret") { if (s.node != 3) return No("这里还没有鹿蹄支路。", false); s.values[0] = 1; return Ok("沿鹿蹄和树皮箭痕进入小径，石壁后露出砖画。"); }
            if (a == "road.collect") { if (s.values[0] != 1) return No("先找到藏在箭痕所指石壁后的砖画。", false); s.egg = true; s.values[0] = 0; return Ok("狩猎图已收录，回到沙地足迹；已完成的主路检查点保留。"); }
            if (a != "road.choose" || s.node >= 6 || v < 0 || v >= RoadCounts[s.node]) return No("先调查路边的线索，再选择道路。", false);
            if (v == RoadAnswers[s.node]) { s.node = s.node == 3 && s.values[3] >= 4 ? s.values[3] : s.node + 1; s.values[3] = -1; s.values[1] = 0; return Ok(s.node == 6 ? "封识与门牌相合。驿使抵达柳泉驿，信件交接完成。" : "道路与证据相符，驿使跟着你继续前行。"); }
            s.mistakes++; s.node = 0; s.values[0] = 0; s.values[1] = 0; s.values[2] = v; s.values[3] = -1;
            s.complete = false; s.done[20] = false;
            return new ReforgeResult(false, "");
        }

        private static ReforgeResult Stars(ReforgeState s, string a, int v, int[] path)
        {
            if (a == "north.rotate") { if (s.done[0]) return No("北向已经校准并锁定。", false); s.values[0] = (s.values[0] + 1) % 4; s.done[6] = false; return Ok("方位外圈转动。石梁上的北字始终指向同一条固定刻线。"); }
            if (a == "north.check") { if (s.values[0] != 1) return No("盘上的北向尚未与右侧石梁、固定刻线重合。"); s.done[0] = true; return Ok("北向校准。屏幕右侧为北，下方为东，左侧为南，上方为西。"); }
            if (a == "god.place" && v >= 0 && v < 16) {
                int slot = v / 4, animal = v % 4;
                for (int i = 1; i <= 4; i++) if (s.values[i] == animal) s.values[i] = -1;
                s.values[slot + 1] = animal; s.done[6] = false;
                return Ok(s.done[0] && GodPositions[slot] == animal ? Gods[animal] + "归位，对应外廊开启。朝向线索在外廊里。" : "画像已安放。可以对照方位字与残碑纹样。");
            }
            if (a == "god.turn" && v >= 0 && v < 4) { s.values[v + 5] = (s.values[v + 5] + 1) % 4; s.done[6] = false; return Ok("画像转动。以外框的尖形首端刻记判断整体朝向。"); }
            if (a == "star.path" && v >= 0 && v < 4) {
                if (v == 1 && !s.done[8]) return No("羽纹拓片尚未对齐，两枚定位孔应同时重合。", false);
                if (v == 3 && !s.done[9]) return No("先对齐残纹，补全被龟甲格线遮住的星点。", false);
                if (!Same(path, StarPaths[v])) return No("这条线与首尾端点或残纹没有完全对应。可以撤销后重连。");
                s.done[v + 1] = true; string[] dirs = { "右侧的北向", "下方的东方", "左侧的南向", "上方的西向" };
                return Ok("星轨接续，尖形首端指向" + dirs[v] + "。已记入手记。");
            }
            if (a == "star.letters" && v >= 0 && v < 4) {
                if (path == null || !Same(path, StarLetterPaths[v])) return No("字母路径与石砖线索不符。重新观察图案，再从圆端开始输入。", false);
                s.done[v + 1] = true;
                return Ok("九宫格字母顺序正确，星轨在石砖上闭合。已记入手记。");
            }
            if (a == "wing.overlay") { s.done[8] = true; return Ok("两枚定位孔重合，缺失羽纹与星轨显现。"); }
            if (a == "shell.overlay") { s.done[9] = true; return Ok("残纹叠合。封闭格纹属于龟甲，连续开放线属于蛇身。"); }
            if (a == "god.check") {
                if (!s.done[0] || !PositionsReady(s)) return No("方位与四神位置还没有全部对应。");
                // The outer galleries teach and validate the four directed star
                // trails.  Keep the central check as the chapter gate so the
                // player cannot bypass that reasoning by entering the correct
                // image rotations directly in the dial.
                for (int i = 0; i < 4; i++)
                    if (!s.done[i + 1]) return No("四方星廊还有未接通的星轨。先完成每一廊的连线，再回来验算中央星盘。");
                for (int i = 0; i < 4; i++) if (s.values[i + 5] != GodHeads[i]) return No("环形星轨仍有断口。检查圆尾端、尖首端和北向刻记。");
                s.done[6] = true; return Ok("青龙、玄武、白虎、朱雀的星轨闭合，中央内门开启。");
            }
            if (a == "egg.flip") { s.values[20] = s.values[20] == 1 ? 0 : 1; return Ok(s.values[20] == 1 ? "拓片翻到装饰面，羽翼和鹿角纹样浮现。" : "拓片翻回星轨面。"); }
            if (a == "egg.overlay") { if (!PositionsReady(s) || s.values[20] != 1) return No("墙面残纹与这一面不符，看看拓片背面的装饰。", false); s.egg = true; return Ok("羽人面对神兽的图像完整显现，壁龛开启。"); }
            return No("圆端为尾，尖端为首，先将拓片对齐北向。", false);
        }

        public static bool TimelineValid(int[] levels)
        {
            if (levels == null || levels.Length != 5) return false;
            foreach (int n in levels) if (n < 0 || n > 3) return false;
            return levels[0] < levels[3] && levels[1] < levels[2] && levels[1] < levels[3] && levels[2] < levels[4] && levels[3] < levels[4];
        }

        private static ReforgeResult Memory(ReforgeState s, string a, int v, int[] path)
        {
            if (a == "identity.set" && v >= 0 && v < 16) { s.values[v / 4] = v % 4; s.done[0] = false; return Ok("身份假设已记录，可以将人物细节与家书、席位对照。"); }
            if (a == "identity.check") {
                for (int i = 0; i < 4; i++) if (s.values[i] != i) return No("姓名、衣纹或动作尚有矛盾。可并排查看家书与人物细节。");
                s.done[0] = true; return Ok("景和、阿宁、驿使与御者的身份相互印证。");
            }
            if (a == "event.set" && v >= 0 && v < 20) { s.values[10 + v / 4] = v % 4; s.done[1] = false; return Ok("事件放入这一阶段。同一阶段允许同时发生的事件。"); }
            if (a == "event.check") {
                int[] levels = new int[5]; Array.Copy(s.values, 10, levels, 0, 5);
                if (!TimelineValid(levels)) return No("仍有先后矛盾。信到后才备宴，归来与备宴均须在开宴之前；车行与备宴可以并行。");
                s.done[1] = true; return Ok("两条生活线汇于家宴。所有有证据的先后关系都成立了。");
            }
            if (a == "scene.place" && v >= 0 && v < 24) { int slot = v / 4; s.values[30 + slot] = v % 4; return Ok("人物回到残画，可以观察手势与物件是否接续。"); }
            if (a == "scene.check") {
                if (!s.done[0] || !s.done[1]) return No("先让身份和事件关系得到证据支持。", false);
                int stage = Math.Max(0, s.values[20]); if (stage >= 3) return Ok("家宴已经完整恢复。");
                int[][] correct = { new[] { 3, 0 }, new[] { 2, 1 }, new[] { 0, 1 } };
                if (s.values[30 + stage * 2] != correct[stage][0] || s.values[31 + stage * 2] != correct[stage][1]) return No("残画手势与人物尚未接上。看看缰绳、递信动作或主人席。");
                s.done[2 + stage] = true; s.values[20] = stage + 1;
                string[] restored = { "御者执缰，主人乘车，车轮重新转动。", "驿使递出家书，阿宁伸手接过，内院恢复了声音。", "景和入席，阿宁相对而坐。一场家宴终于完整重现。" };
                return Ok(restored[stage]);
            }
            if (a == "egg.fragments") {
                if (!Same(path, new[] { 2, 0, 1 })) return No("屋檐、立柱和中央凤鸟的接缝还不连续。");
                s.egg = true; return Ok("门阙构图完整，侧壁展示龛打开，凤阙图已收录。");
            }
            return No("把不同画面中同一人物和物件的变化联系起来。", false);
        }

        private static bool Same(int[] a, int[] b)
        { if (a == null || b == null || a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
        private static ReforgeResult Ok(string text) => new ReforgeResult(true, text);
        private static ReforgeResult No(string text, bool changed = true) => new ReforgeResult(false, text, changed);
    }
}
