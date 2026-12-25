using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DustBricks.Reforge;

public static class ReforgeCourierIdleTools
{
 const string Catalog="Assets/Project/Resources/Reforge/Catalog.asset";
 const string Part="Assets/Project/Prefabs/Reforged/Parts/Level3/Characters/同行驿使.prefab";
 const string Level="Assets/Project/Prefabs/Reforged/Level3.prefab";
 const string Output="Artifacts/CourierIdle";
 [MenuItem("Tools/尘封砖语/第三关/接入驿使待机图")]
 public static void Install()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先停止试玩。");
  Directory.CreateDirectory(Output+"/Before");
  foreach(string path in new[]{Catalog,Part,Level}){string backup=Output+"/Before/"+Path.GetFileName(path);if(!File.Exists(backup))File.Copy(path,backup);}
  foreach(string name in new[]{"courier_idle","courier_travel"})
  {
   string path="Assets/Project/Resources/Reforge/Art/"+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
   var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
   importer.spritePixelsPerUnit=100;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  }
  var art=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>(Catalog);
  art.courierIdle=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Resources/Reforge/Art/courier_idle.png");
  art.courierTravel=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Resources/Reforge/Art/courier_travel.png");
  EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
  var part=PrefabUtility.LoadPrefabContents(Part);
  try
  {
   var pose=part.GetComponent<ReforgeCourierIdle>();if(pose==null)pose=part.AddComponent<ReforgeCourierIdle>();
   pose.Bind(null,art);if(PrefabUtility.SaveAsPrefabAsset(part,Part)==null)throw new Exception("Failed to save courier part");
  }
  finally{PrefabUtility.UnloadPrefabContents(part);}
  var root=PrefabUtility.LoadPrefabContents(Level);
  try
  {
   Image picture=null;foreach(var image in root.GetComponentsInChildren<Image>(true))if(image.name=="同行驿使"){picture=image;break;}
   if(picture==null)throw new Exception("Third chapter courier not found");
   var pose=picture.GetComponent<ReforgeCourierIdle>();if(pose==null)pose=picture.gameObject.AddComponent<ReforgeCourierIdle>();
   var walker=root.GetComponentInChildren<ReforgeWalker>(true);pose.Bind(walker,art);
   if(PrefabUtility.SaveAsPrefabAsset(root,Level)==null)throw new Exception("Failed to save third chapter");
  }
  finally{PrefabUtility.UnloadPrefabContents(root);}
  AssetDatabase.SaveAssets();
 }
 public static void Verify()
 {
  Directory.CreateDirectory(Output);var lines=new List<string>();
  Action<bool,string> check=(ok,message)=>{if(!ok)throw new Exception(message);lines.Add("PASS "+message);File.WriteAllLines(Output+"/verification.txt",lines);};
  var scene=SceneManager.CreateScene("CourierIdleQA");
  var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Level),scene);
  bool old=ReforgeGame.TestMode;ReforgeGame.TestMode=true;
  try
  {
   var game=root.GetComponent<ReforgeGame>();game.LoadState();
   ReforgeUI.Baking=false;ReforgeUI.Begin();ReforgeUI.Font=game.art.bodyFont;ReforgeUI.TitleFont=game.art.titleFont;ReforgeUI.Surface=game.art.parchment;
   typeof(ReforgeGame).GetMethod("BuildShell",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
   typeof(ReforgeGame).GetMethod("BuildChapter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
   var walker=game.Walker;var image=walker.companion;var pose=image.GetComponent<ReforgeCourierIdle>();
   check(pose!=null&&pose.walker==walker,"Real chapter startup binds the courier pose controller");
   check(image.sprite==game.art.courierIdle&&!pose.IsTravelling,"Courier initially displays the supplied standing idle pose");
   check(game.art.actors[2]==AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Resources/Reforge/Art/actor_3.png"),"Original actor portrait remains unchanged");
   check(pose.idleSprite.rect.size==pose.movingSprite.rect.size,"Idle and travel share an identical canvas");
   Vector2 size=image.rectTransform.sizeDelta;Vector3 scale=image.rectTransform.localScale;
   var tick=typeof(ReforgeCourierIdle).GetMethod("UpdatePose",BindingFlags.Instance|BindingFlags.NonPublic);
   Vector2 original=image.rectTransform.anchoredPosition;
   image.rectTransform.anchoredPosition=original+Vector2.right*5;tick.Invoke(pose,new object[]{100f});
   check(pose.IsTravelling&&image.sprite==game.art.courierTravel,"Actual courier movement switches to the existing travel pose");
   tick.Invoke(pose,new object[]{100.03f});check(pose.IsTravelling,"One stationary render sample does not flicker into idle");
   tick.Invoke(pose,new object[]{100.09f});check(!pose.IsTravelling&&image.sprite==game.art.courierIdle,"Stopping returns to the new idle pose");
   check(image.rectTransform.anchoredPosition==original+Vector2.right*5,"Pose updates never move the navigation anchor");
   for(int i=0;i<20;i++)
   {
    image.rectTransform.anchoredPosition+=Vector2.right;tick.Invoke(pose,new object[]{101f+i});tick.Invoke(pose,new object[]{101.2f+i});
    check(image.rectTransform.sizeDelta==size&&image.rectTransform.localScale==scale,"Switch "+i+" preserves authored size and scale");
   }
   game.Open("roadclue");tick.Invoke(pose,new object[]{150f});check(image.sprite==game.art.courierIdle&&!pose.IsTravelling,"Road field-guide popup displays idle immediately");game.Close();
   for(int node=0;node<7;node++)
   {
    game.roadJourney.Show(node);
    check(image.sprite==game.art.courierIdle,"Road stage "+node+" spawn resets courier to idle");
    check(game.navigation.CanStand(image.rectTransform.anchoredPosition),"Road stage "+node+" keeps courier on traversable ground");
   }
   File.WriteAllText(Output+"/PASS.txt","PASS third-chapter idle integration, actual motion switching, no flicker, fixed visual size and all seven stage spawns");
  }
  finally{UnityEngine.Object.DestroyImmediate(root);SceneManager.UnloadSceneAsync(scene);ReforgeGame.TestMode=old;}
 }
}
