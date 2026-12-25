using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ReforgeNoSaveTools
{
    private const string BenchPath="Assets/Project/Resources/Reforge/EditableTestBench.prefab";
    public const string Output="Artifacts/NoSavePlaytest";
    [MenuItem("Tools/尘封砖语/测试台/安装不存档开关")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output);
        if(!File.Exists(Output+"/EditableTestBench-before.prefab"))File.Copy(BenchPath,Output+"/EditableTestBench-before.prefab");
        var root=PrefabUtility.LoadPrefabContents(BenchPath);
        try{AddControls(root);PrefabUtility.SaveAsPrefabAsset(root,BenchPath);}
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();File.WriteAllText(Output+"/INSTALLED.txt","PASS editable no-save toggle installed; default off.");
    }
    private static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    public static void AddControls(GameObject root)
    {
        var bench=root.GetComponent<ReforgeTestBench>();if(bench.noSave!=null)return;
        var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
        var control=Rect(bench.panel.transform,"不存档试玩开关",65,930,1775,120);
        var image=control.gameObject.AddComponent<Image>();image.color=new Color(.99f,.95f,.85f,.75f);
        var toggle=control.gameObject.AddComponent<Toggle>();toggle.targetGraphic=image;toggle.isOn=false;
        var box=Rect(control,"复选框",20,18,42,42).gameObject.AddComponent<Image>();box.color=new Color(.73f,.59f,.39f);
        var check=Rect(box.transform,"选中标记",8,8,26,26).gameObject.AddComponent<Image>();check.color=new Color(.62f,.24f,.12f);check.raycastTarget=false;
        toggle.graphic=check;toggle.SetIsOnWithoutNotify(false);bench.noSave=toggle;
        var label=Rect(control,"开关名称",85,0,1620,65).gameObject.AddComponent<Text>();label.font=catalog.bodyFont;label.fontSize=32;label.text="不存档试玩";label.color=new Color(.20f,.13f,.08f);label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=false;
        var description=Rect(control,"开关说明",85,65,1620,45).gameObject.AddComponent<Text>();description.font=catalog.bodyFont;description.fontSize=24;description.text="开启后从头试玩当前关卡，跳关、重置和奖励均不覆盖正式存档。";description.color=new Color(.43f,.35f,.26f);description.raycastTarget=false;bench.noSaveDescription=description;
    }
    [MenuItem("Tools/尘封砖语/测试台/构建不存档验证版")]
    public static void BuildQA()
    {
        var bench=AssetDatabase.LoadAssetAtPath<ReforgeTestBench>(BenchPath);
        if(bench==null||bench.noSave==null||bench.noSave.isOn||bench.noSaveDescription==null)throw new InvalidOperationException("测试台缺少默认关闭的试玩开关。");
        Directory.CreateDirectory(Output);
        var logs=new List<string>();Application.LogCallback capture=(message,stack,type)=>logs.Add(type+": "+message);Application.logMessageReceived+=capture;
        UnityEditor.Build.Reporting.BuildReport result;
        try{result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Project/Scenes/Reforged/Level3.unity","Assets/Project/Scenes/Reforged/Level1.unity","Assets/Project/Scenes/Select.unity"},locationPathName=Output+"/QA/NoSavePlaytest.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});}
        finally{Application.logMessageReceived-=capture;File.WriteAllLines(Output+"/BUILD-LOG.txt",logs);}
        File.WriteAllText(Output+"/BUILD.txt",result.summary.result+" errors="+result.summary.totalErrors);
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new InvalidOperationException("No-save QA build failed.");
    }
}
