using System;
using UnityEngine;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private static readonly string[] StarLetters = { "A", "B", "C", "D", "E", "F", "G", "H", "I" };
        private static readonly string[] StarPuzzleTitles = { "青龙 · 北斗七星", "朱雀 · 羽纹字阵", "白虎 · 断角管阵", "玄武 · 叠层残碑" };
        private static readonly string[] StarPuzzleInstructions = {
            "辨认北斗的斗身与斗柄，从圆端沿星线走到尖端。",
            "把羽纹的三段方向对齐，再从图案留下的字母路径开始。",
            "先拼出两只角和腹部的连续管路，排除断口后输入路线。",
            "对齐上下两层龟甲残片，找出没有被遮住的连续裂纹。"
        };
        private bool referenceScreenshotVisible;

        private void RenderStarLetterPuzzle()
        {
            int animal = detail;
            int slot = Array.IndexOf(ReforgeRules.GodPositions, animal);
            if (animal < 0 || animal > 3) animal = 0;
            if (!State.done[0] || State.values[slot + 1] != animal)
            {
                U.Text(content, "外廊尚闭", "先校准北向，并将这块画像安放到对应方位，外廊才会开启。", 80, 80, 1500, 200, 36);
                U.Button(content, "GoDial", "查看中央星盘", 80, 400, 700, 80, () => Open("gods"), true);
                return;
            }

            if ((animal == 1 && !State.done[8]) || (animal == 3 && !State.done[9]))
            {
                U.Text(content, "叠图前置", animal == 1 ? "先把羽纹拓片的两枚定位孔对齐，字阵才会显现。" : "先把龟甲封闭格纹与蛇身开放线叠合，找出没有被遮住的字阵。", 0, 0, 1100, 90, 29);
                OverlayTask(new Vector2(650, 300), new Vector2(80, 350), () => Act(animal == 1 ? "wing.overlay" : "shell.overlay"), "拖动拓片，使两孔同时重合。", art.gods[animal]);
                U.Text(content, "右侧提示", "叠合完成后，点击右下角返回中央，再次进入本外廊输入字母。", 1180, 70, 480, 130, 27, U.Ink);
                return;
            }

            U.Text(content, "星轨关卡标题", StarPuzzleTitles[animal], 0, 0, 1100, 48, 31, U.Ink, true);
            U.Text(content, "星轨关卡说明", StarPuzzleInstructions[animal] + "\n按顺序点击右侧 A–I，最后点击“确定验证”。", 0, 52, 1100, 70, 25, U.Muted);
            DrawStarLetterClue(animal);
            if (referenceScreenshotVisible) DrawReferenceGridOverlay(animal);
            else DrawStarLetterGrid(animal);
            Aside(UIContent.chapters[3].evidence[animal + 3].body, "查看对应残纹", () => Observe(animal + 3));
            U.Button(content, "StarReturn", "回到中央转动画像", 1180, 705, 505, 65, () => Open("gods"));
        }

        private void DrawStarLetterGrid(int animal)
        {
            const float left = 1250, top = 160, cell = 125, size = 104;
            U.Text(content, "字母九宫格", "按线索输入顺序", left, 72, 430, 42, 27, U.Ink, true, TextAnchor.MiddleCenter);
            U.Panel(content, "字阵底板", left - 16, top - 16, cell * 3 + 32, cell * 3 + 32, U.Paper);
            U.Outline(content, left - 16, top - 16, cell * 3 + 32, cell * 3 + 32, U.LineColor, 3);
            for (int i = 0; i < StarLetters.Length; i++)
            {
                int index = i;
                int row = i / 3, column = i % 3;
                float x = left + column * cell, y = top + row * cell;
                bool picked = ContainsTrace(index);
                string label = picked ? (TraceOrder(index) + "\n" + StarLetters[i]) : StarLetters[i];
                var button = U.Button(content, "StarNode" + i, label, x, y, size, size, () => LetterPick(index), picked, 25);
                button.image.sprite = art.parchment;
                button.image.type = Image.Type.Sliced;
                button.image.color = picked ? new Color(.70f, .39f, .22f) : Color.white;
                button.transition = Selectable.Transition.None;
                U.Outline(content, x, y, size, size, picked ? U.Rust : U.Ink, picked ? 5 : 2);
            }
            string entered = "";
            for (int i = 0; i < trace.Count; i++) entered += (i > 0 ? " → " : "") + StarLetters[Mathf.Clamp(trace[i], 0, 8)];
            U.Text(content, "已输入顺序", string.IsNullOrEmpty(entered) ? "尚未输入" : entered, left - 5, top + cell * 3 + 24, 390, 55, 22, U.Rust, true, TextAnchor.MiddleCenter);
            U.Button(content, "StarUndo", "撤销一点", left - 10, 600, 180, 58, () => { if (trace.Count > 0) trace.RemoveAt(trace.Count - 1); RenderOverlay(); });
            U.Button(content, "StarReset", "重新输入", left + 190, 600, 180, 58, () => { trace.Clear(); RenderOverlay(); });
            U.Button(content, "StarCheck", "确定验证", left - 10, 680, 550, 70, () => Act("star.letters", animal, trace.ToArray()), true, 29);
        }

        private void DrawReferenceGridOverlay(int animal)
        {
            // The source screenshot is 1920x1080 and is displayed inside the
            // clue board at (48,216) with size 1054x535. These invisible cells
            // sit on top of the pictured A-I keypad, so the image remains an
            // exact visual reference while the game receives real clicks.
            const float originX = 850, originY = 360, cell = 74;
            Vector2[] centres = new Vector2[9];
            for (int i = 0; i < 9; i++)
            {
                int row = i / 3, col = i % 3;
                centres[i] = new Vector2(originX + col * cell, originY + row * 82);
                int index = i;
                var rect = U.Rect(content, "ReferenceCell" + i, centres[i].x - 30, centres[i].y - 30, 60, 60);
                var image = U.Component<Image>(rect.gameObject); image.color = new Color(1, 1, 1, 0); image.raycastTarget = true;
                var button = U.Component<Button>(rect.gameObject); button.targetGraphic = image; button.transition = Selectable.Transition.None; button.onClick.RemoveAllListeners(); button.onClick.AddListener(() => LetterPick(index));
            }
            for (int i = 1; i < trace.Count; i++) U.Line(content, centres[trace[i - 1]], centres[trace[i]], U.Rust, 7, "ReferenceTrace" + i);
            string entered = "";
            for (int i = 0; i < trace.Count; i++) entered += (i > 0 ? " → " : "") + StarLetters[Mathf.Clamp(trace[i], 0, 8)];
            U.Text(content, "参考图输入状态", string.IsNullOrEmpty(entered) ? "点击截图中的 A–I" : "已输入：" + entered, 1180, 210, 505, 55, 24, U.Rust, true);
            U.Button(content, "StarUndo", "撤销一点", 1180, 300, 240, 58, () => { if (trace.Count > 0) trace.RemoveAt(trace.Count - 1); RenderOverlay(); });
            U.Button(content, "StarReset", "重新输入", 1445, 300, 240, 58, () => { trace.Clear(); RenderOverlay(); });
            U.Button(content, "StarCheck", "确定验证", 1180, 390, 505, 70, () => Act("star.letters", animal, trace.ToArray()), true, 29);
        }

        private void LetterPick(int index)
        {
            if (ContainsTrace(index)) { Toast("这个字母已经输入过了。"); return; }
            trace.Add(index);
            RenderOverlay();
        }

        private bool ContainsTrace(int index)
        {
            for (int i = 0; i < trace.Count; i++) if (trace[i] == index) return true;
            return false;
        }

        private int TraceOrder(int index)
        {
            for (int i = 0; i < trace.Count; i++) if (trace[i] == index) return i + 1;
            return 0;
        }

        private void DrawStarLetterClue(int animal)
        {
            const float left = 30, top = 150, width = 1090, height = 620;
            var board = U.Panel(content, "石砖线索底板", left, top, width, height, U.Paper);
            U.Outline(content, left, top, width, height, U.LineColor, 3);
            U.Text(content, "线索题签", new[] { "北斗斗身与斗柄", "羽纹残页", "两角管路", "龟甲叠层" }[animal], left + 32, top + 22, 500, 40, 25, U.Rust, true);
            referenceScreenshotVisible = DrawReferenceScreenshot(board.transform, animal);
            if (!referenceScreenshotVisible)
            {
                if (animal == 0) DrawBigDipperClue(board.transform);
                else if (animal == 1) DrawFeatherClue(board.transform);
                else if (animal == 2) DrawPipeClue(board.transform);
                else DrawShellClue(board.transform);
            }
        }

        private bool DrawReferenceScreenshot(Transform parent, int animal)
        {
            string[] files = { "125543", "125109", "125206", "125616" };
            Texture2D texture = Resources.Load<Texture2D>("Reforge/Art/HerTreesReference/" + files[Mathf.Clamp(animal, 0, 3)]);
            if (texture == null) return false;
            var rect = U.Rect(parent, "原图关卡截图", 18, 66, 1054, 535);
            var image = U.Component<RawImage>(rect.gameObject);
            image.texture = texture;
            image.color = Color.white;
            image.raycastTarget = false;
            return true;
        }

        private void DrawBigDipperClue(Transform parent)
        {
            Vector2[] p = { new Vector2(190, 225), new Vector2(360, 170), new Vector2(500, 255), new Vector2(325, 350), new Vector2(600, 405), new Vector2(790, 455), new Vector2(965, 405) };
            for (int i = 0; i < p.Length - 1; i++) U.Line(parent, p[i], p[i + 1], U.Ink, 6, "北斗连线" + i);
            for (int i = 0; i < p.Length; i++) { U.Ring(parent, p[i], i == 0 ? 26 : 17, i == 0 ? U.Rust : U.Ink, 4); U.Text(parent, "北斗星名" + i, new[] { "天枢", "天璇", "天玑", "天权", "玉衡", "开阳", "摇光" }[i], p[i].x - 30, p[i].y + 28, 60, 25, 17, U.Ink, true, TextAnchor.MiddleCenter); }
            U.Text(parent, "圆端", "圆端 · 起", 95, 475, 150, 30, 21, U.Rust, true); U.Text(parent, "尖端", "尖端 · 终", 870, 475, 150, 30, 21, U.Rust, true);
        }

        private void DrawFeatherClue(Transform parent)
        {
            U.Text(parent, "羽纹说明", "三片羽叶的脉络必须首尾相接。叶柄指向下一片，缺口处留下字母。", 100, 95, 860, 70, 28, U.Ink);
            for (int i = 0; i < 3; i++)
            {
                float x = 190 + i * 285;
                U.Line(parent, new Vector2(x, 390), new Vector2(x + 150, 190), U.Ink, 8, "羽纹主脉" + i);
                for (int j = 0; j < 4; j++) { float y = 350 - j * 42; U.Line(parent, new Vector2(x + 35, y), new Vector2(x + 120, y - 35), U.LineColor, 5, "羽纹支脉" + i + "_" + j); }
                U.Text(parent, "羽片字" + i, new[] { "起", "接", "终" }[i], x + 35, 435, 80, 40, 25, U.Rust, true, TextAnchor.MiddleCenter);
            }
        }

        private void DrawPipeClue(Transform parent)
        {
            U.Text(parent, "管阵说明", "把两只角、脊梁和腹部接成一条完整管路。断口朝外的部件不能成为中间段。", 90, 95, 900, 75, 28, U.Ink);
            U.Outline(parent, 170, 235, 760, 170, U.Ink, 5);
            U.Line(parent, new Vector2(210, 320), new Vector2(420, 320), U.Ink, 24, "管路左");
            U.Line(parent, new Vector2(420, 320), new Vector2(520, 240), U.Ink, 24, "管路折");
            U.Line(parent, new Vector2(520, 240), new Vector2(690, 320), U.Ink, 24, "管路中");
            U.Line(parent, new Vector2(690, 320), new Vector2(880, 320), U.Ink, 24, "管路右");
            U.Ring(parent, new Vector2(210, 320), 16, U.Rust, 4); U.Ring(parent, new Vector2(880, 320), 16, U.Rust, 4);
            U.Text(parent, "管阵提示", "圆口是入口，尖口是出口。先看连续性，再看方向。", 250, 470, 650, 40, 25, U.Rust, true, TextAnchor.MiddleCenter);
        }

        private void DrawShellClue(Transform parent)
        {
            U.Text(parent, "叠层说明", "上层残碑遮住了三处裂纹。让龟甲闭合格线与底层蛇身开放线重合，剩下的裂纹就是输入路径。", 80, 88, 940, 85, 27, U.Ink);
            U.Outline(parent, 210, 230, 650, 280, U.Ink, 5);
            for (int i = 0; i < 4; i++) U.Line(parent, new Vector2(250 + i * 150, 250), new Vector2(300 + i * 150, 480), U.LineColor, 4, "龟甲竖纹" + i);
            for (int i = 0; i < 3; i++) U.Line(parent, new Vector2(230, 300 + i * 75), new Vector2(830, 320 + i * 75), U.LineColor, 4, "龟甲横纹" + i);
            U.Line(parent, new Vector2(260, 465), new Vector2(430, 365), U.Rust, 7, "蛇身裂纹甲"); U.Line(parent, new Vector2(430, 365), new Vector2(600, 450), U.Rust, 7, "蛇身裂纹乙"); U.Line(parent, new Vector2(600, 450), new Vector2(790, 280), U.Rust, 7, "蛇身裂纹丙");
            U.Text(parent, "叠合结果", "只保留赤色开放裂纹", 330, 545, 420, 35, 24, U.Rust, true, TextAnchor.MiddleCenter);
        }
    }
}
