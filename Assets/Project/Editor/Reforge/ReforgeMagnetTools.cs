using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using U=DustBricks.Reforge.ReforgeUI;

public static class ReforgeMagnetTools
{
    private const string Farm="Assets/Project/Prefabs/Reforged/Level1.prefab";
    private const string Yard="Assets/Project/Prefabs/Reforged/Parts/Level1/Environment/牧场_栅栏牛群与目标.prefab";
    private const string Bench="Assets/Project/Resources/Reforge/EditableTestBench.prefab";
    [MenuItem("尘封砖语/修订/合并测试工具与两倍磁铁牧场（不打包）")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        MergeBench();ResizeFarm();AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Artifacts/Reforge/MagnetQA");File.WriteAllText("Artifacts/Reforge/MagnetQA/APPLIED.txt","Merged test tools; 2700x1536 map, exactly twice original area; selected full hand-painted landscape and original wood pen. No player build performed.");
    }
    public static void MergeBench()
    {
        var root=PrefabUtility.LoadPrefabContents(Bench);
        try{
            var bench=root.GetComponent<ReforgeTestBench>();var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");U.Baking=true;U.Begin();U.Font=catalog.bodyFont;U.TitleFont=catalog.titleFont;U.Surface=catalog.parchment;
            var label=bench.launcher.GetComponentInChildren<Text>(true);label.text="测试台 / F8";var marker=label.GetComponent<ReforgeViewNode>();if(marker!=null)marker.sourceText=label.text;
            bench.unlockChapters=new Button[5];for(int i=0;i<5;i++)bench.unlockChapters[i]=U.Button(bench.panel.transform,"TestUnlock"+(i+1),"解锁第 "+(i+1)+" 关",65+i*295,725,275,65,null,false,25);
            bench.unlockAll=U.Button(bench.panel.transform,"TestUnlockAll","全部解锁",1540,725,275,65,null,true,25);
            ReforgeNoSaveTools.AddControls(root);
            bench.panel.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root,Bench);
        }finally{U.Baking=false;PrefabUtility.UnloadPrefabContents(root);}
    }
    private static void Baseline(RectTransform rect){var node=rect.GetComponent<ReforgeViewNode>();if(node!=null){node.sourcePosition=rect.anchoredPosition;node.sourceSize=rect.sizeDelta;}}
    private static void RemoveEditableChild(Transform child)
    {
        if(child==null)return;if(PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))PrefabUtility.UnpackPrefabInstance(child.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);UnityEngine.Object.DestroyImmediate(child.gameObject);
    }
    private static void ResizeFarm(){ReforgeCompactFarmTools.Apply();}
}

