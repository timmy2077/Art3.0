using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
public static class ReforgeGuestSeatingTools
{
    public const string Output="Artifacts/KitchenGuests";
    public const string Level="Assets/Project/Prefabs/Reforged/Level2.prefab";
    public const string Part="Assets/Project/Prefabs/Reforged/Parts/Level2/UI/Puzzles/界面_seats_0.prefab";
    [MenuItem("尘封砖语/第二关/人物拖拽座次（保留场景）")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output);
        foreach(string path in new[]{Level,Part})
        {
            string target=Output+"/Before/"+path;Directory.CreateDirectory(Path.GetDirectoryName(target));
            if(File.Exists(path)&&!File.Exists(target))File.Copy(path,target);
            if(File.Exists(path+".meta")&&!File.Exists(target+".meta"))File.Copy(path+".meta",target+".meta");
        }
        foreach(string name in new[]{"farmer","courier","musician"})
        {
            string path="Assets/Project/Resources/Reforge/Art/KitchenGuests/guest-"+name+".png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            importer.maxTextureSize=1024;importer.SaveAndReimport();
        }
        foreach(string name in new[]{"farmer","courier","musician"})foreach(string layer in new[]{"body","arms"})
        {
            string path="Assets/Project/Resources/Reforge/Art/KitchenGuests/pose-"+name+"-"+layer+".png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            importer.maxTextureSize=1024;importer.SaveAndReimport();
        }
        foreach(string name in new[]{"table-steamed-cakes","table-fish","table-braised-pork"})
        {
            string path="Assets/Project/Resources/Reforge/Art/KitchenTables/"+name+"-cutout.png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.isReadable=true;importer.SaveAndReimport();
        }
        const string contentPath="Assets/Project/Resources/Reforge/UIContent.asset";
        var data=AssetDatabase.LoadAssetAtPath<ReforgeUIContent>(contentPath);
        if(data!=null)
        {
            string backup=Output+"/BeforeIdentity/UIContent.asset";if(!File.Exists(backup))File.Copy(contentPath,backup);
            data.chapters[1].evidence[3].title="来客随身物件";
            data.chapters[1].evidence[3].body="一位来客握着带刃的长柄木具，一位带着缚绳的信筒，另一位扶着多弦木琴。\n\n先辨认物件的用途，再与拓片中的意象相互印证。";
            EditorUtility.SetDirty(data);
        }
        var root=PrefabUtility.LoadPrefabContents(Level);
        try
        {
            var game=root.GetComponent<ReforgeGame>();var design=root.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="画卷");
            var old=design.Find("界面_seats_0");
            if(old!=null){if(PrefabUtility.IsAnyPrefabInstanceRoot(old.gameObject))PrefabUtility.UnpackPrefabInstance(old.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);Object.DestroyImmediate(old.gameObject);}
            game.AuthorGuestSeatsOnly();var panel=design.Find("界面_seats_0");
            Directory.CreateDirectory(Path.GetDirectoryName(Part));PrefabUtility.SaveAsPrefabAssetAndConnect(panel.gameObject,Part,InteractionMode.AutomatedAction);
            PrefabUtility.SaveAsPrefabAsset(root,Level);
        }
        finally{ReforgeUI.Baking=false;PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();ReforgeGuestSeatingVerification.Run();
        File.WriteAllText(Output+"/APPLIED.txt","Three anonymous guests retain their original costume palette and carry a farming tool, cord-bound message tube and seven-string instrument. All three food tables use transparent cutouts; original artwork retained. No old seat button strip. Unique guests, occupied-seat swap, tray removal, invalid-drop recovery, validation and existing clue progression. No player build.");
    }
}
