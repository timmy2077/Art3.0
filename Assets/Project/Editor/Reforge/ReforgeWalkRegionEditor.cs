using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
[CustomEditor(typeof(ReforgeWalkRegion))]
public sealed class ReforgeWalkRegionEditor:Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("绿色 = 可以走，红色 = 禁止走；红色优先。Scene 视图拖动圆点改边界。顶点是局部坐标，移动本物体/父物体会同时移动碰撞。勾选右上角 Gizmos 查看轮廓。",MessageType.Info);
        serializedObject.Update();EditorGUILayout.PropertyField(serializedObject.FindProperty("blocked"),new GUIContent("禁止通行（红色）"));EditorGUILayout.PropertyField(serializedObject.FindProperty("polygon"),new GUIContent("边界顶点（右X、下Y）"),true);serializedObject.ApplyModifiedProperties();
        var region=(ReforgeWalkRegion)target;
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button("最长边插入一个顶点")){Undo.RecordObject(region,"增加通行顶点");var old=region.polygon;if(old==null||old.Length<3)region.polygon=new[]{new Vector2(0,0),new Vector2(400,0),new Vector2(400,300),new Vector2(0,300)};else{int edge=0;float longest=0;for(int i=0;i<old.Length;i++){float d=(old[i]-old[(i+1)%old.Length]).sqrMagnitude;if(d>longest){longest=d;edge=i;}}var next=new Vector2[old.Length+1];for(int i=0,j=0;i<old.Length;i++){next[j++]=old[i];if(i==edge)next[j++]=(old[i]+old[(i+1)%old.Length])*.5f;}region.polygon=next;}Dirty(region);}
            using(new EditorGUI.DisabledScope(region.polygon==null||region.polygon.Length<=3))if(GUILayout.Button("删除末尾顶点")){Undo.RecordObject(region,"删除通行顶点");var next=new Vector2[region.polygon.Length-1];System.Array.Copy(region.polygon,next,next.Length);region.polygon=next;Dirty(region);}
        }
        if(GUILayout.Button("选中地图，查看所有通行范围")){var nav=region.GetComponentInParent<ReforgeNavigation>();if(nav!=null)Selection.activeGameObject=nav.gameObject;}
    }
    private static void Dirty(ReforgeWalkRegion region){EditorUtility.SetDirty(region);PrefabUtility.RecordPrefabInstancePropertyModifications(region);SceneView.RepaintAll();}
    private void OnSceneGUI()
    {
        var region=(ReforgeWalkRegion)target;if(region.polygon==null)return;Handles.color=region.blocked?Color.red:Color.green;
        for(int i=0;i<region.polygon.Length;i++){
            Vector2 p=region.polygon[i];Vector3 world=region.transform.TransformPoint(new Vector3(p.x,-p.y,0));Vector2 b=region.polygon[(i+1)%region.polygon.Length];Handles.DrawLine(world,region.transform.TransformPoint(new Vector3(b.x,-b.y,0)));Handles.Label(world," "+i);
            EditorGUI.BeginChangeCheck();Vector3 moved=Handles.FreeMoveHandle(world,HandleUtility.GetHandleSize(world)*.055f,Vector3.zero,Handles.DotHandleCap);
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(region,"调整通行区域顶点");Vector3 local=region.transform.InverseTransformPoint(moved);region.polygon[i]=new Vector2(local.x,-local.y);Dirty(region);}
        }
    }
}
