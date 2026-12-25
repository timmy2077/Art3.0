using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;

public static class ReforgePipeFeedbackTools
{
    public const string Output="Artifacts/Reforge/PipeFeedbackQA";
    [MenuItem("尘封砖语/修订/试水与烟道的可见反馈（不打包）")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        var art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
        ReforgeUI.Baking=true;ReforgeUI.Font=art.bodyFont;ReforgeUI.TitleFont=art.titleFont;ReforgeUI.Surface=art.parchment;
        try{
            foreach(int chapter in new[]{2}){
                string path="Assets/Project/Prefabs/Reforged/Parts/Level"+chapter+"/UI/Puzzles/界面_"+(chapter==1?"water":"smoke")+"_0.prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try{
                    var content=root.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="内容");ReforgeUI.Begin();
                    ReforgePipeFlow.Bind(content,chapter==1?"转动画片后点击试水，水流会显示接通位置或停住的断口。":"调整烟道后拉动风箱，查看烟流抵达的位置。",chapter==1?"水轮：未启动    卡扣：未锁住木梁\n牛道：尚未退水":"炉火未燃 · 烟道待接通");
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }finally{PrefabUtility.UnloadPrefabContents(root);}
            }
        }finally{ReforgeUI.Baking=false;}
        ReforgeWaterGridTools.Apply();AssetDatabase.SaveAssets();Directory.CreateDirectory(Output);File.WriteAllText(Output+"/APPLIED.txt","Editable water/smoke prefabs now contain local result text, mechanism status and animated route. No player build or archive.");
    }
}

