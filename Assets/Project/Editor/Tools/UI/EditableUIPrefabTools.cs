using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>连接及验证可编辑 UI。不会在编译或启动时重建、覆盖已编辑的布局。</summary>
[InitializeOnLoad]
public static class EditableUIPrefabTools
{
    public const string Output = "Artifacts/EditableUI";
    public const string Folder = "Assets/Project/Resources/UI";
    // 迁移只允许手动执行；禁止在项目启动时自动修改资源。
    static EditableUIPrefabTools() { }
    private static void Poll()
    {
        string command = Output + "/command.txt";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(command)) return;
        string action = File.ReadAllText(command).Trim(); File.Delete(command);
        try
        {
            if (action == "install") Install();
            else if (action == "validate") Validate();
            else if (action == "status") File.WriteAllText(Output + "/status.txt", "scene=" + SceneManager.GetActiveScene().path);
        }
        catch (Exception e) { Directory.CreateDirectory(Output); File.WriteAllText(Output + "/error.txt", e.ToString()); Debug.LogException(e); }
    }
    private static void SetRef(UnityEngine.Object owner, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(owner); var p = so.FindProperty(field);
        if (p == null) throw new Exception(owner.name + " 缺少字段 " + field);
        p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static T Asset<T>(string name) where T : Component
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".prefab");
        if (root == null || root.GetComponent<T>() == null) throw new Exception("UI 预制体缺失：" + name);
        return root.GetComponent<T>();
    }
    private static void Backup(string path)
    {
        string copy = Output + "/Before/" + path; if (File.Exists(copy)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(copy)); File.Copy(path, copy);
    }
    /// <summary>替换嵌套界面时同时迁移其组件引用，避免对话/任务引用失效。</summary>
    private static void Replace(GameObject scope, GameObject oldRoot, GameObject replacement)
    {
        var map = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
        foreach (Transform old in oldRoot.GetComponentsInChildren<Transform>(true))
        {
            string path = AnimationUtility.CalculateTransformPath(old, oldRoot.transform);
            Transform next = path.Length == 0 ? replacement.transform : replacement.transform.Find(path);
            if (next == null) continue;
            map[old.gameObject] = next.gameObject;
            foreach (Component c in old.GetComponents<Component>())
            {
                if (c == null) continue;
                var same = next.GetComponents(c.GetType()); var previous = old.GetComponents(c.GetType());
                int index = Array.IndexOf(previous, c); if (index < same.Length) map[c] = same[index];
            }
        }
        foreach (MonoBehaviour owner in scope.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (owner == null || owner.GetType().Assembly != typeof(LevelBase).Assembly || owner.transform.IsChildOf(oldRoot.transform)) continue;
            bool changed = false;
            // 只操作业务脚本明确声明并序列化的 C# 字段，不遍历 Unity 原生属性。
            for (Type type = owner.GetType(); type != null && type.Assembly == typeof(LevelBase).Assembly; type = type.BaseType)
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (field.IsInitOnly || field.IsNotSerialized || (!field.IsPublic && !Attribute.IsDefined(field, typeof(SerializeField)))) continue;
                object current = field.GetValue(owner);
                if (current is UnityEngine.Object oldReference && map.TryGetValue(oldReference, out var newReference))
                { field.SetValue(owner, newReference); changed = true; }
                else if (current is Array values && typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType.GetElementType() ?? typeof(object)))
                {
                    var copy = (Array)values.Clone(); bool arrayChanged = false;
                    for (int i = 0; i < copy.Length; i++)
                        if (copy.GetValue(i) is UnityEngine.Object previous && map.TryGetValue(previous, out var next)) { copy.SetValue(next, i); arrayChanged = true; }
                    if (arrayChanged) { field.SetValue(owner, copy); changed = true; }
                }
            }
            if (changed) EditorUtility.SetDirty(owner);
        }
        replacement.name = oldRoot.name; replacement.transform.SetSiblingIndex(oldRoot.transform.GetSiblingIndex());
        replacement.SetActive(oldRoot.activeSelf); UnityEngine.Object.DestroyImmediate(oldRoot);
    }
    [MenuItem("Tools/尘封砖语/UI/接入可编辑界面预制体")]
    public static void Install()
    {
        Directory.CreateDirectory(Output);
        foreach (string levelName in new[] { "Level1", "Level2" })
        {
            string path = "Assets/Project/Prefabs/" + levelName + ".prefab"; Backup(path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var logic = root.GetComponentInChildren<LevelBase>(true);
                var asset = Asset<LevelUIView>(levelName == "Level1" ? "FarmingLevelUI" : "CookingLevelUI");
                SetRef(logic, "uiPrefab", asset);
                if (logic.GetComponentInChildren<LevelUIView>(true) == null)
                {
                    var ui = (GameObject)PrefabUtility.InstantiatePrefab(asset.gameObject, logic.transform);
                    ui.name = asset.name;
                }
                var task = root.GetComponentInChildren<TaskInfoPanel>(true);
                var taskAsset = Asset<TaskInfoPanel>(levelName + "TaskPanel");
                if (task != null && PrefabUtility.GetCorrespondingObjectFromSource(task) != taskAsset)
                {
                    var next = (GameObject)PrefabUtility.InstantiatePrefab(taskAsset.gameObject, task.transform.parent);
                    next.GetComponent<TaskInfoPanel>().taskStorage = task.taskStorage;
                    next.GetComponent<TaskInfoPanel>().congratulationsPanel = task.congratulationsPanel;
                    Replace(root, task.gameObject, next);
                }
                foreach (var old in root.GetComponentsInChildren<BrickRewardView>(true))
                {
                    if (old.cardTemplate != null) continue;
                    var next = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Resources/BrickRewardView.prefab"), old.transform.parent);
                    next.GetComponent<RectTransform>().sizeDelta = old.GetComponent<RectTransform>().sizeDelta;
                    next.GetComponent<BrickRewardView>().source = old.source;
                    next.GetComponent<BrickRewardView>().buildOnEnable = old.buildOnEnable;
                    Replace(root, old.gameObject, next);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        InstallScenes();
        AssetDatabase.SaveAssets();
        File.WriteAllText(Output + "/installed.txt", "PASS: Prefabs connected to Level1/Level2 and safe scene references.\n");
        Validate();
    }
    private static void InstallScenes()
    {
        var notes = new List<string>();
        foreach (string path in new[] { "Assets/Project/Scenes/Index.unity", "Assets/Project/Scenes/Select.unity", "Assets/Project/Scenes/Level1.unity", "Assets/Project/Scenes/Level2.unity" })
        {
            Scene scene = SceneManager.GetSceneByPath(path); bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty) { notes.Add("SKIP dirty scene (Resources fallback remains): " + path); continue; }
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                bool changed = false;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (var menu in root.GetComponentsInChildren<IndexMainMenu>(true))
                    {
                        SetRef(menu, "confirmationPrefab", Asset<NewGameConfirmationView>("NewGameConfirmation"));
                        foreach (var companion in menu.companions)
                        {
                            if (companion.portrait == null) continue;
                            Button b = companion.portrait.GetComponent<Button>();
                            if (b == null) b = companion.portrait.gameObject.AddComponent<Button>();
                            b.targetGraphic = companion.portrait; b.transition = Selectable.Transition.None;
                        }
                        changed = true;
                    }
                    foreach (var entrance in root.GetComponentsInChildren<LevelVideoEntrance>(true))
                    { SetRef(entrance, "overlayPrefab", Asset<VideoEntranceView>("VideoEntrance")); changed = true; }
                }
                if (changed) { Backup(path); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
                notes.Add("OK " + path);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        File.WriteAllLines(Output + "/scene-install.txt", notes);
    }
    private static object Call(object target, string method, params object[] args)
    {
        for (Type t = target.GetType(); t != null; t = t.BaseType)
        {
            var m = t.GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (m != null) return m.Invoke(target, args);
        }
        throw new MissingMethodException(target.GetType().Name, method);
    }
    private static void Require(bool condition, string message)
    { if (!condition) throw new Exception("FAIL " + message); }
    [MenuItem("Tools/尘封砖语/UI/验证可编辑预制体")]
    public static void Validate()
    {
        Directory.CreateDirectory(Output); var checks = new List<string>();
        var paths = AssetDatabase.FindAssets("t:Prefab", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath).ToList();
        paths.Add("Assets/Project/Resources/BrickRewardView.prefab"); paths.Add("Assets/Project/Resources/DebugUnlockPanel.prefab");
        foreach (string p in paths)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            Require(go != null && go.GetComponentsInChildren<RectTransform>(true).Length > 1, "真实控件层级 " + p);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "丢失脚本 " + p);
            checks.Add("PASS hierarchy " + p);
        }
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (string levelName in new[] { "Level1", "Level2" })
            {
                var root = PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/" + levelName + ".prefab");
                try
                {
                    var logic = root.GetComponentInChildren<LevelBase>(true); var ui = logic.GetComponentInChildren<LevelUIView>(true);
                    Require(ui != null && ui.pieces.Length == 9 && ui.pieceButtons.All(b => b != null) && ui.missingLabels.All(t => t != null), "拼图绑定 " + levelName);
                    Require(ui.notice != null && ui.entry != null && ui.story != null && ui.hint != null && ui.continueChapter != null, "关卡文本及按钮 " + levelName);
                    int count = ui.GetComponentsInChildren<RectTransform>(true).Length;
                    Vector2 customSize = new Vector2(907, 123); ui.notice.rectTransform.sizeDelta = customSize;
                    Call(logic, "LoadTexts"); Call(logic, "PreparePieces"); Call(logic, "BuildUI");
                    Require(ui == logic.GetComponentInChildren<LevelUIView>(true) && ui.notice.rectTransform.sizeDelta == customSize, "绑定保留编辑器布局 " + levelName);
                    Require(ui.GetComponentsInChildren<RectTransform>(true).Length >= count, "没有销毁控件 " + levelName);
                    Require(ui.rewards.cardTemplate != null && ui.rewards.ActiveCardCount > 0, "奖励内容填充 " + levelName);
                    // Click the actual bound return button, then open button. No task/save progression is changed.
                    ui.closePuzzle.onClick.Invoke(); Require(!ui.modal.activeSelf && !logic.player.InputLocked, "返回按钮 " + levelName);
                    ui.openPuzzle.onClick.Invoke(); Require(ui.modal.activeSelf && logic.player.InputLocked, "拼图按钮 " + levelName);
                    ui.closePuzzle.onClick.Invoke();
                    foreach (var d in root.GetComponentsInChildren<DialogueManager>(true)) Require(d.taskInfoPanel != null, "任务引用迁移 " + levelName);
                    var cooking = logic as CookingPuzzle;
                    if (cooking != null)
                    {
                        Require(ui.matching != null && ui.matching.items.Length == 3 && ui.matching.slots.Length == 3 && ui.worldLabels.Length == 9, "厨房配对及标签");
                        cooking.alwaysShowTouchControls = true; Call(cooking, "BuildTouchControls");
                        Require(ui.touchControls.gameObject.activeSelf && ui.touchControls.movement.All(m => m.player == cooking.player), "触屏控件绑定");
                        ui.touchControls.movement[0].OnPointerDown(null); Require(cooking.player.TouchMove == Vector2.left, "触屏按下");
                        ui.touchControls.movement[0].OnPointerUp(null); Require(cooking.player.TouchMove == Vector2.zero, "触屏松开");
                    }
                    checks.Add("PASS binding, buttons, task refs, authored size preserved: " + levelName);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var reward = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Resources/BrickRewardView.prefab"), preview);
            var rv = reward.GetComponent<BrickRewardView>(); Vector2 rewardSize = rv.GetComponent<RectTransform>().sizeDelta;
            foreach (var ids in new[] { new string[0], new[] { "gengzhong", "paochu", "gengzhong", " " }, new[] { "gengzhong", "paochu", "muzhu", "yishi", "sishen" } })
            {
                rv.Build(ids); int expected = ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().Count();
                Require(rv.ActiveCardCount == expected, "奖励去重/空列表/五张卡片");
                Require(rv.GetComponent<RectTransform>().sizeDelta == rewardSize, "奖励界面尺寸保留");
                Require(rv.cardTemplate != null && !rv.cardTemplate.gameObject.activeSelf && rv.collectionHint != null, "模板不会被重建或删除");
                foreach (var card in rv.content.GetComponentsInChildren<BrickRewardCardView>()) Require(card.artwork.sprite != null, "奖励图片资料");
            }
            checks.Add("PASS reward template, 0/2/5 items, duplicates, sprite data, stable authored size");
            RenderPreviews(checks);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        File.WriteAllLines(Output + "/validation.txt", checks);
    }
    private static void RenderPreviews(List<string> checks)
    {
        Directory.CreateDirectory(Output + "/Previews");
        foreach (string name in new[] { "FarmingLevelUI", "CookingLevelUI", "CookingMatching", "CookingTouchControls", "NewGameConfirmation", "VideoEntrance" })
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var host = new GameObject("Preview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); SceneManager.MoveGameObjectToScene(host, scene);
                var canvas = host.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.planeDistance = 5;
                var scaler = host.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".prefab");
                var root = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene); root.transform.SetParent(host.transform, false); root.SetActive(true);
                var inner = root.GetComponent<Canvas>(); if (inner != null) { inner.renderMode = RenderMode.ScreenSpaceCamera; inner.worldCamera = null; }
                var level = root.GetComponent<LevelUIView>();
                if (level != null)
                {
                    level.modal.SetActive(true); level.puzzleContent.SetActive(true); level.victoryContent.SetActive(false);
                    foreach (Text t in level.worldLabels) t.gameObject.SetActive(false);
                    level.story.text = "收集缺片后，交换两块碎片，复原完整画像砖。";
                    level.hint.text = "界面的位置、字号、颜色和按钮尺寸均可直接在预制体中编辑。";
                    // Use the actual level painting to populate a deterministic editor-only preview.
                    var l = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/" + (name == "FarmingLevelUI" ? "Level1" : "Level2") + ".prefab").GetComponentInChildren<LevelBase>(true);
                    Sprite art = l.restoredBrick;
                    for (int i = 0; i < level.pieces.Length; i++)
                    {
                        Rect r = art.rect; float tw = r.width / 3, th = r.height / 3;
                        var piece = Sprite.Create(art.texture, new Rect(r.x + i % 3 * tw, r.y + (2 - i / 3) * th, tw, th), Vector2.one * .5f);
                        level.pieces[i].sprite = piece; level.missingLabels[i].gameObject.SetActive(false);
                    }
                }
                var video = root.GetComponent<VideoEntranceView>();
                if (video != null) { video.background.color = video.playbackBackground; video.actions.SetActive(true); video.message.text = "入场视频暂时无法播放，请重试或返回选关。"; }
                BrickRecordTools.Render(canvas, scene, name + ".png", 1920, 1080, Output + "/Previews");
                checks.Add("PASS render " + name);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    public static void StartupCheck()
    {
        Directory.CreateDirectory(Output);
        var report = new List<string>();
        foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Project/Resources", "Assets/Project/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "缺失脚本 " + path + "/" + t.name);
                report.Add("PASS load/unload " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        foreach (string path in new[] { "Assets/Project/Scenes/Index.unity", "Assets/Project/Scenes/Select.unity", "Assets/Project/Scenes/Level1.unity", "Assets/Project/Scenes/Level2.unity" })
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try { Require(scene.IsValid(), "场景打开 " + path); report.Add("PASS scene " + path); }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
        File.WriteAllLines(Output + "/startup-validation.txt", report);
        Debug.Log("Editable UI startup validation passed.");
    }
    [MenuItem("Tools/尘封砖语/UI/定位预制体文件夹")]
    public static void SelectFolder() { Selection.activeObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Folder); EditorGUIUtility.PingObject(Selection.activeObject); }
}
