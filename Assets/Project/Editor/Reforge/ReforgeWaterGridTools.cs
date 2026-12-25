using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;

public static class ReforgeWaterGridTools
{
    public const string Output="Artifacts/Reforge/WaterGridQA";
    [MenuItem("尘封砖语/修订/十二块多岔水渠（不打包）")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        foreach(string name in new[]{"water-brick-surface","water-brick-tile"}){
            string texture="Assets/Project/Resources/Reforge/Art/"+name+".png";
            AssetDatabase.ImportAsset(texture,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texture);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
            importer.spriteBorder=name.EndsWith("tile")?new Vector4(18,18,18,18):Vector4.zero;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        string pigmentPath="Assets/Project/Resources/Reforge/Art/water-channel-pigment.png";
        AssetDatabase.ImportAsset(pigmentPath,ImportAssetOptions.ForceSynchronousImport);
        var pigment=(TextureImporter)AssetImporter.GetAtPath(pigmentPath);pigment.textureType=TextureImporterType.Default;pigment.textureShape=TextureImporterShape.Texture2D;pigment.npotScale=TextureImporterNPOTScale.None;
        pigment.mipmapEnabled=false;pigment.wrapMode=TextureWrapMode.Repeat;pigment.filterMode=FilterMode.Bilinear;
        pigment.textureCompression=TextureImporterCompression.Uncompressed;pigment.SaveAndReimport();
        if(AssetDatabase.LoadAssetAtPath<Texture2D>(pigmentPath)==null)throw new InvalidOperationException("水渠颜料纹理未正确导入为二维贴图。");
        string path="Assets/Project/Prefabs/Reforged/Level1.prefab";var root=PrefabUtility.LoadPrefabContents(path);
        try{
            var game=root.GetComponent<ReforgeGame>();var design=root.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="画卷");var old=design.Find("界面_water_0");
            if(old!=null){if(PrefabUtility.IsAnyPrefabInstanceRoot(old.gameObject))PrefabUtility.UnpackPrefabInstance(old.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);UnityEngine.Object.DestroyImmediate(old.gameObject);}
            game.AuthorExpandedWaterOnly();var panel=design.Find("界面_water_0");
            string panelPath="Assets/Project/Prefabs/Reforged/Parts/Level1/UI/Puzzles/界面_water_0.prefab";Directory.CreateDirectory(Path.GetDirectoryName(panelPath));
            PrefabUtility.SaveAsPrefabAssetAndConnect(panel.gameObject,panelPath,InteractionMode.AutomatedAction);PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{ReforgeUI.Baking=false;PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();Directory.CreateDirectory(Output);File.WriteAllText(Output+"/APPLIED.txt","Water UI: enlarged 12-tile board, deep wide channels, grey-blue animated water, direct on-board sluices (no duplicate sidebar), wheel/tree/drain illustrations, optional help, concise goal and footer feedback. New sunburst brick material, no old parchment or former brick texture inputs. Editable Level1 and water part prefabs. No player build or archive.");
    }
}
