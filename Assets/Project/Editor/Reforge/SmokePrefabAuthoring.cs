using System;
using UnityEditor;
using UnityEngine;
using DustBricks.Reforge;

public static class SmokePrefabAuthoring
{
    [MenuItem("尘封砖语/重制/烘焙16格烟道")]
    public static void Run()
    {
        const string path="Assets/Project/Prefabs/Reforged/Parts/Level2/UI/Puzzles/界面_smoke_0.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var game=prefab.GetComponent<ReforgeGame>();
            if(game==null){Debug.Log("烟道 UI 分块预制体没有 ReforgeGame，跳过烘焙；运行时会创建16格节点。");return;}
            game.chapter=2;
            game.art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
            game.BakeEditable();
            if(PrefabUtility.SaveAsPrefabAsset(prefab,path)==null)throw new InvalidOperationException("烟道预制体保存失败");
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        Debug.Log("Smoke prefab authored: 16-cell board with blocked cell.");
    }
}
