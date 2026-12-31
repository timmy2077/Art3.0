using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static partial class ReforgeTools
{
    public const string ArtRoot="Assets/Project/Resources/Reforge/Art/";
    public const string SceneRoot="Assets/Project/Scenes/Reforged/";
    private const string Output="Artifacts/Reforge";
    private static double nextPoll;
    private static bool rebuildEditable;
    public static void RebuildEditableForValidation(){rebuildEditable=true;try{Install();}finally{rebuildEditable=false;}}
    public static void RebuildAndBuildEditableWindows(){RebuildEditableForValidation();BuildWindows();}
    public static void RefreshEditableHomeAndBuildWindows(){rebuildEditable=true;try{MakeScene("Index",true,false,1,AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset"));}finally{rebuildEditable=false;}BuildWindows();}
    public static void RefreshEditableRoadAndBuildWindows(){rebuildEditable=true;try{MakeScene("Level3",false,false,3,AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset"));}finally{rebuildEditable=false;}PatchFarmObstaclesAndBuildWindows();}
    public static void RepairInkCanvasRenderers()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        int repaired=0;
        foreach(string path in Directory.GetFiles("Assets/Project/Prefabs/Reforged","*.prefab",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')))
        {
            var root=PrefabUtility.LoadPrefabContents(path);bool dirty=false;
            try
            {
                foreach(var ink in root.GetComponentsInChildren<DustBricks.Reforge.ReforgeInkPath>(true))
                {
                    if(ink.GetComponent<CanvasRenderer>()==null){ink.gameObject.AddComponent<CanvasRenderer>();dirty=true;repaired++;}
                }
                if(dirty)PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        AssetDatabase.SaveAssets();Directory.CreateDirectory(Output);File.WriteAllText(Output+"/ink-canvas-repair.txt","repaired="+repaired+" utc="+DateTime.UtcNow.ToString("o"));
    }    public static void RefreshEditableKitchen(){var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");rebuildEditable=true;try{MakeScene("Level2",false,false,2,catalog);}finally{rebuildEditable=false;}}
    public static void RefreshEditableKitchenAndBuildWindows(){var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");foreach(string id in new[]{"chef_left","chef_right","chef_table"}){string path=ArtRoot+id+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureShape=TextureImporterShape.Texture2D;importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();}catalog.chefParts=new[]{Sprite("chef_left"),Sprite("chef_right"),Sprite("chef_table")};EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();rebuildEditable=true;try{MakeScene("Level2",false,false,2,catalog);}finally{rebuildEditable=false;}BuildWindows();}
    [MenuItem("尘封砖语/重制/打开重制主页")]
    public static void OpenHome()
    {
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(SceneRoot+"Index.unity",OpenSceneMode.Single);
    }
    static ReforgeTools(){EditorApplication.update+=Poll;}
    private static void Poll()
    {
        if(EditorApplication.timeSinceStartup<nextPoll||EditorApplication.isCompiling||EditorApplication.isUpdating)return;nextPoll=EditorApplication.timeSinceStartup+1;
        string request=Output+"/command.txt";if(!File.Exists(request))return;
        string action=File.ReadAllText(request).Trim();File.Delete(request);
        try{
            if(action=="guest-seats-install")ReforgeGuestSeatingTools.Apply();if(action=="guest-seats-verify")ReforgeGuestSeatingVerification.Run();
            if(action=="farm-hud-compact")ReforgeStoneHudTools.ApplyCompactTopBar();
            if(action=="farm-hud-compact-verify")ReforgeStoneHudVerification.VerifyCompactPrefab();
            if(action=="repair-ink-canvas")ReforgeTools.RepairInkCanvasRenderers();if(action=="smoke-rebuild")ReforgeTools.RefreshEditableKitchen();if(action=="smoke-prefabs-15")SmokePrefabAuthoring.Run();if(action=="smoke-blocked-rules-verify")SmokePrefabAuthoring.VerifyBlockedRulesOnly();if(action=="shared-ui-install")ReforgeSharedUITools.Install();if(action=="shared-ui-verify")ReforgeSharedUITools.Verify();
            if(action=="status"){Directory.CreateDirectory(Output);File.WriteAllText(Output+"/status.txt","play="+EditorApplication.isPlaying+" scene="+SceneManager.GetActiveScene().path+" utc="+DateTime.UtcNow.ToString("o"));}
            if(action=="farm-drainage-install")ReforgeFarmDrainageTools.Install();
            if(action=="farm-drainage-qa")ReforgeFarmDrainageTools.BuildQA();
            if(action=="third-journey-install")ThirdJourneyTools.Install();
            if(action=="third-journey-validate")ThirdJourneyTools.Validate();
            if(action=="sensory-install")ThirdJourneySensoryTools.Install();
            if(action=="sensory-install-qa")ThirdJourneySensoryTools.InstallAndBuild();
            if(action=="sensory-qa")ThirdJourneySensoryTools.BuildQA();
            if(action=="nosave-install")ReforgeNoSaveTools.Install();
            if(action=="nosave-qa")ReforgeNoSaveTools.BuildQA();
            if(action=="install")Install();if(action=="validate")Validate();if(action=="windows")BuildWindows();if(action=="android")BuildAndroid();
        }catch(Exception e){File.WriteAllText(Output+"/ERROR.txt",e.ToString());Debug.LogException(e);}
    }

    [MenuItem("尘封砖语/重制/安装五关与界面")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        if(Application.isBatchMode&&string.IsNullOrEmpty(SceneManager.GetActiveScene().path))EditorSceneManager.OpenScene("Assets/Project/Scenes/Start.unity",OpenSceneMode.Single);
        Directory.CreateDirectory(Output);Directory.CreateDirectory(SceneRoot);Directory.CreateDirectory("Assets/Project/Prefabs/Reforged");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(string file in Directory.GetFiles(ArtRoot,"*.png")){
            var importer=AssetImporter.GetAtPath(file.Replace('\\','/')) as TextureImporter;if(importer==null)continue;
            importer.textureShape=TextureImporterShape.Texture2D;importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
            importer.maxTextureSize=file.Contains("idle_")||file.Contains("run_")?512:2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;
            var android=importer.GetPlatformTextureSettings("Android");android.name="Android";android.overridden=true;android.maxTextureSize=file.Contains("idle_")||file.Contains("run_")?512:1024;android.format=TextureImporterFormat.ASTC_6x6;android.compressionQuality=75;importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }
        string catalogPath="Assets/Project/Resources/Reforge/Catalog.asset";var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>(catalogPath);
        if(catalog==null){catalog=ScriptableObject.CreateInstance<ReforgeArtCatalog>();AssetDatabase.CreateAsset(catalog,catalogPath);}
        catalog.bodyFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Project/Fonts/SettingsYaHei.ttf");catalog.titleFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Project/Fonts/SettingsKaiTi.ttf");
        string[] bg={"farm","kitchen","road","stars","memory"};string[] primary={"gengzhong","paochu","yishi","sishen","muzhu"};string[] secret={"caisang","qipanwu","shoulie","yuren","fengque"};
        for(int i=0;i<5;i++){catalog.backgrounds[i]=Sprite(bg[i]+"-stone");catalog.mainBricks[i]=Sprite("main_"+primary[i]);catalog.secretBricks[i]=Sprite("secret_"+secret[i]);catalog.actors[i]=Sprite("actor_"+(i+1));}
        for(int i=0;i<4;i++){catalog.memoryPeople[i]=Sprite("person_"+i);catalog.gods[i]=Sprite("god_"+i);}
        for(int i=0;i<8;i++){catalog.idle[i]=Sprite("idle_"+(i+1).ToString("00"));catalog.run[i]=Sprite("run_"+(i+1).ToString("00"));}
        catalog.cows[0]=Sprite("cow_white");catalog.cows[1]=Sprite("cow_black");catalog.parchment=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"parchment.png");
        catalog.farmFence=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Art/Environment/FirstFarm/fence-scene.png");catalog.farmFencePost=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Art/Environment/FirstFarm/fence-post.png");catalog.farmFenceRail=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Art/Environment/FirstFarm/fence-rail.png");
        catalog.chefParts=new[]{Sprite("chef_left"),Sprite("chef_right"),Sprite("chef_table")};
        catalog.whiteCowFrames=Directory.GetFiles("Assets/Project/Art/Props/Animals/白牛","*.png").OrderBy(p=>p).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).Where(s=>s!=null).ToArray();
        catalog.blackCowFrames=Directory.GetFiles("Assets/Project/Art/Props/Animals/黑牛","*.png").OrderBy(p=>p).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).Where(s=>s!=null).ToArray();
        ReforgeCompactFarmTools.UseNormalizedCowArt(catalog);
        EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
        MakeScene("Index",true,false,1,catalog);RestoreSelection();MakeTestBench(catalog);
        for(int i=1;i<=5;i++)MakeScene("Level"+i,false,false,i,catalog);
        var scenes=new List<EditorBuildSettingsScene>{new EditorBuildSettingsScene(SceneRoot+"Index.unity",true)};
        if(File.Exists("Assets/Project/Scenes/Start.unity"))scenes.Add(new EditorBuildSettingsScene("Assets/Project/Scenes/Start.unity",true));
        scenes.Add(new EditorBuildSettingsScene("Assets/Project/Scenes/Select.unity",true));for(int i=1;i<=5;i++)scenes.Add(new EditorBuildSettingsScene(SceneRoot+"Level"+i+".unity",true));EditorBuildSettings.scenes=scenes.ToArray();
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;PlayerSettings.allowedAutorotateToPortrait=PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;PlayerSettings.resizableWindow=true;
        RegisterCollection(catalog);AssetDatabase.SaveAssets();Validate();File.WriteAllText(Output+"/INSTALLED.txt","Installed five reforged chapters, home and selection. Original scene assets retained.\n"+DateTime.UtcNow.ToString("o"));
    }
    private static Sprite Sprite(string id){var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+id+".png");if(sprite==null)throw new InvalidOperationException("缺少重制美术资源 "+id);return sprite;}
    private static void MakeScene(string name,bool home,bool menu,int chapter,ReforgeArtCatalog art)
    {
        if(Application.isBatchMode&&string.IsNullOrEmpty(SceneManager.GetActiveScene().path))EditorSceneManager.OpenScene("Assets/Project/Scenes/Start.unity",OpenSceneMode.Single);
        Scene previous=SceneManager.GetActiveScene();Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
        try{
            string prefabPath="Assets/Project/Prefabs/Reforged/"+name+".prefab";
            var editable=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if(!rebuildEditable&&editable!=null&&editable.GetComponent<ReforgeGame>()!=null&&editable.GetComponent<ReforgeGame>().editablePrefab){PrefabUtility.InstantiatePrefab(editable,scene);EditorSceneManager.SaveScene(scene,SceneRoot+name+".unity");return;}
            var root=new GameObject("尘封砖语_"+name);var game=root.AddComponent<ReforgeGame>();game.home=home;game.menu=menu;game.chapter=chapter;game.art=art;
            if(chapter==1&&!home&&!menu){game.mapDimensions=ReforgeFarmLayout.Size;game.playerStart=ReforgeFarmLayout.Start;}
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.transform.SetParent(root.transform,false);camera.tag="MainCamera";camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            new GameObject("交互事件",typeof(UnityEngine.EventSystems.EventSystem),typeof(UnityEngine.EventSystems.StandaloneInputModule)).transform.SetParent(root.transform,false);
            game.BakeEditable();
            SaveEditableParts(game,name);
            var saved=PrefabUtility.SaveAsPrefabAsset(root,"Assets/Project/Prefabs/Reforged/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);PrefabUtility.InstantiatePrefab(saved,scene);EditorSceneManager.SaveScene(scene,SceneRoot+name+".unity");
        }finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
    }
    private static void RegisterCollection(ReforgeArtCatalog art)
    {
        const string path="Assets/Project/Prefabs/RecordUI.prefab";if(!File.Exists(path))return;
        GameObject root=PrefabUtility.LoadPrefabContents(path);
        try{
            var record=root.GetComponent<RecordWindow>();if(record==null)return;var so=new SerializedObject(record);var bricks=so.FindProperty("bricks");if(bricks==null)return;
            for(int i=0;i<10;i++){
                string id=i<5?ReforgeRules.BrickIds[i]:ReforgeRules.EggIds[i-5];int index=-1;
                for(int j=0;j<bricks.arraySize;j++)if(bricks.GetArrayElementAtIndex(j).FindPropertyRelative("id").stringValue==id){index=j;break;}
                if(index<0){index=bricks.arraySize;bricks.InsertArrayElementAtIndex(index);}
                var item=bricks.GetArrayElementAtIndex(index);item.FindPropertyRelative("id").stringValue=id;
                item.FindPropertyRelative("displayName").stringValue=i<5?new[]{"耕种图","庖厨图","驿使图","四神图","墓主图"}[i]:ReforgeRules.EggTitles[i-5];
                item.FindPropertyRelative("sprite").objectReferenceValue=i<5?art.mainBricks[i]:art.secretBricks[i-5];
                var detail=item.FindPropertyRelative("detailSprite");if(detail!=null)detail.objectReferenceValue=i<5?art.mainBricks[i]:art.secretBricks[i-5];
                if(i>=5){SetString(item,"imageCaption","游戏创作插画，参考真实画像砖题材");SetString(item,"era","题材参考汉及魏晋时期");SetString(item,"excavationSite","具体参考文物见项目素材来源说明");SetString(item,"currentCollection","以对应文物正式资料为准");SetString(item,"interpretation","在对应关卡调查隐藏线索后获得。画面为游戏创作，不作为考古复原或真实墓主传记。");SetString(item,"sources","项目修改方案及彩蛋砖画来源说明，见 Assets/Project/Documentation。");}
            }
            so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    private static void SetString(SerializedProperty item,string name,string value){var p=item.FindPropertyRelative(name);if(p!=null)p.stringValue=value;}

    [MenuItem("尘封砖语/重制/验证五关规则与资源")]
    public static void Validate()
    {
        Directory.CreateDirectory(Output);var report=new List<string>();CheckRules(report);
        var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");Require(catalog!=null,"art catalog");
        Require(catalog.bodyFont!=null&&catalog.titleFont!=null,"fonts");
        Require(catalog.chefParts!=null&&catalog.chefParts.Length==3&&catalog.chefParts.All(s=>s!=null),"two chefs and worktable");
        foreach(var group in new[]{catalog.backgrounds,catalog.mainBricks,catalog.secretBricks,catalog.actors,catalog.memoryPeople,catalog.idle,catalog.run,catalog.cows,catalog.gods})Require(group.All(s=>s!=null),"sprite group");
        foreach(string name in new[]{"Index","Level1","Level2","Level3","Level4","Level5"})Require(File.Exists(SceneRoot+name+".unity"),"scene "+name);
        Require(File.Exists("Assets/Project/Scenes/Select.unity"),"original selection");
        report.Add("PASS art catalog and all seven reforged scenes");File.WriteAllLines(Output+"/VALIDATION.txt",report);Debug.Log("[Reforge] "+string.Join("\n",report));
    }
    public static void CheckRules(List<string> report)
    {
        var s=ReforgeRules.Create(1);Require(!ReforgeRules.Apply(s,"cow.send",0).success,"cows blocked before drainage");
        ReforgeWaterGridFixtures.Set(s,0);Do(s,"water.test");Require(s.done[0]&&!s.done[1],"wheel starts before manual latch");Do(s,"water.latch");ReforgeWaterGridFixtures.Set(s,1);Do(s,"water.test");Require(s.done[2]&&s.done[1],"drain without losing latch");
        Do(s,"gate.toggle",1);Do(s,"cow.send",1);Do(s,"gate.toggle",0);Require(!ReforgeRules.Apply(s,"cow.send",0).success,"near cow blocks far cow");Do(s,"cow.return",1);Do(s,"cow.send",0);Do(s,"cow.send",1);Do(s,"plough.connect");Require(ReforgeRules.MainReady(s),"farm complete");ReforgeWaterGridFixtures.Set(s,2);Do(s,"water.test");Do(s,"egg.collect");report.Add("PASS farm port graph, manual latch, causal drainage, reversible cattle order and exclusive secret branch");
        s=ReforgeRules.Create(2);Require(!ReforgeRules.Apply(s,"rubbing").success,"cannot rub without paper and charcoal");for(int i=0;i<ReforgeRules.SmokeBoardCount;i++)s.values[ReforgeRules.SmokeBoardStart+i]=ReforgeRules.SmokeSolution[i];Do(s,"stove.fire");s.values[3]=1;s.values[4]=3;Do(s,"vase.open");Do(s,"rubbing");for(int i=0;i<3;i++){Do(s,"seat.set",i*4+ReforgeRules.KitchenSeats[i]);Do(s,"vessel.set",i*4+i);}Do(s,"seat.check");Do(s,"vessel.check");Require(!ReforgeRules.Apply(s,"banquet.beat",2).success&&s.values[11]==0,"sequence failure local");for(int i=0;i<3;i++)Do(s,"banquet.beat",i);foreach(int b in new[]{0,1,0,0,1})Do(s,"egg.drum",b);Require(s.egg&&ReforgeRules.MainReady(s),"kitchen chain");report.Add("PASS kitchen stove, jug, rubbing, placement, ordered actions, drum secret");
        s=ReforgeRules.Create(3);for(int i=0;i<6;i++){int previous=i;s.node=i;int wrong=(ReforgeRules.RoadAnswers[i]+1)%ReforgeRules.RoadCounts[i];DoNotThrowRoad(s,wrong);Require(s.node==0,"wrong route returns to first scene "+i);s.node=previous;s.values[0]=0;Do(s,"road.choose",ReforgeRules.RoadAnswers[i]);}Require(ReforgeRules.MainReady(s),"courier arrives");Do(s,"road.revisit");Do(s,"road.secret");Do(s,"road.collect");Require(s.node==3&&s.values[3]==6&&s.egg,"secret returns to sand with checkpoint retained");Do(s,"road.choose",0);Require(s.node==6&&s.egg,"left road resumes retained checkpoint");report.Add("PASS six three-way junctions, wrong branches reset to start, optional roadside relic and revisit");
        s=ReforgeRules.Create(4);Require(!ReforgeRules.Apply(s,"north.check").success,"wrong north rejected");s.values[0]=1;Do(s,"north.check");Require(!ReforgeRules.Apply(s,"north.rotate").success&&s.done[0],"north locks");for(int i=0;i<4;i++)Do(s,"god.place",i*4+ReforgeRules.GodPositions[i]);Require(!ReforgeRules.Apply(s,"god.check").success,"wrong heads rejected");for(int i=0;i<4;i++)s.values[5+i]=ReforgeRules.GodHeads[i];Require(!ReforgeRules.Apply(s,"god.check").success,"central dial cannot bypass four gallery trails");Do(s,"wing.overlay");Do(s,"shell.overlay");for(int i=0;i<4;i++){Do(s,"star.path",i,ReforgeRules.StarPaths[i]);Require(ReforgeRules.Apply(s,"star.letters",i,ReforgeRules.StarLetterPaths[i]).success,"letter grid path "+i);}Do(s,"god.check");Do(s,"egg.flip");Do(s,"egg.overlay");Require(ReforgeRules.MainReady(s)&&s.egg,"stars final");report.Add("PASS north calibration, positions, required gallery trails, A-I letter grids, independent head orientation, secret");
        s=ReforgeRules.Create(5);for(int i=0;i<4;i++)Do(s,"identity.set",i*4+i);Do(s,"identity.check");int[] parallel={0,0,1,1,2};for(int i=0;i<5;i++)Do(s,"event.set",i*4+parallel[i]);Do(s,"event.check");Require(ReforgeRules.TimelineValid(new[]{0,1,2,2,3}),"alternative legal timing");Require(!ReforgeRules.TimelineValid(new[]{0,0,2,1,1}),"feast before preparation rejected");int[][] people={new[]{3,0},new[]{2,1},new[]{0,1}};for(int stage=0;stage<3;stage++){for(int slot=0;slot<2;slot++)Do(s,"scene.place",(stage*2+slot)*4+people[stage][slot]);Do(s,"scene.check");}Do(s,"egg.fragments",0,new[]{2,0,1});Require(ReforgeRules.MainReady(s)&&s.egg,"memory final");report.Add("PASS identity, parallel causal events, scene relations, phoenix gate secret");
        for(int chapter=1;chapter<=5;chapter++){var state=ReforgeRules.Create(chapter);var copy=JsonUtility.FromJson<ReforgeState>(JsonUtility.ToJson(state));Require(ReforgeRules.IsValid(copy)&&copy.chapter==chapter,"save round trip");Require(!ReforgeRules.Apply(copy,"finish").success,"premature completion rejected");}report.Add("PASS five save round trips and premature completion checks");
    }
    private static void DoNotThrowRoad(ReforgeState s,int route){ReforgeRules.Apply(s,"road.choose",route);}
    private static void Do(ReforgeState s,string a,int value=0,int[] payload=null){var result=ReforgeRules.Apply(s,a,value,payload);if(!result.success)throw new Exception(a+" failed: "+result.message);}
    private static void Require(bool value,string message){if(!value)throw new Exception("Reforge validation failed: "+message);}

    [MenuItem("尘封砖语/重制/构建 Windows 版本")]
    public static void BuildWindows(){if(!File.Exists("Assets/Project/Resources/Reforge/Catalog.asset"))Install();Validate();Build("Builds/ReforgeWindows/尘封砖语.exe",BuildTarget.StandaloneWindows64);}
    public static void BuildAll(){BuildAndroid();BuildWindows();}
    public static void BuildEditableRelease(){PatchFarmObstaclesAndBuildWindows();BuildAndroid();}
    [MenuItem("尘封砖语/重制/构建 Android APK")]
    public static void BuildAndroid()
    {
        if(!File.Exists("Assets/Project/Resources/Reforge/Catalog.asset"))Install();Validate();
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.dustbricks.reforged");PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel23;
        EditorUserBuildSettings.buildAppBundle=false;Build("Builds/ReforgeAndroid/尘封砖语.apk",BuildTarget.Android);
    }
    private static void Build(string path,BuildTarget target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=path,target=target,options=BuildOptions.None});
        File.WriteAllText(Output+"/BUILD-"+target+".txt",result.summary.result+"\nerrors="+result.summary.totalErrors+"\nsize="+result.summary.totalSize+"\n"+path);if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+target);
    }
}


