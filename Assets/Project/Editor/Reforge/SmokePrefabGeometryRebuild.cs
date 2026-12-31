using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class SmokePrefabGeometryRebuild
{
    private const string Prefab="Assets/Project/Prefabs/Reforged/Parts/Level2/UI/Puzzles/界面_smoke_0.prefab";
    private static readonly Vector2[] Dirs={Vector2.up,Vector2.right,Vector2.down,Vector2.left};
    // 15 cells, row-major. Each pair is the two visible ports in the reference screenshot.
    private static readonly int[,] Ports={
        {3,2},{3,2},{0,1},{3,2},{2,3},
        {3,2},{3,2},{3,1},{3,1},{0,2},
        {3,0},{3,0},{3,1},{3,1},{0,1}
    };

    [MenuItem("尘封砖语/重制/重建烟道15格几何")]
    public static void Rebuild()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            foreach(var path in root.GetComponentsInChildren<DustBricks.Reforge.ReforgeInkPath>(true))
            {
                string name=path.gameObject.name;
                Match match=Regex.Match(name,"圆弧渠槽_(\\d+)_\\d+");
                if(!match.Success)continue;
                int tile=int.Parse(match.Groups[1].Value);if(tile<0||tile>=15)continue;
                int row=tile/5,col=tile%5;Vector2 center=new Vector2(240+col*175,140+row*195);
                int a=Ports[tile,0],b=Ports[tile,1];Vector2 p0=center+Dirs[a]*(a%2==0?97.5f:87.5f);Vector2 p1=center+Dirs[b]*(b%2==0?97.5f:87.5f);
                path.points=MakePath(center,p0,p1);path.smoothEdges=true;path.brushAmount=.28f;path.SetVerticesDirty();path.SetMaterialDirty();
            }
            var flowPaths=new List<Vector2>{new Vector2(40,-530),new Vector2(157,-530),new Vector2(240,-530),new Vector2(415,-530),new Vector2(590,-530),new Vector2(765,-530),new Vector2(940,-530),new Vector2(940,-335),new Vector2(940,-140),new Vector2(940,35)};
            foreach(var path in root.GetComponentsInChildren<DustBricks.Reforge.ReforgeInkPath>(true))
            {
                if(path.gameObject.name.StartsWith("水迹_",StringComparison.Ordinal)){path.points=flowPaths.ToArray();path.SetVerticesDirty();}
            }
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);AssetDatabase.SaveAssets();EditorPrefs.SetBool("Reforge.SmokeGeometryRebuilt",true);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }

    private static Vector2[] MakePath(Vector2 center,Vector2 from,Vector2 to)
    {
        if(Vector2.Dot((from-center).normalized,(to-center).normalized)<-.9f)return new[]{from,to};
        Vector2 a=from-center,b=to-center;Vector2 corner=center+new Vector2(a.x,b.y);
        if(Mathf.Abs(a.x)<1||Mathf.Abs(b.y)<1)corner=center+new Vector2(b.x,a.y);
        return new[]{from,corner,to};
    }
}
