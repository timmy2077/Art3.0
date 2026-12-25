using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEngine;

// Compatibility entry for the former three-piece water check; shared screenshot utility.
public static class ReforgePipeFeedbackVerification
{
    private const string Output=ReforgePipeFeedbackTools.Output;
    public static void Verify(){ReforgeWaterGridVerification.Verify();}
    public static void Capture(ReforgeGame game,string name,string output=null)
    {
        var panel=game.GetComponentsInChildren<RectTransform>().Single(t=>t.name=="界面_"+(game.chapter==1?"water":"smoke")+"_0");
        var canvasGo=new GameObject("QA overlay canvas",typeof(RectTransform),typeof(Canvas));var cameraGo=new GameObject("QA overlay camera",typeof(Camera));RenderTexture texture=null;Texture2D pixels=null;var previous=RenderTexture.active;
        try{
            canvasGo.layer=30;var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var rect=(RectTransform)canvasGo.transform;rect.pivot=new Vector2(0,1);rect.sizeDelta=new Vector2(1920,1080);rect.position=Vector3.zero;
            var clone=UnityEngine.Object.Instantiate(panel,rect,false);clone.anchoredPosition=Vector2.zero;clone.localScale=Vector3.one;foreach(var t in clone.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            var camera=cameraGo.GetComponent<Camera>();camera.cullingMask=1<<30;camera.orthographic=true;camera.orthographicSize=540;camera.aspect=1920f/1080;camera.nearClipPlane=.01f;camera.farClipPlane=5000;camera.transform.position=new Vector3(960,-540,-10);camera.clearFlags=CameraClearFlags.SolidColor;canvas.worldCamera=camera;
            texture=new RenderTexture(1280,720,24);camera.targetTexture=texture;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=texture;pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();File.WriteAllBytes((output??Output)+"/"+name,pixels.EncodeToPNG());
        }finally{RenderTexture.active=previous;cameraGo.GetComponent<Camera>().targetTexture=null;if(texture!=null){texture.Release();UnityEngine.Object.DestroyImmediate(texture);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(canvasGo);UnityEngine.Object.DestroyImmediate(cameraGo);}
    }
}



