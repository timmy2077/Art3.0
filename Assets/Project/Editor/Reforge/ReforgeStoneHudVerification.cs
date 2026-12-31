using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ReforgeStoneHudVerification
{
    private const string Key="Reforge.StoneHudQA",Output="Artifacts/Reforge/FarmHUD";
    private static IEnumerator runner;
    private static readonly List<string> report=new List<string>();
    static ReforgeStoneHudVerification(){EditorApplication.update+=Update;Application.logMessageReceived+=Log;}
    public static void Verify()
    {
        Directory.CreateDirectory(Output);foreach(string f in new[]{"PASS.txt","FAILED.txt","ERRORS.txt"})if(File.Exists(Output+"/"+f))File.Delete(Output+"/"+f);
        SessionState.SetBool(Key,true);SessionState.SetBool(Key+".stop",false);SessionState.SetString(Key+".start",DateTime.UtcNow.ToString("o"));
        EditorSceneManager.OpenScene("Assets/Project/Scenes/Reforged/Level1.unity",OpenSceneMode.Single);EditorApplication.EnterPlaymode();
    }
    public static void VerifyCompactPrefab()
    {
        Directory.CreateDirectory(Output);
        var root=PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/Reforged/Level1.prefab");
        bool oldTest=ReforgeGame.TestMode,oldStrict=ReforgeUI.StrictValidation,oldBaking=ReforgeUI.Baking;
        try{
            ReforgeGame.TestMode=true;ReforgeUI.Baking=false;ReforgeUI.StrictValidation=true;ReforgeUI.Begin();
            var game=root.GetComponent<ReforgeGame>();
            ReforgeUI.Font=game.art.bodyFont;ReforgeUI.TitleFont=game.art.titleFont;ReforgeUI.Surface=game.art.parchment;
            game.LoadState();
            typeof(ReforgeGame).GetMethod("BuildShell",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
            typeof(ReforgeGame).GetMethod("BuildChapter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
            Require(game.Walker!=null&&game.navigation!=null,"First chapter initialized with strict prefab binding");
            var hud=root.GetComponentInChildren<ReforgeExplorationHUD>(true);
            Require(hud.compactTopBar&&hud.journal==null&&hud.evidenceMap==null&&hud.collection==null&&hud.drawer==null&&hud.tools==null,"Removed HUD entries and drawer");
            var buttons=new[]{hud.map,hud.hints,hud.restoration,hud.menu};
            string[] labels={"地图","提示","拼图修复","设置"},screens={"map","hint","restore","settings"};
            for(int i=0;i<buttons.Length;i++){
                var rect=(RectTransform)buttons[i].transform;
                Require(rect.parent==hud.transform&&rect.anchorMin==Vector2.one&&rect.anchorMax==Vector2.one,"Top-right anchored button "+labels[i]);
                Require(buttons[i].GetComponentInChildren<Text>(true).text==labels[i],"Correct button label "+labels[i]);
                if(i>0)Require(rect.anchoredPosition.x>((RectTransform)buttons[i-1].transform).anchoredPosition.x&&Mathf.Abs(rect.anchoredPosition.y-((RectTransform)buttons[0].transform).anchoredPosition.y)<.01f,"Horizontal HUD row");
            }
            Require(hud.menu.transform.Find("手绘图标_设置")!=null&&hud.menu.transform.Find("手绘图标_菜单")==null,"New gear icon");
            typeof(ReforgeExplorationHUD).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(hud,null);
            typeof(ReforgeExplorationHUD).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(hud,null);
            var stone=hud.GetComponent<ReforgeStoneHudView>();
            if(stone!=null)typeof(ReforgeStoneHudView).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(stone,null);
            Capture(game,"compact-top-right.png",1920,1080);
            for(int i=0;i<buttons.Length;i++){
                buttons[i].onClick.Invoke();
                Require(game.HasOpenOverlay&&game.DesignRoot.Find("界面_"+screens[i]+"_0").gameObject.activeSelf,"HUD opens "+screens[i]);
                game.Close();
            }
            File.WriteAllText(Output+"/CompactTopBar-PASS.txt","Strict Level1 initialization and all four HUD button bindings passed. Removed entries absent. "+DateTime.UtcNow.ToString("o"));
        }catch(Exception error){
            File.WriteAllText(Output+"/CompactTopBar-FAILED.txt",error.ToString());throw;
        }finally{ReforgeUI.StrictValidation=oldStrict;ReforgeUI.Baking=oldBaking;ReforgeGame.TestMode=oldTest;ReforgeUI.Begin();PrefabUtility.UnloadPrefabContents(root);}
    }
    private static void Log(string m,string s,LogType t){if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception||t==LogType.Assert))File.AppendAllText(Output+"/ERRORS.txt",m+"\n"+s+"\n");}
    private static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;
        if(SessionState.GetBool(Key+".stop",false)){if(EditorApplication.isPlayingOrWillChangePlaymode)return;SessionState.SetBool(Key,false);EditorApplication.Exit(File.Exists(Output+"/FAILED.txt")?2:0);return;}
        DateTime start;if(DateTime.TryParse(SessionState.GetString(Key+".start",""),out start)&&(DateTime.UtcNow-start.ToUniversalTime()).TotalSeconds>180){Finish(new Exception("HUD verification timed out"));return;}
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try{if(runner==null)runner=Run();if(!runner.MoveNext())Finish(null);}catch(Exception e){Finish(e);}
    }
    private static IEnumerator Wait(float seconds){double until=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<until)yield return null;}
    private static PointerEventData Pointer(Button b)
    {
        Canvas.ForceUpdateCanvases();var r=(RectTransform)b.transform;
        var p=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center))};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(p,hits);
        Require(b.gameObject.activeInHierarchy&&b.interactable&&hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b,"Clickable authored button "+b.name+"; hits "+string.Join(",",hits.Select(h=>h.gameObject.name)));
        return p;
    }
    private static void Click(Button b){ExecuteEvents.Execute(b.gameObject,Pointer(b),ExecuteEvents.pointerClickHandler);}
    private static IEnumerator Run()
    {
        ReforgeGame game=null;while(game==null){game=UnityEngine.Object.FindObjectsOfType<ReforgeGame>().FirstOrDefault(g=>g.chapter==1&&g.State!=null&&g.Walker!=null);yield return null;}yield return null;yield return null;
        Require(SaveManager.VerificationMode,"Only an isolated save may be used");game.PrepareTestStage(true);
        var view=game.GetComponentInChildren<ReforgeStoneHudView>(true);Require(view!=null&&view.hud.game==game&&view.sourceNotice!=null,"Authored first chapter HUD and feedback references");var hud=view.hud;
        foreach(string name in new[]{"stone-title","stone-button","stone-panel","stone-status"}){
            var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes("Assets/Project/Art/UI/StoneFarmHUD/"+name+".png"));Require(tex.GetPixel(0,0).a==0&&tex.GetPixel(tex.width/2,tex.height/2).a>.99f,"Real alpha cutout "+name);UnityEngine.Object.DestroyImmediate(tex);
        }
        for(int chapter=2;chapter<=5;chapter++)Require(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/Reforged/Level"+chapter+".prefab").GetComponentInChildren<ReforgeStoneHudView>(true)==null,"Only first chapter upgraded "+chapter);
        var warm=Wait(4.8f);while(warm.MoveNext())yield return null;
        Require(view.keyboardHint.activeInHierarchy&&!view.touchPad.activeInHierarchy,"Desktop hints and no touch overlay");
        foreach(var b in new[]{hud.map,hud.hints,hud.restoration,hud.menu})Require(b.GetComponent<Image>().sprite.name=="stone-button","Generated stone sprite bound to "+b.name);
        Capture(game,"desktop-exploration.png",1920,1080);Capture(game,"desktop-wide.png",2340,1080);
        foreach(var b in new[]{hud.map,hud.hints,hud.restoration,hud.menu}){
            Click(b);var w=Wait(.25f);while(w.MoveNext())yield return null;Require(game.HasOpenOverlay&&!view.titleFrame.activeInHierarchy&&!hud.map.gameObject.activeInHierarchy,"Fullscreen panel suspends exploration HUD "+b.name);game.Close();w=Wait(.2f);while(w.MoveNext())yield return null;
        }
        Require(hud.compactTopBar&&hud.drawer==null&&hud.tools==null&&hud.journal==null&&hud.collection==null&&hud.evidenceMap==null,"Removed drawer and redundant controls");
        report.Add("PASS four direct desktop controls raycast and open map, hints, restoration and settings; overlays hide HUD; other chapters retain their HUD");
        game.Toast("水轮的卡扣尚未锁住，先到轮轴旁仔细查看。");var feedback=Wait(.3f);while(feedback.MoveNext())yield return null;
        Require(view.noticeVisibility.alpha>.9f&&view.noticeText.text==view.sourceNotice.text&&!view.sourceNotice.gameObject.activeSelf&&!view.noticeVisibility.blocksRaycasts,"Feedback has one legible non-blocking stone plaque");
        view.previewTouchControls=true;var mobile=Wait(.3f);while(mobile.MoveNext())yield return null;
        Require(view.touchPad.activeInHierarchy&&hud.interact.gameObject.activeInHierarchy&&!view.keyboardHint.activeSelf&&hud.desktopHidden.All(g=>g==null||!g.activeSelf),"Touch preview has a single D-pad and action button");
        var hold=view.touchDirections[3];var key=hold.GetComponent<Button>();var down=Pointer(key);var before=game.Walker.Position;ExecuteEvents.Execute(key.gameObject,down,ExecuteEvents.pointerDownHandler);
        var walking=Wait(.15f);while(walking.MoveNext())yield return null;Require(game.Walker.touch==Vector2.right&&Vector2.Distance(game.Walker.Position,before)>1,"Held touch moves the actual player");
        ExecuteEvents.Execute(key.gameObject,down,ExecuteEvents.pointerUpHandler);Require(game.Walker.touch==Vector2.zero,"Touch release clears movement");Capture(game,"touch-exploration.png",2340,1080);
        ExecuteEvents.Execute(key.gameObject,down,ExecuteEvents.pointerDownHandler);view.previewTouchControls=false;var release=Wait(.2f);while(release.MoveNext())yield return null;Require(game.Walker.touch==Vector2.zero&&!view.touchPad.activeSelf,"Hiding touch UI releases held input");
        var sample=hud.map.GetComponent<RectTransform>();Vector3[] corners=new Vector3[4];sample.GetWorldCorners(corners);float ratio=Vector3.Distance(corners[0],corners[3])/Vector3.Distance(corners[0],corners[1]);Require(Mathf.Abs(ratio-100f/108)<.02f,"Icon aspect preserved through parent fit");
        report.Add("PASS actual held-touch movement and release, hide releases input; feedback has no duplicate and never blocks clicks; stone HUD keeps icon aspect; desktop and 20:9 touch layout previews exported");
        Require(!File.Exists(Output+"/ERRORS.txt"),"No Unity runtime errors");report.Add("PASS isolated Unity Editor play mode. No player build/archive; Android interaction checked in editor preview, not a physical device.");
    }
    private static void Capture(ReforgeGame game,string name,int width,int height)
    {
        var canvasGo=new GameObject("HUD verification canvas",typeof(RectTransform),typeof(Canvas));var camGo=new GameObject("HUD verification camera",typeof(Camera));RenderTexture target=null;Texture2D pixels=null;var previous=RenderTexture.active;
        try{
            canvasGo.layer=30;var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var area=(RectTransform)canvas.transform;area.pivot=new Vector2(0,1);area.sizeDelta=new Vector2(width,height);
            var copy=UnityEngine.Object.Instantiate(game.DesignRoot,area,false);copy.anchorMin=copy.anchorMax=new Vector2(0,1);copy.pivot=new Vector2(0,1);copy.anchoredPosition=Vector2.zero;copy.sizeDelta=new Vector2(1920,1080);float sx=width/1920f,sy=height/1080f;copy.localScale=new Vector3(sx,sy,1);
            foreach(var component in copy.GetComponentsInChildren<MonoBehaviour>(true))if(component.GetType().Namespace=="DustBricks.Reforge"&&!(component is Graphic))component.enabled=false;
            var hud=copy.GetComponentInChildren<ReforgeStoneHudView>(true);float fit=Mathf.Min(sx,sy);var rect=(RectTransform)hud.transform;rect.localScale=new Vector3(fit/sx,fit/sy,1);rect.sizeDelta=new Vector2(1920*sx/fit,1080*sy/fit);
            foreach(var child in copy.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
            var camera=camGo.GetComponent<Camera>();camera.cullingMask=1<<30;camera.orthographic=true;camera.orthographicSize=height/2f;camera.aspect=width/(float)height;camera.nearClipPlane=.01f;camera.farClipPlane=5000;camera.transform.position=new Vector3(width/2f,-height/2f,-10);camera.backgroundColor=new Color(.76f,.67f,.50f);canvas.worldCamera=camera;
            target=new RenderTexture(width,height,24);camera.targetTexture=target;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;pixels=new Texture2D(width,height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();File.WriteAllBytes(Output+"/"+name,pixels.EncodeToPNG());
        }finally{RenderTexture.active=previous;camGo.GetComponent<Camera>().targetTexture=null;if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(canvasGo);UnityEngine.Object.DestroyImmediate(camGo);}
    }
    private static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    private static void Finish(Exception error){if(error==null)File.WriteAllLines(Output+"/PASS.txt",report);else File.WriteAllText(Output+"/FAILED.txt",error+"\n"+string.Join("\n",report));SessionState.SetBool(Key+".stop",true);EditorApplication.ExitPlaymode();}
}
