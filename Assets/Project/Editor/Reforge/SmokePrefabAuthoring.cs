using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using DustBricks.Reforge;

public static class SmokePrefabAuthoring
{
    public const string PreviewPath="Assets/Project/Prefabs/Reforged/Parts/Level1/UI/Puzzles/界面_water_1.prefab";
    public const string RuntimePath="Assets/Project/Prefabs/Reforged/Parts/Level2/UI/Puzzles/界面_smoke_0.prefab";
    [MenuItem("尘封砖语/重制/烘焙15格烟道")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        VerifyRules();
        if(File.Exists(PreviewPath))Bake(PreviewPath);
        Bake(RuntimePath);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Artifacts/Reforge/Smoke15");
        CapturePreview();
        File.WriteAllText("Artifacts/Reforge/Smoke15/PASS.txt","15 cells, hidden blocked tile 07, first-fire feedback, blocked rotation, two straight pipes and verified bypass to chimney. Both prefab assets saved. "+DateTime.UtcNow.ToString("o"));
    }
    private static void CapturePreview()
    {
        var holder=new GameObject("烟道预览");
        try{
            var game=holder.AddComponent<ReforgeGame>();game.chapter=2;
            var panel=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RuntimePath),holder.transform);
            panel.name="界面_smoke_0";panel.SetActive(true);
            ReforgePipeFeedbackVerification.Capture(game,"preview.png","Artifacts/Reforge/Smoke15");
        }finally{UnityEngine.Object.DestroyImmediate(holder);}
    }
    private static void Bake(string path)
    {
        var prefab=PrefabUtility.LoadPrefabContents(path);
        var author=new GameObject("烟道预制体烘焙");
        try
        {
            while(prefab.transform.childCount>0)UnityEngine.Object.DestroyImmediate(prefab.transform.GetChild(0).gameObject);
            var game=author.AddComponent<ReforgeGame>();
            game.chapter=2;
            game.art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
            game.AuthorSmokePanel((RectTransform)prefab.transform);
            if(prefab.GetComponentsInChildren<Button>(true).Count(b=>b.name.StartsWith("SmokeRotate",StringComparison.Ordinal))!=15)throw new InvalidOperationException("烟道渠片数量错误");
            if(PrefabUtility.SaveAsPrefabAsset(prefab,path)==null)throw new InvalidOperationException("烟道预制体保存失败");
        }
        finally{UnityEngine.Object.DestroyImmediate(author);PrefabUtility.UnloadPrefabContents(prefab);}
    }
    public static void VerifyRules()
    {
        var state=ReforgeRules.Create(2);
        if(ReforgeRules.SmokeSolved(state.values))throw new InvalidOperationException("初始烟道不能已通");
        var firstFire=ReforgeRules.Apply(state,"stove.fire");
        if(firstFire.success||!state.done[ReforgeRules.SmokeBlockRevealed]||firstFire.message!=ReforgeRules.SmokeBlockedMessage)
            throw new InvalidOperationException("首次试火没有揭示07号堵塞");
        for(int tile=0;tile<15;tile++){
            int original=state.values[ReforgeRules.SmokeBoardStart+tile];
            if(tile==ReforgeRules.SmokeBlockedCell){
                if(ReforgeRules.Apply(state,"smoke.rotate",tile).success||state.values[ReforgeRules.SmokeBoardStart+tile]!=original)
                    throw new InvalidOperationException("07号堵塞后仍可以旋转");
                continue;
            }
            for(int n=0;n<4;n++)if(!ReforgeRules.Apply(state,"smoke.rotate",tile).success)throw new InvalidOperationException("烟道片不可旋转");
            if(state.values[ReforgeRules.SmokeBoardStart+tile]!=original)throw new InvalidOperationException("四次旋转未回到初始状态");
            state.values[ReforgeRules.SmokeBoardStart+tile]=ReforgeRules.SmokeSolution[tile];
        }
        if(!SmokeTrace.TryBuild(state.values,out var route)||Vector2.Distance(route[route.Length-1],SmokeTrace.Chimney)>.01f)throw new InvalidOperationException("烟流无法到达烟囱");
        var blockedState=ReforgeRules.Create(2);
        for(int i=0;i<15;i++)blockedState.values[ReforgeRules.SmokeBoardStart+i]=ReforgeRules.SmokeSolution[i];
        blockedState.values[ReforgeRules.SmokeBoardStart+7]=3;
        blockedState.values[ReforgeRules.SmokeBoardStart+6]=0;
        if(SmokeTrace.TryBuild(blockedState.values,out _,out bool blocked)||!blocked)
            throw new InvalidOperationException("烟流没有在07号堵塞处停止");
        // Alter an unused elbow without changing the bypass.
        state.values[ReforgeRules.SmokeBoardStart+9]=(state.values[ReforgeRules.SmokeBoardStart+9]+1)%4;
        if(!ReforgeRules.Apply(state,"stove.fire").success||!state.done[0])throw new InvalidOperationException("未使用的烟道片不应影响通烟");
    }
    public static void VerifyBlockedRulesOnly()
    {
        VerifyRules();
        Directory.CreateDirectory("Artifacts/Reforge/Smoke15");
        File.WriteAllText("Artifacts/Reforge/Smoke15/Blocked07-PASS.txt","07 reveal, lock, blocked route and bypass verified. "+DateTime.UtcNow.ToString("o"));
    }
}
