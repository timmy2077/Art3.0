using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DustBricks.Reforge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using U=DustBricks.Reforge.ReforgeUI;
public static class ReforgeGuestSeatingVerification
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    private static T Node<T>(Transform root,string name) where T:Component{return root.GetComponentsInChildren<T>(true).Single(t=>t.name==name);}
    private static void Drag(ReforgeGame game,int guest,RectTransform target,Camera camera,int pointerId=0)
    {
        Canvas.ForceUpdateCanvases();var token=game.GetComponentsInChildren<ReforgeGuestDrag>(false).Single(t=>t.guest==guest);
        var rect=(RectTransform)token.transform;var raycaster=token.GetComponentInParent<GraphicRaycaster>();
        var e=new PointerEventData(null){pointerId=pointerId,button=PointerEventData.InputButton.Left,pointerPressRaycast=new RaycastResult{module=raycaster}};
        e.position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
        token.OnBeginDrag(e);Require(!token.GetComponent<CanvasGroup>().blocksRaycasts,"Dragging blocks drop targets");
        Vector2 destination=RectTransformUtility.WorldToScreenPoint(camera,target.TransformPoint(target.rect.center));
        e.delta=destination-e.position;e.position=destination;token.OnDrag(e);token.OnEndDrag(e);Canvas.ForceUpdateCanvases();
        Require(token.GetComponent<CanvasGroup>().blocksRaycasts,"Raycasts not restored after drag");
    }
    private static void Capture(Camera camera,string path,int width,int height)
    {
        Canvas.ForceUpdateCanvases();var before=RenderTexture.active;
        var pipeline=GraphicsSettings.defaultRenderPipeline;var quality=QualitySettings.renderPipeline;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            foreach(var text in Object.FindObjectsOfType<Text>())if(text.font!=null)text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);
            GraphicsSettings.defaultRenderPipeline=null;QualitySettings.renderPipeline=null;
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=camera.targetTexture;
            image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
        }
        finally{RenderTexture.active=before;GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=quality;Object.DestroyImmediate(image);}
    }
    [MenuItem("尘封砖语/第二关/验证人物拖拽座次")]
    public static void Run()
    {
        string output=ReforgeGuestSeatingTools.Output;Directory.CreateDirectory(output);var checks=new List<string>();
        bool oldTest=ReforgeGame.TestMode,oldStrict=U.StrictValidation,oldBaking=U.Baking;
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            ReforgeGame.TestMode=true;U.Baking=false;U.StrictValidation=true;
            foreach(var contact in new[]{new Vector3Int(0,123,380),new Vector3Int(1,229,358),new Vector3Int(2,187,376),new Vector3Int(2,216,335)})
            {
                string name=new[]{"farmer","courier","musician"}[contact.x];var pixels=new Texture2D(2,2);
                try{pixels.LoadImage(File.ReadAllBytes("Assets/Project/Resources/Reforge/Art/KitchenGuests/pose-"+name+"-arms.png"));Require(pixels.GetPixel(contact.y,pixels.height-1-contact.z).a>.9f,"Held prop has no hand at the grip: "+name);}
                finally{Object.DestroyImmediate(pixels);}
            }
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(ReforgeGuestSeatingTools.Level);
            var root=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);var game=root.GetComponent<ReforgeGame>();
            var design=root.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="画卷");
            typeof(ReforgeGame).GetProperty("DesignRoot").GetSetMethod(true).Invoke(game,new object[]{design});
            U.Font=game.art.bodyFont;U.TitleFont=game.art.titleFont;U.Surface=game.art.parchment;
            var canvas=root.GetComponentsInChildren<Canvas>(true).Single(t=>t.name=="重制画卷界面");
            foreach(var c in root.GetComponentsInChildren<Canvas>(true))if(c!=canvas)c.gameObject.SetActive(false);
            foreach(var c in root.GetComponentsInChildren<Camera>(true))c.gameObject.SetActive(false);
            var native=root.GetComponent<ReforgeKitchenScene>();if(native!=null&&native.worldRoot!=null)native.worldRoot.gameObject.SetActive(false);
            canvas.renderMode=RenderMode.WorldSpace;canvas.GetComponent<CanvasScaler>().enabled=false;canvas.scaleFactor=1;
            var cameraObject=new GameObject("GuestPreviewCamera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraObject,scene);
            var camera=cameraObject.GetComponent<Camera>();camera.scene=scene;camera.transform.position=new Vector3(0,0,-10);camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=U.Paper;camera.nearClipPlane=.1f;camera.farClipPlane=100;canvas.worldCamera=camera;
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(2340,1080)})
            {
                var texture=new RenderTexture(size.x,size.y,24);camera.targetTexture=texture;camera.orthographicSize=size.y/2f;
                try
                {
                    var canvasRect=(RectTransform)canvas.transform;canvasRect.sizeDelta=size;canvasRect.localScale=Vector3.one;canvasRect.localPosition=Vector3.zero;
                    design.localScale=new Vector3(size.x/1920f,size.y/1080f,1);design.anchoredPosition=Vector2.zero;
                    game.LoadState();game.Open("seats");Canvas.ForceUpdateCanvases();var panel=design.Find("界面_seats_0");
                    var content=Node<RectTransform>(panel,"内容");var tray=Node<RectTransform>(panel,"宾客等候区");
                    var seats=Enumerable.Range(0,3).Select(i=>Node<RectTransform>(panel,"宾客空位"+i)).ToArray();
                    Require(panel.GetComponentsInChildren<ReforgeGuestDrag>(true).Length==3,"Expected three draggable guests");
                    Require(!panel.GetComponentsInChildren<Button>(true).Any(t=>t.name.StartsWith("Pick")||t.name.StartsWith("Slot")),"Old text buttons remain");
                    Require(Node<Image>(panel,"全屏底图").sprite==Resources.Load<Sprite>("Reforge/Art/water-brick-surface"),"Water board style missing");
                    for(int i=0;i<3;i++)
                    {
                        var guest=Node<RectTransform>(panel,"Guest"+i);var table=Node<Image>(panel,"案几"+i);
                        Require(guest.anchoredPosition.y>seats[i].anchoredPosition.y&&seats[i].anchoredPosition.y>table.rectTransform.anchoredPosition.y,"Guest/seat/table ordering");
                        Require(table.sprite!=null&&Node<Image>(guest,"宾客立绘").sprite!=null,"Missing portrait or table");
                        Require(guest.Find("随身物件")!=null&&guest.Find("持物前臂")!=null,"Held item missing or detached from guest");
                        Require(guest.Find("握持手部遮罩")==null,"Old cutout hand overlay remains");Require(guest.Find("宾客立绘").GetSiblingIndex()<guest.Find("随身物件").GetSiblingIndex()&&guest.Find("随身物件").GetSiblingIndex()<guest.Find("持物前臂").GetSiblingIndex(),"Incorrect body/prop/arm occlusion");
                        Require(!guest.GetComponentsInChildren<Text>(true).Any(),"Guest identity label still present");
                        var textureAsset=table.sprite.texture;
                        Require(textureAsset.GetPixel(0,0).a<.01f&&textureAsset.GetPixel(textureAsset.width-1,0).a<.01f&&textureAsset.GetPixel(textureAsset.width-1,textureAsset.height-1).a<.01f,"Table paper background not transparent");
                        Require(textureAsset.GetPixel(textureAsset.width/2,(int)(textureAsset.height*.35f)).a>.95f,"Table top or cloth was removed");
                    }
                    Require(!panel.GetComponentsInChildren<Text>(true).Any(t=>new[]{"耕民","驿使","乐师"}.Any(name=>t.text.Contains(name))),"Seating UI reveals guest identities");

                    if(size.x==1920)Capture(camera,output+"/seats-empty.png",size.x,size.y);
                    Drag(game,0,seats[0],camera);Require(game.State.values[5]==0,"Mouse drop did not place guest");
                    Drag(game,1,seats[1],camera,3);Require(game.State.values[6]==1,"Touch pointer did not place guest");
                    Drag(game,0,seats[1],camera);Require(game.State.values[5]==1&&game.State.values[6]==0,"Occupied seats did not swap");
                    Drag(game,2,seats[1],camera);Require(game.State.values[6]==2&&!game.State.values.Skip(5).Take(3).Contains(0),"Displaced guest not returned to tray");
                    Drag(game,2,tray,camera);Require(game.State.values[6]==-1,"Tray drop did not remove guest");
                    var wrong=Node<RectTransform>(panel,"座次线索说明");int[] before=game.State.values.Skip(5).Take(3).ToArray();Drag(game,1,wrong,camera);
                    Require(before.SequenceEqual(game.State.values.Skip(5).Take(3)),"Invalid drop changed seats");
                    var cancel=Node<ReforgeGuestDrag>(panel,"Guest1");var pos=((RectTransform)cancel.transform).anchoredPosition;
                    var cancelled=new PointerEventData(null);cancel.OnBeginDrag(cancelled);cancelled.delta=new Vector2(55,-55);cancel.OnDrag(cancelled);cancel.OnCancel(cancelled);
                    Require(((RectTransform)cancel.transform).anchoredPosition==pos,"Cancelled drag did not restore position");
                    for(int i=0;i<3;i++)Drag(game,i,seats[Array.IndexOf(ReforgeRules.KitchenSeats,i)],camera,i+1);
                    game.CheckGuestSeats();Require(!game.State.done[4],"Poem prerequisite bypassed");
                    game.State.done[3]=true;game.CheckGuestSeats();Require(game.State.done[4],"Correct seats did not pass");Require(!Node<Text>(panel,"座次反馈").text.Contains("耕民")&&!Node<Text>(panel,"座次反馈").text.Contains("乐师"),"Success message reveals names");
                    var copy=JsonUtility.FromJson<ReforgeState>(JsonUtility.ToJson(game.State));Require(copy.values.Skip(5).Take(3).SequenceEqual(ReforgeRules.KitchenSeats),"Seat save roundtrip failed");
                    game.Close();game.Open("seats");Require(game.State.done[4]&&panel.GetComponentsInChildren<ReforgeGuestDrag>(false).Length==3,"Reopening lost seat state");
                    Capture(camera,output+"/seats-complete-"+size.x+"x"+size.y+".png",size.x,size.y);
                    Node<Button>(panel,"SeatReset").onClick.Invoke();Require(game.State.values.Skip(5).Take(3).All(v=>v==-1)&&!game.State.done[4],"Reset failed");
                    game.State.values[5]=game.State.values[6]=0;game.Open("seats");Require(game.State.values[5]==0&&game.State.values[6]==-1,"Old duplicate placements not normalized");
                    checks.Add("PASS "+size+": three original-color anonymous portraits with held objects, transparent table cutouts and empty seats; real mouse/touch drag handlers, swap, replace, remove, invalid/cancel recovery, poem prerequisite, validation, save data and reset");
                    game.Close();
                }
                finally{camera.targetTexture=null;texture.Release();Object.DestroyImmediate(texture);}
            }
            Require(root.GetComponentsInChildren<Collider2D>(true).Count(c=>!c.isTrigger)>=14,"Existing native scene colliders changed");
            game.LoadState();game.State.done[3]=true;game.Open("seats");
            for(int i=0;i<3;i++)game.PlaceGuest(i,Array.IndexOf(ReforgeRules.KitchenSeats,i));game.CheckGuestSeats();
            game.Open("vessels");var vesselPanel=design.Find("界面_vessels_0");
            for(int i=0;i<3;i++)
            {
                Node<Button>(vesselPanel,"Pick"+i).onClick.Invoke();Node<Button>(vesselPanel,"Slot"+i).onClick.Invoke();
            }
            Node<Button>(vesselPanel,"CheckVessels").onClick.Invoke();Require(game.State.done[5],"Vessel pairing regressed");
            Node<Button>(vesselPanel,"NextBanquet").onClick.Invoke();game.State.done[0]=true;
            for(int i=0;i<3;i++)Node<Button>(design.Find("界面_banquet_0"),"BanquetAction"+i).onClick.Invoke();
            Require(game.State.done[6],"Banquet sequence regressed");game.Close();
            checks.Add("PASS native scene colliders, vessel pairing through existing buttons, and ordered banquet progression; no player save data written.");
            File.WriteAllLines(output+"/PASS.txt",checks);Debug.Log(string.Join("\n",checks));
        }
        catch(Exception e){File.WriteAllText(output+"/FAILED.txt",e.ToString());throw;}
        finally{U.StrictValidation=oldStrict;U.Baking=oldBaking;ReforgeGame.TestMode=oldTest;EditorSceneManager.ClosePreviewScene(scene);U.Begin();}
    }
}
