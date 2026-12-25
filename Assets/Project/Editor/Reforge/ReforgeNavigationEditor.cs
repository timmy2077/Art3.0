using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ReforgeNavigation))]
public sealed class ReforgeNavigationEditor:Editor
{
    private int roadIndex;
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Scene 中显示全部通行边界：绿色是道路/空地，红色是障碍。点击下方列表选中区域后，可直接拖顶点。图片本身不会自动产生碰撞。",MessageType.Info);
        DrawDefaultInspector();var nav=(ReforgeNavigation)target;
        var journey=nav.GetComponent<ReforgeRoadJourney>();ReforgeRoadStage stage=null;
        if(journey!=null&&journey.stages!=null&&journey.stages.Length>0){var names=new string[journey.stages.Length];for(int i=0;i<names.Length;i++)names[i]=journey.stages[i]!=null?journey.stages[i].locationName:"未指定";roadIndex=EditorGUILayout.Popup("新增范围所属路口",Mathf.Clamp(roadIndex,0,names.Length-1),names);stage=journey.stages[roadIndex];}
        using(new EditorGUILayout.HorizontalScope()){if(GUILayout.Button("新增绿色可走区"))ReforgeRegionAuthoring.Add(nav,stage,false);if(GUILayout.Button("新增红色障碍区"))ReforgeRegionAuthoring.Add(nav,stage,true);}
        if(GUILayout.Button("刷新区域列表")){Undo.RecordObject(nav,"刷新通行区域");nav.RefreshRegions();EditorUtility.SetDirty(nav);}
        foreach(var region in nav.GetComponentsInChildren<ReforgeWalkRegion>(true))if(GUILayout.Button((region.blocked?"■ 禁止  ":"□ 可走  ")+region.name))Selection.activeGameObject=region.gameObject;
    }
    private void OnSceneGUI()
    {
        var nav=(ReforgeNavigation)target;
        foreach(var region in nav.GetComponentsInChildren<ReforgeWalkRegion>(true)){
            if(region.polygon==null||region.polygon.Length<3)continue;Handles.color=region.blocked?new Color(1,.15f,.1f,.8f):new Color(.05f,.8f,.2f,.8f);
            for(int i=0;i<region.polygon.Length;i++){Vector2 a=region.polygon[i],b=region.polygon[(i+1)%region.polygon.Length];Handles.DrawAAPolyLine(3,region.transform.TransformPoint(new Vector3(a.x,-a.y,0)),region.transform.TransformPoint(new Vector3(b.x,-b.y,0)));}
            Vector2 first=region.polygon[0];Handles.Label(region.transform.TransformPoint(new Vector3(first.x,-first.y,0)),region.name);
        }
    }
}

[CustomEditor(typeof(ReforgeRoadStage))]
public sealed class ReforgeRoadStageEditor:Editor
{
    public override void OnInspectorGUI()
    {
        var stage=(ReforgeRoadStage)target;EditorGUILayout.HelpBox("本路口的通行范围在「可编辑隐形道路」下。绿区限制可走地面，红区优先禁止。新增按钮只影响本路口；选中范围后可拖 Scene 编号顶点，也可用 W 整块移动。",MessageType.Info);
        using(new EditorGUILayout.HorizontalScope()){if(GUILayout.Button("新增本路口障碍区"))ReforgeRegionAuthoring.Add(stage.GetComponentInParent<ReforgeNavigation>(),stage,true);if(GUILayout.Button("新增本路口可走区"))ReforgeRegionAuthoring.Add(stage.GetComponentInParent<ReforgeNavigation>(),stage,false);}
        var geometry=stage.transform.Find("可编辑隐形道路");if(geometry!=null&&GUILayout.Button("选中本路口的全部通行范围"))Selection.objects=System.Array.ConvertAll<ReforgeWalkRegion,UnityEngine.Object>(geometry.GetComponentsInChildren<ReforgeWalkRegion>(true),r=>r.gameObject);DrawDefaultInspector();
    }
}
public static class ReforgeRegionAuthoring
{
    public static ReforgeWalkRegion Add(ReforgeNavigation nav,ReforgeRoadStage stage,bool blocked)
    {
        Transform parent=stage!=null?(stage.transform.Find("可编辑隐形道路")??stage.transform):nav.transform;
        var go=new GameObject(blocked?"新障碍区_拖顶点调整":"新可走区_拖顶点调整",typeof(RectTransform),typeof(ReforgeWalkRegion));Undo.RegisterCreatedObjectUndo(go,"新增通行范围");go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=nav!=null?nav.mapSize:new Vector2(1920,1080);
        var region=go.GetComponent<ReforgeWalkRegion>();region.blocked=blocked;Vector2 center=stage!=null?new Vector2(stage.observationPoint.x+180,-stage.observationPoint.y):new Vector2(800,1000);
        region.polygon=new[]{center+new Vector2(-100,-70),center+new Vector2(100,-70),center+new Vector2(100,70),center+new Vector2(-100,70)};
        if(nav!=null){Undo.RecordObject(nav,"注册通行范围");nav.RefreshRegions();EditorUtility.SetDirty(nav);}if(stage!=null){Undo.RecordObject(stage,"注册本路口范围");stage.walkRegions=stage.GetComponentsInChildren<ReforgeWalkRegion>(true);EditorUtility.SetDirty(stage);}Selection.activeGameObject=go;return region;
    }
}

[CustomEditor(typeof(ReforgeFarmYard))]
public sealed class ReforgeFarmYardEditor:Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("移动牛栏请选「牛栏整体」，修改 RectTransform 的位置；木栏画面、门、碰撞和套犁位已绑定在同一根物体下。牛的定位点是脚底，青色框是身体碰撞。修改请退出运行模式。",MessageType.Info);
        var yard=(ReforgeFarmYard)target;
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button("选中牛栏整体"))Selection.activeGameObject=yard.penRoot!=null?yard.penRoot.gameObject:yard.gameObject;
            if(GUILayout.Button("查看通行范围")){var nav=yard.GetComponentInParent<ReforgeNavigation>();if(nav!=null)Selection.activeGameObject=nav.gameObject;}
        }
        DrawDefaultInspector();
    }
}
