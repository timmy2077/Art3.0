using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using DustBricks.Reforge;

public static class ReforgeKitchenTools
{
    private const string Prefab="Assets/Project/Prefabs/Reforged/Level2.prefab";
    private static readonly string Output=Path.GetFullPath("Artifacts/Level2Native");
    [MenuItem("Tools/尘封砖语/第二关/安装原生2D探索与碰撞")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先停止试玩。");
        Directory.CreateDirectory(Output);Directory.CreateDirectory(Path.Combine(Output,"Before"));
        string backup=Path.Combine(Output,"Before","Level2.prefab");if(!File.Exists(backup))File.Copy(Prefab,backup);
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var game=root.GetComponent<ReforgeGame>();
            var native=root.GetComponent<ReforgeKitchenScene>();if(native==null)native=root.AddComponent<ReforgeKitchenScene>();
            native.BuildLayout(game.art);native.ConfigureObjectInteractions();
            foreach(var rect in root.GetComponentsInChildren<RectTransform>(true))
                if(rect.name=="全屏世界视口")rect.gameObject.SetActive(false);
            if(PrefabUtility.SaveAsPrefabAsset(root,Prefab)==null)throw new Exception("Failed to save second chapter prefab");
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Tools/尘封砖语/第二关/验证原生移动与碰撞（不存档）")]
    public static void Verify()
    {
        if(!EditorApplication.isPlaying)throw new InvalidOperationException("物理模拟验证请在播放模式执行；验证不使用正式存档。");
        Directory.CreateDirectory(Output);var report=new List<string>();
        Scene scene=SceneManager.CreateScene("SecondChapterNativeQA",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        bool previousTest=ReforgeGame.TestMode;ReforgeGame.TestMode=true;
        var simulation=Physics2D.simulationMode;Physics2D.simulationMode=SimulationMode2D.Script;
        var qa=new GameObject("第二关物理验证");SceneManager.MoveGameObjectToScene(qa,scene);
        try
        {
            var game=qa.AddComponent<ReforgeGame>();game.chapter=2;
            game.art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");game.LoadState();
            var native=qa.AddComponent<ReforgeKitchenScene>();native.Bind(game);
            var physics=scene.GetPhysicsScene2D();var motor=native.motor;
            Action<bool,string> check=(condition,message)=>{if(!condition)throw new Exception(message);report.Add("PASS "+message);File.WriteAllLines(Path.Combine(Output,"verification.txt"),report);};
            check(motor.GetComponent<RectTransform>()==null,"Player is a normal Transform, independent of Canvas");
            check(motor.body.bodyType==RigidbodyType2D.Dynamic&&motor.body.gravityScale==0,"Dynamic Rigidbody2D with zero gravity");
            int solidCount=0;foreach(var c in native.worldRoot.GetComponentsInChildren<Collider2D>())if(!c.isTrigger&&c.gameObject.layer==30)solidCount++;
            check(solidCount>=14,"Walls, stove, all banquet tables, chopping table and stage have solid Collider2D");
            Vector2 spawn=motor.MapPosition/100;
            foreach(var spot in native.investigations)
            {
                Vector2 approach=native.worldRoot.InverseTransformPoint(spot.approach.position);
                check(native.CanStand(approach),spot.title+" approach is free");
                var route=native.FindRoute(spawn,approach);
                check(route.Count>0&&Vector2.Distance(route[route.Count-1],approach)<.1f,spot.title+" reachable from spawn using physics obstacles");
            }
            FieldInfo input=typeof(ReforgeKitchenMotor).GetField("input",BindingFlags.NonPublic|BindingFlags.Instance);
            MethodInfo tick=typeof(ReforgeKitchenMotor).GetMethod("FixedUpdate",BindingFlags.NonPublic|BindingFlags.Instance);
            Action<Vector2,int> drive=(direction,frames)=>{input.SetValue(motor,direction);for(int i=0;i<frames;i++){tick.Invoke(motor,null);physics.Simulate(.02f);}};
            motor.Teleport(new Vector2(960,-870));drive(Vector2.right,30);
            check(motor.MapPosition.x>1100,"Free horizontal movement changes native body position");
            motor.Teleport(new Vector2(960,-870));drive(Vector2.up,120);
            check(motor.MapPosition.y< -750&&motor.MapPosition.y> -770,"Chopping table collider blocks upward movement at its visible front");
            motor.Teleport(new Vector2(400,-850));drive(Vector2.left,160);
            check(motor.MapPosition.x>55&&motor.MapPosition.x<85,"Left wall stops the player leaving the scene");
            motor.Teleport(new Vector2(960,-870));var overlay=new GameObject("QAOverlay",typeof(RectTransform));overlay.transform.SetParent(qa.transform,false);
            var overlayField=typeof(ReforgeGame).GetField("overlay",BindingFlags.NonPublic|BindingFlags.Instance);overlayField.SetValue(game,overlay.transform);
            drive(Vector2.right,20);
            check(Vector2.Distance(motor.MapPosition,new Vector2(960,-870))<1,"Overlay blocks native movement");
            overlayField.SetValue(game,null);
            motor.Teleport(new Vector2(960,-870));
            input.SetValue(motor,Vector2.zero);
            typeof(ReforgeKitchenMotor).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(motor,null);
            foreach(var spot in native.investigations)
            {
                motor.Teleport(new Vector2(960,-870));bool reached=false;
                Vector2 goal=native.worldRoot.InverseTransformPoint(spot.approach.position);
                motor.Go(goal*100,()=>reached=true);
                for(int frame=0;frame<1600&&!reached;frame++){tick.Invoke(motor,null);physics.Simulate(.02f);}
                check(reached&&Vector2.Distance(motor.MapPosition/100,goal)<.1f,spot.title+" actual Rigidbody2D route reaches its arrival callback");
            }
            motor.Teleport(new Vector2(960,-870));
            typeof(ReforgeKitchenMotor).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(motor,null);
            native.RefreshNearbyLabels();
            native.sceneCamera.orthographicSize=5.4f;
            var texture=new RenderTexture(1536,864,24);native.sceneCamera.targetTexture=texture;native.sceneCamera.Render();
            var before=RenderTexture.active;RenderTexture.active=texture;
            var picture=new Texture2D(1536,864,TextureFormat.RGB24,false);picture.ReadPixels(new Rect(0,0,1536,864),0,0);picture.Apply();
            File.WriteAllBytes(Path.Combine(Output,"native-scene-preview.png"),picture.EncodeToPNG());
            RenderTexture.active=before;native.sceneCamera.targetTexture=null;UnityEngine.Object.DestroyImmediate(picture);UnityEngine.Object.DestroyImmediate(texture);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            var installed=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            installed.transform.position=new Vector3(40,0,0);
            try
            {
                var uiGame=installed.GetComponent<ReforgeGame>();
                ReforgeUI.Baking=false;ReforgeUI.Begin();ReforgeUI.Font=uiGame.art.bodyFont;ReforgeUI.TitleFont=uiGame.art.titleFont;ReforgeUI.Surface=uiGame.art.parchment;
                uiGame.LoadState();
                typeof(ReforgeGame).GetMethod("BuildShell",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(uiGame,null);
                typeof(ReforgeGame).GetMethod("BuildChapter",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(uiGame,null);
                check(uiGame.Walker!=null&&uiGame.Walker.kitchenMotor!=null,"Installed prefab uses native player through the real chapter startup");
                check(!uiGame.DesignRoot.Find("全屏世界视口").gameObject.activeSelf,"Legacy Canvas world stays inactive");
                foreach(string panel in new[]{"smoke","vase","rubbing","seats","vessels","dialogue","drums","map","pause"})
                {
                    uiGame.Open(panel);
                    check(uiGame.HasOpenOverlay&&uiGame.Walker.blocked,panel+" Canvas panel opens and locks movement");
                    uiGame.Close();
                    check(!uiGame.HasOpenOverlay&&!uiGame.Walker.blocked,panel+" closes and releases movement");
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(installed);}
            File.WriteAllLines(Path.Combine(Output,"verification.txt"),report);
        }
        finally
        {
            Physics2D.simulationMode=simulation;ReforgeGame.TestMode=previousTest;
            UnityEngine.Object.DestroyImmediate(qa);SceneManager.UnloadSceneAsync(scene);
        }
    }
}
