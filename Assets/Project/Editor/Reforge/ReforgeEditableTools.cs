using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using U=DustBricks.Reforge.ReforgeUI;
public static partial class ReforgeTools
{
    private static void SaveEditableParts(ReforgeGame game,string chapter)
    {
        string folder="Assets/Project/Prefabs/Reforged/Parts/"+chapter;Directory.CreateDirectory(folder);
        var parts=game.GetComponentsInChildren<RectTransform>(true).Where(t=>t.name.StartsWith("界面_")||t.name.StartsWith("路口_")||t.name.StartsWith("庖厨")||t.name=="重绘主角"||t.name=="同行驿使"||t.name=="牧场_栅栏牛群与目标").ToArray();
        foreach(var part in parts)
        {
            if(ReforgeSharedUITools.IsSharedName(part.name)||ReforgePartFolders.IsArchived(chapter,part.name))continue;
            string target=ReforgePartFolders.PathFor(folder,part.name);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target));
            PrefabUtility.SaveAsPrefabAssetAndConnect(part.gameObject,target,InteractionMode.AutomatedAction);
        }
        ReforgeSharedUITools.StripSharedScreens(game);
    }
    private static int GuessChapter(string name)
    {
        if(name.Contains("耕")||name.Contains("农"))return 1;if(name.Contains("厨")||name.Contains("第二"))return 2;if(name.Contains("驿")||name.Contains("第三"))return 3;if(name.Contains("四神"))return 4;if(name.Contains("墓主"))return 5;return 0;
    }
    private static void RestoreSelection()
    {
        Scene previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene("Assets/Project/Scenes/Select.unity",OpenSceneMode.Additive);
        try{
            foreach(var root in scene.GetRootGameObjects()){
                foreach(var trigger in root.GetComponentsInChildren<HideAndInstantiate>(true)){int chapter=GuessChapter(trigger.name);var page=trigger.GetComponentInParent<LevelUnlock>();if(page!=null)chapter=page.currentLevelId;if(chapter>0){trigger.destinationScene="Level"+chapter;EditorUtility.SetDirty(trigger);}}
                foreach(var video in root.GetComponentsInChildren<LevelVideoEntrance>(true)){int chapter=GuessChapter(video.name);if(chapter==0)chapter=video.clip!=null&&video.name.Contains("二")?2:1;video.destinationScene="Level"+chapter;EditorUtility.SetDirty(video);}
            }
            EditorSceneManager.SaveScene(scene);
        }finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
    }
    private static void MakeTestBench(ReforgeArtCatalog art)
    {
        U.Baking=true;U.Begin();U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;
        var root=new GameObject("测试台_可直接修改按钮与入口",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(ReforgeTestBench));var bench=root.GetComponent<ReforgeTestBench>();var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=3000;var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        bench.launcher=U.Button(root.transform,"TestBenchLaunch","测试台 / F8",1190,35,230,65,null);
        var panel=U.Panel(root.transform,"测试台全屏",0,0,1920,1080,U.Paper);panel.raycastTarget=true;bench.panel=panel.gameObject;
        U.Text(panel.transform,"标题","关卡测试台",65,35,1300,80,48,U.Ink,true);bench.close=U.Button(panel.transform,"TestBenchClose","返回",1630,35,220,65,null);
        bench.status=U.Text(panel.transform,"提示","直接跳关，不要求先通关。",65,135,1760,80,30,U.Ink);
        bench.chapters=new Button[5];for(int i=0;i<5;i++)bench.chapters[i]=U.Button(panel.transform,"TestJump"+(i+1),(i+1)+" · "+ReforgeRules.Titles[i],65+i*355,245,330,100,null,true,27);
        bench.tools=new Button[bench.toolScreens.Length];string[] names={"第一关水路","第一关引牛","第二关烟道","壶底","炭拓","宴席座次","第三关路口","第四关星盘","第五关身份","事件关系","本关拼图"};
        for(int i=0;i<bench.tools.Length;i++)bench.tools[i]=U.Button(panel.transform,"TestTool"+i,names[i],65+i%4*440,415+i/4*100,410,80,null,false,26);
        bench.reset=U.Button(panel.transform,"TestReset","重置当前关卡进度",65,815,550,85,null);bench.prepare=U.Button(panel.transform,"TestPrepare","准备后段测试（开水路 / 开星廊）",650,815,700,85,null);bench.selection=U.Button(panel.transform,"TestOriginalSelection","返回原选关",1390,815,450,85,null);
        panel.gameObject.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root,"Assets/Project/Resources/Reforge/EditableTestBench.prefab");UnityEngine.Object.DestroyImmediate(root);U.Baking=false;ReforgeMagnetTools.MergeBench();
    }
    public static void PatchFarmObstaclesAndBuildWindows()
    {
        const string path="Assets/Project/Prefabs/Reforged/Level1.prefab";var root=PrefabUtility.LoadPrefabContents(path);
        try{
            var game=root.GetComponent<ReforgeGame>();var geometry=game.navigation.transform.Find("可编辑通行区域与障碍");
            foreach(var box in new[]{new Rect(3525,1200,50,150),new Rect(3525,1670,50,150),new Rect(3525,1350,50,320)}){
                string name="围栏通行阻挡_"+box.y;var child=geometry.Find(name);ReforgeWalkRegion region;
                if(child==null){var go=new GameObject(name,typeof(RectTransform),typeof(ReforgeWalkRegion));go.transform.SetParent(geometry,false);region=go.GetComponent<ReforgeWalkRegion>();}else region=child.GetComponent<ReforgeWalkRegion>();
                region.blocked=true;region.polygon=new[]{new Vector2(box.xMin,box.yMin),new Vector2(box.xMax,box.yMin),new Vector2(box.xMax,box.yMax),new Vector2(box.xMin,box.yMax)};
                if(box.y==1350)game.farmYard.gateBlocker=region;
            }
            game.navigation.RefreshRegions();PrefabUtility.RecordPrefabInstancePropertyModifications(game.farmYard);PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
        var art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
        U.Baking=true;U.Surface=art.parchment;
        foreach(string id in new[]{"Index","Level1","Level2","Level3","Level4","Level5"}){
            string prefabPath="Assets/Project/Prefabs/Reforged/"+id+".prefab";var editable=PrefabUtility.LoadPrefabContents(prefabPath);
            try{U.Begin();var design=editable.GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");var header=U.Panel(design,"全屏顶栏底",0,0,1920,175,U.Paper);var footer=U.Panel(design,"全屏底栏底",0,918,1920,162,U.Paper);header.transform.SetAsFirstSibling();footer.transform.SetSiblingIndex(1);
                foreach(var stage in editable.GetComponentsInChildren<ReforgeRoadStage>(true)){stage.entry=new Vector2(960,-820);var label=stage.GetComponentsInChildren<Text>(true).FirstOrDefault(t=>t.name=="路口进度");if(label!=null){label.rectTransform.anchoredPosition=new Vector2(40,-815);PrefabUtility.RecordPrefabInstancePropertyModifications(label.rectTransform);}PrefabUtility.RecordPrefabInstancePropertyModifications(stage);}
                if(id=="Level3"){var hud=design.Find("全屏浮动操作栏");U.Button(hud,"RoadObserveQuick","观察路边",370,940,240,65,null);U.Button(hud,"RoadMapQuick","对照残图",640,940,240,65,null);}
                var game=editable.GetComponent<ReforgeGame>();if(id=="Level2"){
                    var geometry=game.navigation.transform.Find("可编辑通行区域与障碍");var child=geometry.Find("庖厨案板_禁止");ReforgeWalkRegion region;if(child==null){var go=new GameObject("庖厨案板_禁止",typeof(RectTransform),typeof(ReforgeWalkRegion));go.transform.SetParent(geometry,false);region=go.GetComponent<ReforgeWalkRegion>();}else region=child.GetComponent<ReforgeWalkRegion>();region.blocked=true;region.polygon=new[]{new Vector2(630,600),new Vector2(1190,600),new Vector2(1190,720),new Vector2(630,720)};game.navigation.RefreshRegions();
                }if(id=="Level1"){var field=game.navigation.GetComponentsInChildren<ReforgeWalkRegion>(true).First(r=>r.name=="农田_禁止");field.polygon=new[]{new Vector2(3900,550),new Vector2(5400,550),new Vector2(5400,1330),new Vector2(3900,1330)};}
                PrefabUtility.SaveAsPrefabAsset(editable,prefabPath);
            }finally{PrefabUtility.UnloadPrefabContents(editable);}
        }
        U.Baking=false;MakeTestBench(art);BuildWindows();
    }
}
