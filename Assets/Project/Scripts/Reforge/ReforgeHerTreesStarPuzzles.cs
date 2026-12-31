using System;
using UnityEngine;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private int herTreesAnimal = -1;
        private int[] herTreesSlots = Array.Empty<int>();
        private int[] herTreesTurns = Array.Empty<int>();

        private static readonly Color WhiteTigerStroke = new Color(.83f, .85f, .85f);
        private Action clearGalleryError;

        private bool BindGalleryLetterGrid(int animal)
        {
            var panel = overlay.Find("内容");
            var grid = panel == null ? null : panel.Find("九宫") as RectTransform;
            var verify = panel == null ? null : panel.Find("StarCheck")?.GetComponent<Button>();
            if (grid == null || verify == null) return false;

            int slot = Array.IndexOf(ReforgeRules.GodPositions, animal);
            if (slot < 0 || !State.done[0] || State.values[slot + 1] != animal) return false;

            foreach (Transform child in overlay) child.gameObject.SetActive(
                child == panel || child.name == "全屏底图" || child.name == "全屏底图 (1)" ||
                child.name == "近景标题" || child.name == "CloseOverlay");
            foreach (Transform child in panel) child.gameObject.SetActive(
                child == grid || child == verify.transform || child.name == "左" || child.name == "右" ||
                (animal == 0 && child.name.Length == 1 && child.name[0] >= '1' && child.name[0] <= '9') ||
                ((animal == 1 || animal == 3) && (child.name == "1" || child.name == "2")) ||
                (animal == 3 && child.name == "甲"));
            BindGalleryDragTargets(animal, panel);

            var back = overlay.Find("CloseOverlay").GetComponent<Button>();
            back.onClick.RemoveAllListeners();
            back.onClick.AddListener(Close);
            var label = verify.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = "核对星轨";
            }
            Image letters = grid.GetComponent<Image>();
            if (letters == null) return false;
            letters.raycastTarget = false;
            var arrow = panel.Find("箭头");
            if (arrow != null && arrow.TryGetComponent<Image>(out var arrowImage))
                arrowImage.raycastTarget = false;
            var ink = WhiteTigerLayer(grid, "白虎星轨连线");
            ink.SetAsFirstSibling();

            Vector2[] nodes = new Vector2[9];
            float[] columns = { .166f, .49f, .82f };
            float[] rows = { .83f, .49f, .15f };
            bool verified = State.done[animal + 1];
            bool showingError = false;
            if (arrow != null) arrow.gameObject.SetActive(verified);
            if (verified && trace.Count == 0) trace.AddRange(ReforgeRules.StarLetterPaths[animal]);
            for (int i = 0; i < nodes.Length; i++)
            {
                int index = i;
                nodes[i] = new Vector2(columns[i % 3], rows[i / 3]);
                string name = "StarNode" + i;
                var key = grid.Find(name) as RectTransform;
                if (key == null)
                {
                    key = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button))
                        .GetComponent<RectTransform>();
                    key.SetParent(grid, false);
                    key.anchorMin = nodes[i] - new Vector2(.14f, .14f);
                    key.anchorMax = nodes[i] + new Vector2(.14f, .14f);
                    key.offsetMin = key.offsetMax = Vector2.zero;
                }
                nodes[i] = (key.anchorMin + key.anchorMax) * .5f;
                var hit = key.GetComponent<Image>();
                hit.color = Color.clear;
                var glow = key.Find("LetterGlow") as RectTransform;
                if (glow == null)
                {
                    glow = new GameObject("LetterGlow", typeof(RectTransform), typeof(RawImage))
                        .GetComponent<RectTransform>();
                    glow.SetParent(key, false);
                    glow.anchorMin = Vector2.zero;
                    glow.anchorMax = Vector2.one;
                    glow.offsetMin = glow.offsetMax = Vector2.zero;
                    glow.SetAsFirstSibling();
                    var glowImage = glow.GetComponent<RawImage>();
                    glowImage.texture = Resources.Load<Texture2D>("Reforge/Art/HerTreesGenerated/Letters/letter-glow");
                    if (glowImage.texture == null) glowImage.texture = CreateGalleryGlowTexture();
                    glowImage.raycastTarget = false;
                }
                glow.gameObject.SetActive(ContainsGalleryTrace(index));
                var button = key.GetComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() =>
                {
                    if (showingError) return;
                    if (ContainsGalleryTrace(index))
                    {
                        trace.Remove(index);
                        verified = false;
                        if (arrow != null) arrow.gameObject.SetActive(false);
                        RenderOverlay();
                        return;
                    }
                    if (verified) trace.Clear();
                    verified = false;
                    if (arrow != null) arrow.gameObject.SetActive(false);
                    if (trace.Count < 9) trace.Add(index);
                    RenderOverlay();
                });
            }
            verify.onClick.RemoveAllListeners();
            verify.onClick.AddListener(() =>
            {
                if (showingError) return;
                verified = Act("star.letters", animal, trace.ToArray(), false).success;
                if (arrow != null) arrow.gameObject.SetActive(verified);
                if (verified)
                {
                    DrawWhiteTigerTrace(ink, nodes, true);
                    return;
                }
                showingError = true;
                trace.Clear();
                ClearGalleryGlow(grid);
                DrawWhiteTigerTrace(ink, nodes, false);
                Color normalColor = letters.color;
                letters.color = new Color(U.Rust.r, U.Rust.g, U.Rust.b, normalColor.a);
                clearGalleryError = () =>
                {
                    if (letters != null) letters.color = normalColor;
                    showingError = false;
                };
                StartCoroutine(ClearWrongGalleryTrace(ink, nodes, clearGalleryError));
            });
            DrawWhiteTigerTrace(ink, nodes, verified);
            return true;
        }

        private void BindGalleryDragTargets(int animal, Transform panel)
        {
            string[] names;
            if (animal == 0) names = new[] { "StarNode3", "StarNode4", "StarNode6", "StarNode7", "StarNode8", "4", "5", "7", "8", "9" };
            else if (animal == 1) names = new[] { "2" };
            else if (animal == 2) names = new[] { "左", "右" };
            else names = new[] { "1", "2" };

            foreach (string name in names)
            {
                Transform target = panel.Find(name) ?? overlay.Find(name);
                if (target == null) continue;
                if (target.GetComponent<ReforgePrefabDrag>() == null)
                    target.gameObject.AddComponent<ReforgePrefabDrag>();
                target.gameObject.SetActive(true);
            }
        }

        private bool ContainsGalleryTrace(int index)
        {
            for (int i = 0; i < trace.Count; i++)
                if (trace[i] == index) return true;
            return false;
        }

        private static void ClearGalleryGlow(Transform grid)
        {
            for (int i = 0; i < 9; i++)
            {
                Transform key = grid.Find("StarNode" + i);
                if (key == null) continue;
                var hit = key.GetComponent<Image>();
                if (hit != null) hit.color = Color.clear;
                Transform glow = key.Find("LetterGlow");
                if (glow != null) glow.gameObject.SetActive(false);
            }
        }

        private static Texture2D CreateGalleryGlowTexture()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f - size * .5f) / (size * .5f);
                    float dy = (y + .5f - size * .5f) / (size * .5f);
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = distance >= 1 ? 0 : Mathf.Pow(1 - distance, 2) * .8f;
                    pixels[y * size + x] = new Color(1, 1, 1, alpha);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private System.Collections.IEnumerator ClearWrongGalleryTrace(
            RectTransform ink, Vector2[] nodes, Action restore)
        {
            yield return new WaitForSecondsRealtime(1);
            if (clearGalleryError != restore) yield break;
            CancelGalleryError();
            trace.Clear();
            DrawWhiteTigerTrace(ink, nodes, false);
        }

        private void CancelGalleryError()
        {
            clearGalleryError?.Invoke();
            clearGalleryError = null;
        }

        private static RectTransform WhiteTigerLayer(RectTransform parent, string name)
        {
            if (parent.Find(name) is RectTransform existing) return existing;
            var layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            return layer;
        }

        private void DrawWhiteTigerTrace(RectTransform layer, Vector2[] nodes, bool verified)
        {
            foreach (Transform child in layer)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            Vector2 size = layer.rect.size;
            Vector2 Point(int i) => Vector2.Scale(nodes[trace[i]], size);
            for (int i = 1; i < trace.Count; i++)
                WhiteTigerLine(layer, Point(i - 1), Point(i));
            if (verified && trace.Count >= 2)
            {
                Vector2 tip = Point(trace.Count - 1);
                Vector2 back = (Point(trace.Count - 2) - tip).normalized;
                Vector2 side = new Vector2(-back.y, back.x);
                WhiteTigerLine(layer, tip, tip + back * 29 + side * 13);
                WhiteTigerLine(layer, tip, tip + back * 29 - side * 13);
            }
        }

        private static void WhiteTigerLine(RectTransform layer, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            if (delta.sqrMagnitude < .01f) return;
            var line = new GameObject("星轨线段", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)line.transform;
            rect.SetParent(layer, false);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = (start + end) * .5f;
            rect.sizeDelta = new Vector2(delta.magnitude, 6);
            rect.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            var image = line.GetComponent<Image>();
            image.color = WhiteTigerStroke;
            image.raycastTarget = false;
        }

        private void RenderHerTreesPiecePuzzle()
        {
            int animal = Mathf.Clamp(detail, 0, 3);
            int slot = Array.IndexOf(ReforgeRules.GodPositions, animal);
            if (!State.done[0] || State.values[slot + 1] != animal)
            {
                U.Text(content, "外廊尚闭", "先校准北向，并将这块画像安放到对应方位，外廊才会开启。", 80, 80, 1500, 200, 36);
                U.Button(content, "GoDial", "查看中央星盘", 80, 400, 700, 80, () => Open("gods"), true);
                return;
            }

            EnsureHerTreesState(animal);
            U.Text(content, "关卡标题", new[] { "青龙廊 · 星图拼接", "朱雀廊 · 羽纹拼接", "白虎廊 · 管路拼接", "玄武廊 · 残碑拼接" }[animal], 0, 0, 1100, 48, 31, U.Ink, true);
            U.Text(content, "关卡说明", "拖动线段到九宫格节点之间，点击线段旋转。让每个连接端点准确对齐，完成后点击确定验证。", 0, 50, 1100, 52, 24, U.Muted);
            DrawHerTreesBoard(animal);
            DrawHerTreesPieces(animal);
            DrawHerTreesControls(animal);
            Aside(UIContent.chapters[3].evidence[animal + 3].body, "查看对应残纹", () => Observe(animal + 3));
            U.Button(content, "StarReturn", "回到中央转动画像", 1180, 705, 505, 65, () => Open("gods"));
        }

        private void EnsureHerTreesState(int animal)
        {
            if (herTreesAnimal == animal && herTreesSlots.Length == ReforgeRules.StarLetterPaths[animal].Length - 1) return;
            herTreesAnimal = animal;
            int count = ReforgeRules.StarLetterPaths[animal].Length - 1;
            herTreesSlots = new int[count];
            herTreesTurns = new int[count];
            for (int i = 0; i < count; i++) herTreesSlots[i] = -1;
        }

        private Vector2 HerTreesNode(int cell)
        {
            int row = cell / 3, column = cell % 3;
            return new Vector2(145 + column * 300, 190 + row * 155);
        }

        private void DrawHerTreesBoard(int animal)
        {
            U.Panel(content, "拼接石砖底板", 30, 130, 1080, 610, U.Paper);
            U.Outline(content, 30, 130, 1080, 610, U.LineColor, 3);
            U.Text(content, "线索题签", new[] { "北斗斗身与斗柄", "羽纹三段接缝", "两角与腹部管路", "龟甲与蛇身裂纹" }[animal], 75, 155, 700, 35, 24, U.Rust, true);
            for (int i = 0; i < 9; i++)
            {
                Vector2 p = HerTreesNode(i);
                U.Ring(content, p, 28, U.Ink, 3);
                U.Text(content, "九宫字" + i, StarLetters[i], p.x - 26, p.y - 15, 52, 30, 22, U.Ink, true, TextAnchor.MiddleCenter);
            }
            for (int row = 0; row < 3; row++) U.Line(content, new Vector2(80, 190 + row * 155), new Vector2(930, 190 + row * 155), new Color(.49f, .34f, .20f, .12f), 2, "石砖横刻" + row);
            for (int column = 0; column < 3; column++) U.Line(content, new Vector2(145 + column * 300, 160), new Vector2(145 + column * 300, 625), new Color(.49f, .34f, .20f, .12f), 2, "石砖竖刻" + column);
            U.Text(content, "拼接提示", "每一段线都有两个连接端。连接端对上九宫格节点后会吸附，旋转到错误方向时不会通过验证。", 80, 650, 900, 52, 23, U.Muted);
        }

        private void DrawHerTreesPieces(int animal)
        {
            int[] path = ReforgeRules.StarLetterPaths[animal];
            for (int id = 0; id < path.Length - 1; id++)
            {
                Vector2 a = HerTreesNode(path[id]);
                Vector2 b = HerTreesNode(path[id + 1]);
                int displaySlot = herTreesSlots[id];
                if (displaySlot >= 0 && displaySlot < path.Length - 1)
                {
                    a = HerTreesNode(path[displaySlot]);
                    b = HerTreesNode(path[displaySlot + 1]);
                }
                Vector2 target = (a + b) * .5f;
                float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                float length = Vector2.Distance(a, b);
                bool placed = displaySlot >= 0;
                Vector2 position = placed ? target : new Vector2(95 + (id % 4) * 245, 690 + (id / 4) * 48);
                float rotation = placed ? angle + herTreesTurns[id] * 90 : herTreesTurns[id] * 90;
                var piece = U.Rect(content, "可拖动拼片" + id, position.x - length * .5f, position.y - 18, length, 36);
                piece.pivot = new Vector2(.5f, .5f); piece.anchoredPosition = position; piece.localEulerAngles = new Vector3(0, 0, rotation);
                var image = U.Component<Image>(piece.gameObject); image.color = new Color(1, 1, 1, 0); image.raycastTarget = true;
                var drag = U.Component<HerTreesStarPiece>(piece.gameObject); drag.game = this; drag.pieceId = id;
                U.Line(piece, new Vector2(-length * .5f + 18, 0), new Vector2(length * .5f - 18, 0), placed ? U.Rust : U.Ink, 14, "拼片线段" + id);
                U.Ring(piece, new Vector2(-length * .5f + 18, 0), 9, U.Ink, 3); U.Ring(piece, new Vector2(length * .5f - 18, 0), 9, U.Ink, 3);
            }
        }

        private void DrawHerTreesControls(int animal)
        {
            string entered = "";
            int[] path = ReforgeRules.StarLetterPaths[animal];
            bool ready = true;
            for (int i = 0; i < herTreesSlots.Length; i++)
            {
                if (herTreesSlots[i] != i) ready = false;
                entered += (i == 0 ? "" : " → ") + StarLetters[path[i]];
            }
            U.Text(content, "目标字母顺序", entered, 1180, 105, 505, 55, 25, U.Rust, true, TextAnchor.MiddleCenter);
            U.Text(content, "拼接状态", ready ? "所有拼片已归位，请确定验证" : "拖动拼片并对齐两个连接端", 1180, 180, 505, 55, 24, ready ? U.Rust : U.Muted, true, TextAnchor.MiddleCenter);
            U.Button(content, "HerTreesReset", "重置拼片", 1180, 300, 240, 58, ResetHerTreesPieces);
            U.Button(content, "HerTreesCheck", "确定验证", 1445, 300, 240, 58, () => CheckHerTreesPieces(animal), true, 27);
            U.Text(content, "拼片操作", "拖动线段改变位置。点击线段旋转 90°。只有连接端和九宫格节点同时对齐，才算完成。", 1180, 410, 505, 130, 25, U.Ink);
        }

        private void ResetHerTreesPieces()
        {
            for (int i = 0; i < herTreesSlots.Length; i++) { herTreesSlots[i] = -1; herTreesTurns[i] = 0; }
            RenderOverlay();
        }

        public void SnapHerTreesPiece(int pieceId, Vector2 position, float rotation)
        {
            if (pieceId < 0 || pieceId >= herTreesSlots.Length) return;
            int[] path = ReforgeRules.StarLetterPaths[herTreesAnimal];
            int nearest = -1; float distance = 100000;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 target = (HerTreesNode(path[i]) + HerTreesNode(path[i + 1])) * .5f;
                float d = Vector2.Distance(position, target);
                if (d < distance) { distance = d; nearest = i; }
            }
            if (distance > 150) { herTreesSlots[pieceId] = -1; RenderOverlay(); return; }
            herTreesSlots[pieceId] = nearest;
            RenderOverlay();
        }

        public void RotateHerTreesPiece(int pieceId, float rotation)
        {
            if (pieceId < 0 || pieceId >= herTreesTurns.Length) return;
            herTreesTurns[pieceId] = (herTreesTurns[pieceId] + 1) % 4;
            RenderOverlay();
        }

        private void CheckHerTreesPieces(int animal)
        {
            int[] path = ReforgeRules.StarLetterPaths[animal];
            for (int i = 0; i < herTreesSlots.Length; i++)
            {
                if (herTreesSlots[i] != i) { Toast("还有拼片没有对上连接点。"); return; }
                Vector2 a = HerTreesNode(path[i]), b = HerTreesNode(path[i + 1]);
                float expected = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                float actual = expected + herTreesTurns[i] * 90;
                if (Mathf.Abs(Mathf.DeltaAngle(actual, expected)) > 1) { Toast("有拼片方向反了，旋转后再验证。"); return; }
            }
            Act("star.letters", animal, path);
        }
    }
}
