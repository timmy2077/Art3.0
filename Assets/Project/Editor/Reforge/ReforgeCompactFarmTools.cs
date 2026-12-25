using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

/// <summary>Only authors Unity assets. Never calls a player build or archive operation.</summary>
public static class ReforgeCompactFarmTools
{
    public const string Output = "Artifacts/Reforge/CompactFarmQA";
    private const string Farm = "Assets/Project/Prefabs/Reforged/Level1.prefab";
    private const string Parts = "Assets/Project/Prefabs/Reforged/Parts/Level1/";
    [MenuItem("尘封砖语/修订/第一关重绘与总面积两倍（不打包）")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Import("Assets/Project/Resources/Reforge/Art/farm-stone.png",4096);
        Import("Assets/Project/Art/Environment/FirstFarm/fence-scene.png",2048);
        Import("Assets/Project/Art/Environment/FirstFarm/fence-post.png",1024);
        Import("Assets/Project/Art/Environment/FirstFarm/fence-rail.png",1024);
        var art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
        UseNormalizedCowArt(art);
        art.farmFence=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Art/Environment/FirstFarm/fence-scene.png");
        art.farmFencePost=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Art/Environment/FirstFarm/fence-post.png");
        art.farmFenceRail=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Art/Environment/FirstFarm/fence-rail.png");
        if(art.farmFence==null||art.farmFencePost==null||art.farmFenceRail==null)throw new InvalidOperationException("原版木栅栏素材缺失：fence="+(art.farmFence!=null)+", post="+(art.farmFencePost!=null)+", rail="+(art.farmFenceRail!=null));
        EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
        var root=PrefabUtility.LoadPrefabContents(Farm);
        try
        {
            var game=root.GetComponent<ReforgeGame>();game.mapDimensions=ReforgeFarmLayout.Size;game.playerStart=ReforgeFarmLayout.Start;
            var world=(RectTransform)game.navigation.transform;world.sizeDelta=game.mapDimensions;world.anchoredPosition=Vector2.zero;Baseline(world);game.navigation.mapSize=game.mapDimensions;
            Remove(world.Find("地图地面"));
            var painting=world.Find("场景背景").GetComponent<Image>();painting.sprite=art.backgrounds[0];painting.type=Image.Type.Simple;painting.preserveAspect=false;painting.rectTransform.sizeDelta=game.mapDimensions;painting.rectTransform.localScale=Vector3.one;Baseline(painting.rectTransform);painting.GetComponent<ReforgeViewNode>().sourceSprite=art.backgrounds[0];
            var details=(RectTransform)world.Find("场景状态与调查点");foreach(Transform child in details.Cast<Transform>().ToArray())Remove(child);details.sizeDelta=game.mapDimensions;Baseline(details);details.GetComponent<ReforgeCoordinateSpace>().scale=new Vector2(game.mapDimensions.x/1275,game.mapDimensions.y/850);
            var player=world.Find("重绘主角").GetComponent<RectTransform>();player.anchoredPosition=game.playerStart;Baseline(player);
            Remove(world.Find("可编辑通行区域与障碍"));Remove(world.Find("牧场_栅栏牛群与目标"));game.AuthorFarmGeometryOnly();
            PrefabUtility.SaveAsPrefabAssetAndConnect(game.farmYard.closedGateVisual,Parts+"Environment/牛栏门_原版木栅栏.prefab",InteractionMode.AutomatedAction);
            var fences=game.farmYard.penRoot;PrefabUtility.SaveAsPrefabAssetAndConnect(fences.gameObject,Parts+"Environment/牛栏_原版木栅栏.prefab",InteractionMode.AutomatedAction);
            PrefabUtility.SaveAsPrefabAssetAndConnect(game.farmYard.gameObject,Parts+"Environment/牧场_栅栏牛群与目标.prefab",InteractionMode.AutomatedAction);
            game.AuthorFarmDetailsOnly();
            var design=root.GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");Remove(design.Find("界面_map_0"));game.AuthorFarmMapOnly();
            PrefabUtility.SaveAsPrefabAssetAndConnect(design.Find("界面_map_0").gameObject,Parts+"UI/Story/界面_map_0.prefab",InteractionMode.AutomatedAction);
            Remove(design.Find("界面_cows_0"));game.AuthorFarmCowPanelOnly();PrefabUtility.SaveAsPrefabAssetAndConnect(design.Find("界面_cows_0").gameObject,Parts+"UI/Puzzles/界面_cows_0.prefab",InteractionMode.AutomatedAction);
            game.navigation.RefreshRegions();PrefabUtility.SaveAsPrefabAsset(root,Farm);
            RenderOverview(game);
        }
        finally{U.Baking=false;PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();File.WriteAllText(Output+"/APPLIED.txt","2700x1536 twice original area. Full-body cow navigation, foot anchors, real feed following; 320-unit visible entrance with shared gate; movable pen contains colliders and target markers. Original selected painting preserved. No player build or archive.");
    }
    public static void UseNormalizedCowArt(ReforgeArtCatalog art)
    {
        const string folder="Assets/Project/Art/Environment/FirstFarm/CowsNormalized/";
        var white=AssetDatabase.LoadAssetAtPath<Sprite>(folder+"white_idle.png");var black=AssetDatabase.LoadAssetAtPath<Sprite>(folder+"black_idle.png");
        if(white==null||black==null)return;
        art.cows=new[]{white,black};
        art.whiteCowFrames=Directory.GetFiles(folder,"white_run_*.png").OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).ToArray();
        art.blackCowFrames=Directory.GetFiles(folder,"black_run_*.png").OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).ToArray();
    }
    private static void Import(string path,int maximum)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureShape=TextureImporterShape.Texture2D;importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=maximum;importer.textureCompression=TextureImporterCompression.Uncompressed;
        var android=importer.GetPlatformTextureSettings("Android");android.name="Android";android.overridden=true;android.maxTextureSize=maximum==4096?2048:maximum;android.format=TextureImporterFormat.ASTC_6x6;importer.SetPlatformTextureSettings(android);importer.SaveAndReimport();
    }
    private static void Baseline(RectTransform rect){var node=rect.GetComponent<ReforgeViewNode>();if(node!=null){node.sourcePosition=rect.anchoredPosition;node.sourceSize=rect.sizeDelta;}}
    private static void Remove(Transform child){if(child==null)return;if(PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))PrefabUtility.UnpackPrefabInstance(child.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);UnityEngine.Object.DestroyImmediate(child.gameObject);}
    public static void PreviewSaved()
    {
        var root=PrefabUtility.LoadPrefabContents(Farm);try{RenderOverview(root.GetComponent<ReforgeGame>());}finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    public static void PreviewGame(ReforgeGame game,string filename){RenderOverview(game,filename);}
    private static void RenderOverview(ReforgeGame game,string filename="farm-overview.png")
    {
        var canvasGo=new GameObject("只用于场景预览",typeof(RectTransform),typeof(Canvas));var cameraGo=new GameObject("场景预览相机",typeof(Camera));RenderTexture texture=null;Texture2D pixels=null;var previous=RenderTexture.active;
        try
        {
            canvasGo.layer=30;var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var rect=(RectTransform)canvas.transform;rect.pivot=new Vector2(0,1);rect.sizeDelta=ReforgeFarmLayout.Size;rect.position=Vector3.zero;rect.localScale=Vector3.one;
            var world=UnityEngine.Object.Instantiate(game.navigation.gameObject,rect,false);((RectTransform)world.transform).anchoredPosition=Vector2.zero;foreach(var t in world.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            var camera=cameraGo.GetComponent<Camera>();camera.cullingMask=1<<30;camera.orthographic=true;camera.orthographicSize=768;camera.aspect=2700f/1536;camera.nearClipPlane=.01f;camera.farClipPlane=5000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.transform.position=new Vector3(1350,-768,-10);canvas.worldCamera=camera;
            texture=new RenderTexture(1800,1024,24);camera.targetTexture=texture;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=texture;pixels=new Texture2D(1800,1024,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1800,1024),0,0);pixels.Apply();File.WriteAllBytes(Output+"/"+filename,pixels.EncodeToPNG());
        }
        finally{RenderTexture.active=previous;cameraGo.GetComponent<Camera>().targetTexture=null;if(texture!=null){texture.Release();UnityEngine.Object.DestroyImmediate(texture);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(canvasGo);UnityEngine.Object.DestroyImmediate(cameraGo);}
    }
}

