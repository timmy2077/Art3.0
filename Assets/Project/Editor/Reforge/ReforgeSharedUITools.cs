using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class ReforgeSharedUITools
{
    public const string Output="Artifacts/SharedUI";
    private const string Parts="Assets/Project/Prefabs/Reforged/Parts/";
    private const string Templates="Assets/Project/Prefabs/Reforged/SharedUI/";
    private const string Library="Assets/Project/Resources/Reforge/SharedUI.asset";
    private const string Content="Assets/Project/Resources/Reforge/UIContent.asset";
    private static readonly string[] Screens={"pause","settings","collection","newgame","name","art","evidence","dialogue","journal","hint"};
    public static bool IsSharedName(string name){return Screens.Any(s=>name.StartsWith("界面_"+s+"_",StringComparison.Ordinal));}
    public static void StripSharedScreens(ReforgeGame game)
    {
        foreach(var rect in game.GetComponentsInChildren<RectTransform>(true).Where(t=>IsSharedName(t.name)).ToArray())Object.DestroyImmediate(rect.gameObject);
    }
    private static void Backup(string path)
    {
        string target=Output+"/Before/"+path;Directory.CreateDirectory(Path.GetDirectoryName(target));
        if(!File.Exists(target))File.Copy(path,target);
        if(File.Exists(path+".meta")&&!File.Exists(target+".meta"))File.Copy(path+".meta",target+".meta");
    }
    [MenuItem("尘封砖语/重制/合并通用界面与内容数据")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output);File.WriteAllText(Output+"/progress.txt","Preparing content and templates");EnsureContent();
        var sources=Directory.GetFiles(Parts,"*.prefab",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/' )).Where(p=>IsSharedName(Path.GetFileNameWithoutExtension(p))).OrderBy(p=>p,StringComparer.Ordinal).ToArray();
        if(sources.Length==0){Verify();return;}
        Directory.CreateDirectory(Templates);AssetDatabase.Refresh();
        var library=AssetDatabase.LoadAssetAtPath<ReforgeSharedUI>(Library);
        if(library==null){library=ScriptableObject.CreateInstance<ReforgeSharedUI>();AssetDatabase.CreateAsset(library,Library);}else Backup(Library);
        var entries=new List<ReforgeSharedUI.Template>();
        foreach(string screen in Screens)
        {
            string path=Templates+screen+".prefab";
            var candidates=sources.Where(p=>Path.GetFileName(p).StartsWith("界面_"+screen+"_",StringComparison.Ordinal)).ToArray();
            if(candidates.Length==0)throw new InvalidOperationException("No source for "+screen);
            GameObject template=null;
            try
            {
                foreach(string source in candidates)
                {
                    var loaded=PrefabUtility.LoadPrefabContents(source);
                    try{if(template==null){template=Object.Instantiate(loaded);template.name="界面_"+screen+"_0";}else MergeChildren(template.transform,loaded.transform);}
                    finally{PrefabUtility.UnloadPrefabContents(loaded);}
                }
                if(template.GetComponent<ReforgeSharedView>()==null)template.AddComponent<ReforgeSharedView>();template.SetActive(false);
                entries.Add(new ReforgeSharedUI.Template{screen=screen,prefab=PrefabUtility.SaveAsPrefabAsset(template,path)});
            }
            finally{if(template!=null)Object.DestroyImmediate(template);}
        }
        library.templates=entries.ToArray();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
        File.WriteAllText(Output+"/progress.txt","Removing repeated screens from chapter prefabs");
        foreach(string path in Directory.GetFiles("Assets/Project/Prefabs","*.prefab",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')))
        {
            if(sources.Contains(path)||path.Replace('\\','/').StartsWith(Templates,StringComparison.Ordinal))continue;
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(asset==null||asset.GetComponentInChildren<ReforgeGame>(true)==null)continue;
            Backup(path);var root=PrefabUtility.LoadPrefabContents(path);
            try{foreach(var game in root.GetComponentsInChildren<ReforgeGame>(true))StripSharedScreens(game);PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        foreach(string path in Directory.GetFiles("Assets/Project/Scenes","*.unity",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')))
        {
            string text=File.ReadAllText(path);
            if(!sources.Any(p=>text.Contains(AssetDatabase.AssetPathToGUID(p)))&&!path.Replace('\\','/').Contains("/Reforged/"))continue;
            var current=SceneManager.GetSceneByPath(path.Replace('\\','/'));
            if(current.IsValid()&&current.isLoaded&&current.isDirty)throw new InvalidOperationException("场景存在未保存修改，请先保存："+path);
            Backup(path);bool opened=!current.IsValid()||!current.isLoaded;
            var scene=opened?EditorSceneManager.OpenScene(path,OpenSceneMode.Additive):current;
            try{foreach(var root in scene.GetRootGameObjects())foreach(var game in root.GetComponentsInChildren<ReforgeGame>(true))StripSharedScreens(game);EditorSceneManager.SaveScene(scene);}
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
        }
        AssetDatabase.SaveAssets();
        foreach(string source in sources)
        {
            string guid=AssetDatabase.AssetPathToGUID(source);
            foreach(string file in Directory.GetFiles("Assets","*",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/' )).Where(p=>p.EndsWith(".prefab")||p.EndsWith(".unity")||p.EndsWith(".asset")))
                if(!sources.Contains(file)&&File.ReadAllText(file).Contains(guid))throw new InvalidOperationException("旧界面仍有引用："+file+" -> "+source);
        }
        var mapping=new List<string>{"old\tarchive"};
        foreach(string source in sources)
        {
            string target=Output+"/Retired/"+source;Directory.CreateDirectory(Path.GetDirectoryName(target));
            if(File.Exists(target))throw new IOException("Archive exists: "+target);
            File.Move(source,target);File.Move(source+".meta",target+".meta");mapping.Add(source+"\t"+target);
        }
        File.WriteAllLines(Output+"/migration.tsv",mapping);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Verify();File.WriteAllText(Output+"/INSTALLED.txt","Retired "+sources.Length+" repeated UI prefabs; created "+Screens.Length+" shared templates.\n"+DateTime.UtcNow.ToString("o"));
    }
    private static void MergeChildren(Transform target,Transform source)
    {
        foreach(Transform child in source)
        {
            var marker=child.GetComponent<ReforgeViewNode>();Transform match=null;
            foreach(Transform candidate in target)
            {
                var other=candidate.GetComponent<ReforgeViewNode>();
                if(marker!=null&&other!=null?marker.binding==other.binding:candidate.name==child.name){match=candidate;break;}
            }
            if(match==null)Object.Instantiate(child.gameObject,target,false).name=child.name;else MergeChildren(match,child);
        }
    }
    private static void EnsureContent()
    {
        if(AssetDatabase.LoadAssetAtPath<ReforgeUIContent>(Content)!=null)return;
        var art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
        var data=ScriptableObject.CreateInstance<ReforgeUIContent>();data.artworks=new ReforgeUIContent.Artwork[10];
        string[] names={"耕种图","庖厨图","驿使图","四神图","墓主图"};
        for(int i=0;i<10;i++)data.artworks[i]=new ReforgeUIContent.Artwork{title=i<5?names[i]:ReforgeRules.EggTitles[i-5],picture=i<5?art.mainBricks[i]:art.secretBricks[i-5],description="游戏创作插画\n\n题材参考河西魏晋及汉代画像砖。机关、人物姓名与具体故事为游戏创作。\n\n真实年代、出土地和馆藏需以对应文物资料为准。"};
        string[] speakers={"耕民","庖长","驿使","守星者","画中人"};data.chapters=new ReforgeUIContent.Chapter[5];
        for(int c=0;c<5;c++)
        {
            var chapter=new ReforgeUIContent.Chapter{speaker=speakers[c],portrait=art.actors[c],dialogue=ReforgeUIContentSeed.Speech[c],evidence=new ReforgeUIContent.Evidence[ReforgeUIContentSeed.EvidenceTitles[c].Length]};
            for(int i=0;i<chapter.evidence.Length;i++)chapter.evidence[i]=new ReforgeUIContent.Evidence{title=ReforgeUIContentSeed.EvidenceTitles[c][i],body=ReforgeUIContentSeed.EvidenceTexts[c][i],picture=c==4?art.memoryPeople[Math.Min(i,3)]:art.mainBricks[c]};
            data.chapters[c]=chapter;
        }
        AssetDatabase.CreateAsset(data,Content);AssetDatabase.SaveAssets();
    }
    [MenuItem("尘封砖语/重制/验证通用界面复用")]
    public static void Verify(){ReforgeSharedUIVerification.Run();}
}
