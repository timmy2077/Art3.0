using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ReforgeRoadSecretTools
{
    private const string Parts="Assets/Project/Prefabs/Reforged/Parts/Level3/";
    [MenuItem("尘封砖语/第三关/接通鹿蹄彩蛋支路（保留布局）")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Edit(Parts+"Routes/路口_3_沙地足迹.prefab",root=>{
            var stage=root.GetComponent<ReforgeRoadStage>();
            foreach(var route in stage.routeLabels)route.opensSecret=route.branch==2;
        });
        Edit(Parts+"UI/Story/界面_secret_0.prefab",root=>{
            SetCaption(root,"SecretRoadCollect","收录《狩猎图》并返回路口");
            SetCaption(root,"CloseOverlay","返回沙地路口");
        });
        Edit(Parts+"UI/HUD/简洁探索界面.prefab",root=>{
            var hud=root.GetComponent<ReforgeExplorationHUD>();
            hud.evidenceMap.GetComponentInChildren<Text>(true).text="重访鹿蹄小径";
        });
        AssetDatabase.SaveAssets();
    }
    private static void SetCaption(GameObject root,string name,string caption)
    {
        var button=root.GetComponentsInChildren<Button>(true).Single(b=>b.name==name);
        var text=button.GetComponentInChildren<Text>(true);text.text=caption;
        var node=text.GetComponent<ReforgeViewNode>();if(node!=null)node.sourceText=caption;
    }
    private static void Edit(string path,Action<GameObject> action)
    {
        string backup="Artifacts/Reforge/BeforeRoadSecret/"+path;
        if(!File.Exists(backup)){Directory.CreateDirectory(Path.GetDirectoryName(backup));File.Copy(path,backup);}
        var root=PrefabUtility.LoadPrefabContents(path);
        try{action(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    public static void ApplyAndVerify(){Apply();ReforgeRoadSecretVerification.Verify();}
}