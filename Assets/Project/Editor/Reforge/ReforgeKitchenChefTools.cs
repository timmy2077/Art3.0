using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using DustBricks.Reforge;

public static class ReforgeKitchenChefTools
{
 const string Folder="Assets/Project/Resources/Reforge/ChefAnimations";
 const string Prefab="Assets/Project/Prefabs/Reforged/Level2.prefab";
 const string Output="Artifacts/Level2Native/ChefV3";
 static readonly float[] Durations={.12f,.14f,.08f,.12f,.14f,.14f,.14f,.12f};
 [MenuItem("Tools/尘封砖语/第二关/接入庖厨切菜动画")]
 public static void Install()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先停止试玩。");
  Directory.CreateDirectory(Output+"/Before");
  if(!File.Exists(Output+"/Before/Level2.prefab"))File.Copy(Prefab,Output+"/Before/Level2.prefab");
  var frames=new Sprite[8];
  for(int i=0;i<8;i++)
  {
   string path=Folder+"/V3/chop_"+(i+1).ToString("D2")+".png";
   AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
   var importer=(TextureImporter)AssetImporter.GetAtPath(path);
   importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
   importer.spritePixelsPerUnit=100;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
   importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
   frames[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
   if(frames[i]==null)throw new Exception("Missing composite chef frame: "+path);
  }
  string clipPath=Folder+"/PaochuChoppingV3.anim";
  var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
  if(clip==null){clip=new AnimationClip{name="庖厨_双人切菜_8帧"};AssetDatabase.CreateAsset(clip,clipPath);}
  clip.frameRate=50;
  var keys=new ObjectReferenceKeyframe[9];float time=0;
  for(int i=0;i<8;i++){keys[i]=new ObjectReferenceKeyframe{time=time,value=frames[i]};time+=Durations[i];}
  keys[8]=new ObjectReferenceKeyframe{time=.98f,value=frames[7]};
  AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
  var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;settings.startTime=0;settings.stopTime=1;
  AnimationUtility.SetAnimationClipSettings(clip,settings);clip.frameRate=50;EditorUtility.SetDirty(clip);
  string controllerPath=Folder+"/PaochuChoppingV3.controller";
  var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
  if(controller==null){controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);controller.AddMotion(clip);}
  var root=PrefabUtility.LoadPrefabContents(Prefab);
  try
  {
   var native=root.GetComponent<ReforgeKitchenScene>();if(native==null)throw new Exception("请先安装第二关原生2D场景");
   native.banquetAnimation=controller;native.ConfigureChefAnimations();
   if(PrefabUtility.SaveAsPrefabAsset(root,Prefab)==null)throw new Exception("保存庖厨动画失败");
  }
  finally{PrefabUtility.UnloadPrefabContents(root);}
  AssetDatabase.SaveAssets();
 }
 public static void Verify()
 {
  Directory.CreateDirectory(Output);var lines=new List<string>();
  Action<bool,string> check=(ok,message)=>{if(!ok)throw new Exception(message);lines.Add("PASS "+message);File.WriteAllLines(Output+"/verification.txt",lines);};
  var scene=SceneManager.CreateScene("ChefV3QA",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
  var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab),scene);
  bool old=ReforgeGame.TestMode;ReforgeGame.TestMode=true;
  try
  {
   var game=root.GetComponent<ReforgeGame>();game.LoadState();var native=root.GetComponent<ReforgeKitchenScene>();native.Bind(game);
   check(native.chefAnimators.Length==1,"One composite Animator drives both chefs, table and falling food");
   foreach(string title in new[]{"庖厨甲","庖厨乙","庖厨案板"})check(!native.worldRoot.Find(title).gameObject.activeSelf,title+" legacy visual is hidden");
   var animator=native.chefAnimators[0];var renderer=animator.GetComponent<SpriteRenderer>();
   Vector3 position=animator.transform.localPosition,scale=animator.transform.localScale;
   var controller=(AnimatorController)animator.runtimeAnimatorController;var clip=controller.animationClips[0];
   check(clip.isLooping&&Mathf.Abs(clip.length-1)<.001f,"Animation loops over exactly one second");
   var keys=AnimationUtility.GetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"));
   check(keys.Length==9,"Eight source frames plus a final hold key preserve one-second timing");
   animator.Rebind();animator.Update(0);float time=0;var seen=new HashSet<Sprite>();
   for(int i=0;i<8;i++)
   {
    var expected=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/V3/chop_"+(i+1).ToString("D2")+".png");
    check(Mathf.Abs(keys[i].time-time)<.001f,"Frame "+(i+1)+" preserves source duration");
    animator.Play(controller.layers[0].stateMachine.defaultState.name,0,time+Durations[i]*.5f);animator.Update(0);
    check(renderer.sprite==expected,"Animator displays source frame "+(i+1));seen.Add(renderer.sprite);
    check(renderer.sprite.rect.size==new Vector2(1536,1024),"Frame "+(i+1)+" retains complete transparent source canvas");
    check(animator.transform.localPosition==position&&animator.transform.localScale==scale,"Frame "+(i+1)+" keeps scene alignment fixed");
    time+=Durations[i];
   }
   check(seen.Count==8,"All eight composite frames are connected");
   int solids=0;foreach(var collider in native.worldRoot.GetComponentsInChildren<Collider2D>())if(!collider.isTrigger&&collider.gameObject.layer==30)solids++;
   check(solids==14,"All fourteen scene obstacle Collider2D components remain active");
   var board=native.worldRoot.Find("庖厨案板_Collider2D").GetComponent<BoxCollider2D>();check(board.enabled&&!board.isTrigger,"Chopping table keeps its solid Collider2D");
   var overlay=new GameObject("QAOverlay",typeof(RectTransform));overlay.transform.SetParent(root.transform,false);
   var field=typeof(ReforgeGame).GetField("overlay",BindingFlags.Instance|BindingFlags.NonPublic);field.SetValue(game,overlay.transform);
   var update=typeof(ReforgeKitchenScene).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic);update.Invoke(native,null);
   check(animator.speed==0,"Canvas overlay pauses the composite animation");field.SetValue(game,null);update.Invoke(native,null);check(animator.speed==1,"Closing Canvas overlay resumes animation");
   var texture=new RenderTexture(960,540,24);var picture=new Texture2D(960,540,TextureFormat.RGB24,false);
   var prior=RenderTexture.active;native.sceneCamera.targetTexture=texture;
   try
   {
    typeof(ReforgeKitchenMotor).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(native.motor,null);
    native.sceneCamera.orthographicSize=5.4f;native.RefreshNearbyLabels();
    for(int i=0;i<2;i++)
    {
     animator.Play(controller.layers[0].stateMachine.defaultState.name,0,i==0?0:.6f);animator.Update(0);
     native.sceneCamera.Render();RenderTexture.active=texture;picture.ReadPixels(new Rect(0,0,960,540),0,0);picture.Apply();
     File.WriteAllBytes(Output+(i==0?"/scene-preview.png":"/scene-preview-next.png"),picture.EncodeToPNG());
    }
   }
   finally{native.sceneCamera.targetTexture=null;RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(picture);}
  }
  finally{UnityEngine.Object.DestroyImmediate(root);SceneManager.UnloadSceneAsync(scene);ReforgeGame.TestMode=old;}
 }
}
