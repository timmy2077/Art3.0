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

/// <summary>显式执行的组件预置工具；只补齐组件，不重建层级或改写 Unity 内部引用。</summary>
public static class UIComponentAuthoringTools
{
    private const string Output = "Artifacts/EditableUI/Components";
    private static string[] Prefabs => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Project" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => AssetDatabase.GetDependencies(p, false).Length).ThenBy(p => p).ToArray();
    private static string[] Scenes => AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Project/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
    private static void Backup(string path)
    {
        string copy = Output + "/Before/" + path;
        if (File.Exists(copy)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(copy)); File.Copy(path, copy);
    }
    private static T Ensure<T>(GameObject go, bool apply, ref bool changed) where T : Component
    {
        T existing = go.GetComponent<T>();
        if (existing != null || !apply) return existing;
        changed = true; return go.AddComponent<T>();
    }
    private static bool InspectRoot(GameObject root, string asset, bool apply, List<string> report)
    {
        bool changed = false;
        foreach (var menu in root.GetComponentsInChildren<IndexMainMenu>(true))
        {
            if (menu.companions == null) continue;
            foreach (var companion in menu.companions)
            {
                if (companion.portrait == null) continue;
                var go = companion.portrait.gameObject;
                string path = asset + " :: " + AnimationUtility.CalculateTransformPath(go.transform, root.transform);
                bool missing = go.GetComponent<Button>() == null;
                report.Add("CompanionButton | " + path + " | " + (missing ? "MISSING Button" : "Button present"));
                Button button = Ensure<Button>(go, apply, ref changed);
                if (!apply) continue;
                if (!companion.portrait.raycastTarget) { companion.portrait.raycastTarget = true; changed = true; }
                if (button.targetGraphic == null) { button.targetGraphic = companion.portrait; changed = true; }
                if (missing) button.transition = Selectable.Transition.None;
            }
        }
        foreach (var item in root.GetComponentsInChildren<LevelRecordItem>(true))
        {
            var go = item.gameObject; bool missing = go.GetComponent<Button>() == null;
            report.Add("RecordButton | " + asset + " :: " + AnimationUtility.CalculateTransformPath(item.transform, root.transform) + " | " + (missing ? "MISSING Button" : "Button present"));
            Button button = Ensure<Button>(go, apply, ref changed); var background = go.GetComponent<Image>();
            if (!apply || background == null) continue;
            if (!background.raycastTarget) { background.raycastTarget = true; changed = true; }
            if (button.targetGraphic == null) { button.targetGraphic = background; changed = true; }
        }
        foreach (var action in root.GetComponentsInChildren<SwitchSceneOnFrame>(true))
        {
            if (action.targetSceneName != "Index" || action.GetComponent<Button>() == null) continue;
            var go = action.gameObject; bool missing = go.GetComponent<Canvas>() == null;
            var canvas = Ensure<Canvas>(go, apply, ref changed);
            report.Add("ReturnCanvas | " + asset + " :: " + AnimationUtility.CalculateTransformPath(action.transform, root.transform) + " | " + (missing ? "MISSING Canvas" : "Canvas present") + ", " + (go.GetComponent<GraphicRaycaster>() == null ? "MISSING Raycaster" : "Raycaster present"));
            if (apply && missing) { canvas.overrideSorting = true; canvas.sortingOrder = 250; }
            Ensure<GraphicRaycaster>(go, apply, ref changed);
        }
        var seen = new HashSet<GameObject>();
        foreach (var ui in root.GetComponentsInChildren<DialogueUI>(true))
        {
            if (ui.interactionHint == null || !seen.Add(ui.interactionHint)) continue;
            GameObject hint = ui.interactionHint; bool missing = hint.GetComponent<CanvasGroup>() == null;
            report.Add("LegacyHintGroup | " + asset + " :: " + AnimationUtility.CalculateTransformPath(hint.transform, root.transform) + " | " + (missing ? "MISSING CanvasGroup" : "CanvasGroup present"));
            // 保持原有提示的编辑态可见性；关卡逻辑只在需要隐藏时改变状态。
            Ensure<CanvasGroup>(hint, apply, ref changed);
        }
        return changed;
    }
    [MenuItem("Tools/尘封砖语/UI/检查预置交互组件")]
    public static void Audit() { Run(false); }
    [MenuItem("Tools/尘封砖语/UI/补齐预置交互组件")]
    public static void Install() { Run(true); }
    private static void Run(bool apply)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output); var report = new List<string>();
        foreach (string path in Prefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!apply) { InspectRoot(root, path, false, report); continue; }
                var check = new List<string>(); InspectRoot(root, path, false, check);
                if (check.Count == 0) continue;
                Backup(path);
                if (InspectRoot(root, path, true, report))
                { PrefabUtility.SaveAsPrefabAsset(root, path); report.Add("SAVED " + path); }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        foreach (string path in Scenes)
        {
            Scene scene = SceneManager.GetSceneByPath(path); bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            bool wasDirty = scene.isDirty;
            try
            {
                bool changed = false;
                if (apply) Backup(path);
                if (apply && !opened) foreach (var sceneRoot in scene.GetRootGameObjects()) Undo.RegisterFullObjectHierarchyUndo(sceneRoot, "预置 UI 交互组件");
                foreach (GameObject root in scene.GetRootGameObjects()) changed |= InspectRoot(root, path, apply, report);
                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!wasDirty || opened) { EditorSceneManager.SaveScene(scene); report.Add("SAVED " + path); }
                    else report.Add("UNSAVED: kept existing user edits; components applied in memory: " + path);
                }
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        if (apply) AssetDatabase.SaveAssets();
        File.WriteAllLines(Output + (apply ? "/install.txt" : "/audit.txt"), report);
        Debug.Log("UI component " + (apply ? "installation" : "audit") + " complete: " + report.Count + " entries.");
    }
    [MenuItem("Tools/尘封砖语/UI/验证预置交互组件")]
    public static void Validate()
    {
        Run(false); var lines = File.ReadAllLines(Output + "/audit.txt");
        if (lines.Any(s => s.Contains("MISSING"))) throw new Exception("仍有缺少组件的 UI，详见 " + Output + "/audit.txt");
        var checks = new List<string> { "PASS all project prefabs and scenes: all four UI roles have serialized components." };
        ValidateRecordBinding(checks); ValidateHints(checks); ValidateCompanionBinding(checks); ValidateReturnButton(checks);
        File.WriteAllLines(Output + "/validation.txt", checks);
        Debug.Log("UI preauthored component validation passed.");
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
    private static void Require(bool value, string message) { if (!value) throw new Exception("FAIL " + message); }
    private static void ValidateReturnButton(List<string> checks)
    {
        const string path = "Assets/Project/Scenes/Select.unity";
        Scene scene = SceneManager.GetSceneByPath(path); bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var entries = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SwitchSceneOnFrame>(true))
                .Where(a => a.targetSceneName == "Index" && a.GetComponent<Button>() != null).ToArray();
            Require(entries.Length > 0, "选关返回入口测试覆盖");
            foreach (var action in entries)
            {
                Canvas canvas = action.GetComponent<Canvas>(); GraphicRaycaster raycaster = action.GetComponent<GraphicRaycaster>();
                Require(canvas != null && canvas.enabled && canvas.overrideSorting && canvas.sortingOrder > 80, "返回按钮保持高于关卡 UI 的独立排序");
                Require(raycaster != null && raycaster.enabled, "返回按钮预置射线组件");
            }
            checks.Add("PASS selection return button: preauthored Canvas sorting above gameplay UI and active raycaster.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
    private static void ValidateRecordBinding(List<string> checks)
    {
        var root = PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/RecordUI.prefab");
        try
        {
            var item = root.GetComponentInChildren<LevelRecordItem>(true); Require(item != null, "画像砖条目模板");
            Button button = item.GetComponent<Button>(); int before = item.GetComponents<Component>().Length;
            button.transition = Selectable.Transition.None; Graphic target = item.GetComponentInChildren<Text>(true); button.targetGraphic = target;
            var background = item.GetComponent<Image>(); if (background != null) background.raycastTarget = false;
            int other = 0, first = 0, second = 0;
            button.onClick.AddListener(() => other++);
            item.SetOpenAction(() => first++); button.onClick.Invoke();
            item.SetOpenAction(() => second++); button.onClick.Invoke();
            item.SetOpenAction(null); button.onClick.Invoke();
            Require(other == 3 && first == 1 && second == 1, "条目替换自身监听且保留其他监听");
            Require(item.GetComponents<Component>().Length == before, "条目不会运行时补组件");
            Require(button.transition == Selectable.Transition.None && button.targetGraphic == target && (background == null || !background.raycastTarget), "条目绑定不覆盖编辑器样式");
            checks.Add("PASS record clicks, repeated binding, null unbind, other listeners, component count and authored styles.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    private static void ValidateHints(List<string> checks)
    {
        foreach (string name in new[] { "Level1", "Level2" })
        {
            var root = PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/" + name + ".prefab");
            try
            {
                var level = root.GetComponentInChildren<LevelBase>(true); int checkedHints = 0;
                foreach (var dialogue in root.GetComponentsInChildren<DialogueManager>(true))
                {
                    if (dialogue.dialogueUI == null || dialogue.dialogueUI.interactionHint == null) continue;
                    GameObject hint = dialogue.dialogueUI.interactionHint; int count = hint.GetComponents<Component>().Length;
                    CanvasGroup group = hint.GetComponent<CanvasGroup>(); Require(group != null, "预置提示 CanvasGroup");
                    level.ConfigureDialogueUI(dialogue);
                    Require(hint.GetComponents<Component>().Length == count && !hint.activeSelf && group.alpha == 0 && !group.interactable && !group.blocksRaycasts, "隐藏提示保持组件数量和阻挡行为");
                    Require(hint.GetComponentsInChildren<Graphic>(true).All(g => !g.enabled), "旧提示不会被再次激活后显示"); checkedHints++;
                }
                Require(checkedHints > 0, "关卡提示测试覆盖 " + name);
                checks.Add("PASS " + name + ": legacy hint hidden and input released without adding components.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
    private static void ValidateCompanionBinding(List<string> checks)
    {
        Scene index = SceneManager.GetSceneByPath("Assets/Project/Scenes/Index.unity"); bool opened = !index.isLoaded;
        if (opened) index = EditorSceneManager.OpenScene("Assets/Project/Scenes/Index.unity", OpenSceneMode.Additive);
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var original = index.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<IndexMainMenu>(true)).First();
            var copy = UnityEngine.Object.Instantiate(original.transform.root.gameObject); SceneManager.MoveGameObjectToScene(copy, preview);
            var menu = copy.GetComponentInChildren<IndexMainMenu>(true);
            var portraits = menu.companions.Where(c => c.portrait != null).Select(c => c.portrait).ToArray();
            Require(portraits.Length > 0 && portraits.All(p => p.gameObject.scene == preview), "伙伴引用映射至隔离副本");
            var counts = portraits.Select(p => p.GetComponents<Component>().Length).ToArray();
            foreach (var p in portraits) { var b = p.GetComponent<Button>(); b.transition = Selectable.Transition.SpriteSwap; b.targetGraphic = p; p.raycastTarget = false; }
            Call(menu, "BindCompanionButtons");
            for (int i = 0; i < portraits.Length; i++)
            {
                var p = portraits[i]; var b = p.GetComponent<Button>();
                Require(p.GetComponents<Component>().Length == counts[i] && b.transition == Selectable.Transition.SpriteSwap && b.targetGraphic == p && !p.raycastTarget, "伙伴按钮绑定保留组件及样式");
            }
            checks.Add("PASS companion entry binding preserves preauthored components, highlight mode and raycast settings.");
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); if (opened) EditorSceneManager.CloseScene(index, true); }
    }
}
