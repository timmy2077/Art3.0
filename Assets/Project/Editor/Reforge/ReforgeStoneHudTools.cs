using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors only first chapter UI assets; never builds a player or changes world geometry.</summary>
public static class ReforgeStoneHudTools
{
    public const string Output="Artifacts/Reforge/FarmHUD";
    public const string HudPath="Assets/Project/Prefabs/Reforged/Parts/Level1/UI/HUD/简洁探索界面.prefab";
    private const string Level="Assets/Project/Prefabs/Reforged/Level1.prefab";
    private const string Art="Assets/Project/Art/UI/StoneFarmHUD/";
    private static readonly Color Ink=new Color(.245f,.165f,.105f),Red=new Color(.58f,.18f,.10f);
    private static Font body,title;
    private static Sprite buttonSprite,titleSprite,panelSprite,statusSprite;
    private static T Ensure<T>(GameObject go) where T:Component {var c=go.GetComponent<T>();if(c==null)c=go.AddComponent<T>();return c;}
    private static RectTransform Rect(Transform p,string name,float x,float y,float w,float h)
    {
        var existing=p.Find(name);var r=existing!=null?(RectTransform)existing:new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.gameObject.layer=5;if(existing==null)r.SetParent(p,false);Place(r,x,y,w,h);return r;
    }
    private static void Place(RectTransform r,float x,float y,float w,float h)
    {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    private static void Pin(RectTransform r,float ax,float ay)
    {
        var position=r.anchoredPosition;r.anchorMin=r.anchorMax=new Vector2(ax,ay);r.anchoredPosition=position-new Vector2(1920*ax,-1080*(1-ay));
    }
    private static void Surface(Image im,Sprite sprite,bool clickable=false)
    {im.sprite=sprite;im.type=sprite==buttonSprite?Image.Type.Simple:Image.Type.Sliced;im.pixelsPerUnitMultiplier=3;im.color=Color.white;im.preserveAspect=sprite==buttonSprite;im.raycastTarget=clickable;}
    private static Image Panel(Transform p,string name,Sprite sprite,float x,float y,float w,float h,bool block=false)
    {var r=Rect(p,name,x,y,w,h);var im=Ensure<Image>(r.gameObject);Surface(im,sprite,block);return im;}
    private static Text Label(Transform p,string name,string value,float x,float y,float w,float h,int size,bool heading=false,Color? color=null,TextAnchor align=TextAnchor.MiddleLeft)
    {
        var r=Rect(p,name,x,y,w,h);var t=Ensure<Text>(r.gameObject);t.text=value;t.font=heading?title:body;t.fontSize=size;t.color=color??Ink;t.raycastTarget=false;t.alignment=align;t.lineSpacing=1.1f;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
    }
    private static void Stroke(Transform p,string name,float width,params float[] xy)
    {
        var r=Rect(p,name,0,0,64,64);var ink=Ensure<ReforgeInkPath>(r.gameObject);
        ink.color=Ink;ink.width=width;ink.raycastTarget=false;ink.fitCircleToRect=false;ink.points=Enumerable.Range(0,xy.Length/2).Select(i=>new Vector2(xy[i*2],-xy[i*2+1])).ToArray();ink.SetVerticesDirty();
    }
    private static void Icon(Transform p,string kind,float x,float y,float size)
    {
        var root=Rect(p,"手绘图标_"+kind,x,y,64,64);root.localScale=Vector3.one*(size/64);
        if(kind=="地图"){
            Stroke(root,"折地图边",2.6f,8,15,23,8,40,15,55,9,55,49,40,56,23,49,8,55,8,15);Stroke(root,"左折线",2,23,8,23,49);Stroke(root,"右折线",2,40,15,40,56);Stroke(root,"小径",2.5f,15,36,21,31,29,37,36,29,46,26);Stroke(root,"路标",2.2f,43,20,47,17,51,20,47,25,43,20);
        }else if(kind=="手记"){
            Stroke(root,"简牍外沿",2.6f,12,9,51,10,52,53,11,53,12,9);Stroke(root,"简绳上",2.6f,8,18,55,19);Stroke(root,"简绳下",2.6f,9,45,55,44);Stroke(root,"简一",2,21,10,21,53);Stroke(root,"简二",2,33,10,33,52);Stroke(root,"简三",2,44,10,44,53);Stroke(root,"墨记",2.7f,26,25,29,26,26,32,29,36);
        }else if(kind=="菜单"){
            Stroke(root,"上墨线",3.2f,12,17,29,16,50,18);Stroke(root,"中墨线",3.2f,12,32,34,31,51,32);Stroke(root,"下墨线",3.2f,12,47,30,46,49,47);Stroke(root,"刻点",3,6,17,7,18);Stroke(root,"刻点二",3,6,32,7,33);Stroke(root,"刻点三",3,6,47,7,48);
        }else if(kind=="设置"){
            var outline=new System.Collections.Generic.List<float>();
            for(int i=0;i<=32;i++){
                float angle=i*Mathf.PI/16f;
                float radius=i%4==1||i%4==2?26f:20f;
                outline.Add(32+Mathf.Cos(angle)*radius);outline.Add(32+Mathf.Sin(angle)*radius);
            }
            Stroke(root,"齿轮外沿",2.7f,outline.ToArray());
            var inner=new System.Collections.Generic.List<float>();
            for(int i=0;i<=24;i++){
                float angle=i*Mathf.PI/12f;inner.Add(32+Mathf.Cos(angle)*9);inner.Add(32+Mathf.Sin(angle)*9);
            }
            Stroke(root,"齿轮中心",2.7f,inner.ToArray());
        }else if(kind=="行囊"){
            Stroke(root,"囊身",2.8f,17,22,12,44,15,52,25,56,43,55,51,49,52,39,47,22,17,22);Stroke(root,"囊口",3,16,19,31,22,49,19);Stroke(root,"提绳",2.5f,21,17,22,9,29,6,37,8,42,17);Stroke(root,"绳结",2.3f,31,21,26,29,32,26,38,31,34,21);
        }else if(kind=="线索"){
            Stroke(root,"眼形",2.6f,6,31,14,21,27,17,40,19,56,31,45,40,32,45,18,41,6,31);Stroke(root,"瞳纹",2.5f,26,24,34,24,39,31,34,38,27,38,23,32,26,24);Stroke(root,"瞳点",3,30,28,33,33);
        }else if(kind=="提示"){
            Stroke(root,"灯盏",2.7f,10,36,53,36,47,44,39,48,24,48,16,44,10,36);Stroke(root,"灯足",2.7f,30,48,29,55,40,55);Stroke(root,"灯火",2.5f,28,31,23,22,27,14,32,7,33,17,39,23,35,31,28,31);Stroke(root,"灯芯",2.2f,30,35,31,27);
        }else if(kind=="拼图"){
            Stroke(root,"拼块外框",2.5f,10,10,51,10,51,52,10,52,10,10);Stroke(root,"拼块竖缝",2.3f,30,10,30,21,35,21,38,26,35,31,30,31,30,52);Stroke(root,"拼块横缝",2.3f,10,30,20,30,20,35,25,38,30,35,30,30,51,30);
        }else if(kind=="图录"){
            Stroke(root,"砖画外沿",2.6f,11,8,52,11,50,51,11,54,11,8);Stroke(root,"后砖",2.2f,7,16,7,57,44,59);Stroke(root,"画鹿身",2.2f,21,31,28,25,39,29,44,24,46,27,42,34,27,36,21,31);Stroke(root,"鹿足",2.1f,27,35,24,44,23,46);Stroke(root,"鹿后足",2.1f,37,35,40,44);Stroke(root,"鹿角",2,44,24,43,17,38,14,43,18,47,14);
        }else if(kind=="调查"){
            Stroke(root,"目镜",2.7f,12,13,20,8,31,9,39,15,41,25,37,34,29,39,18,37,11,29,9,21,12,13);Stroke(root,"镜柄",4,37,35,52,53);Stroke(root,"镜光",2,17,18,22,14,28,14);
        }
    }
    private static void Colors(Button b)
    {
        b.transition=Selectable.Transition.ColorTint;b.navigation=new Navigation{mode=Navigation.Mode.None};var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1,.96f,.87f);c.pressedColor=new Color(.76f,.62f,.47f);c.disabledColor=new Color(.65f,.61f,.54f,.65f);c.selectedColor=Color.white;c.fadeDuration=.1f;b.colors=c;
    }
    private static void IconButton(Button b,string caption,string icon,float x,float y,float w=100,float h=108)
    {
        Place((RectTransform)b.transform,x,y,w,h);Surface(b.GetComponent<Image>(),buttonSprite,true);Colors(b);
        var old=b.GetComponentInChildren<Text>(true);Place(old.rectTransform,4,h-43,w-8,28);old.text=caption;old.font=body;old.fontSize=21;old.color=Ink;old.alignment=TextAnchor.MiddleCenter;old.raycastTarget=false;
        Icon(b.transform,icon,(w-48)/2,12,48);
    }
    private static void Import(string name,Vector4 border)
    {
        string path=Art+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;ti.alphaIsTransparency=true;ti.mipmapEnabled=false;ti.wrapMode=TextureWrapMode.Clamp;ti.filterMode=FilterMode.Bilinear;ti.npotScale=TextureImporterNPOTScale.None;ti.maxTextureSize=1024;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.spriteBorder=border;ti.spritePixelsPerUnit=100;ti.SaveAndReimport();
    }
    private static void Backup(string path){string dest="Artifacts/Reforge/BeforeStoneFarmHUD/"+path;if(File.Exists(dest))return;Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(path,dest);}
    [MenuItem("尘封砖语/第一关/精简右上角探索入口")]
    public static void ApplyCompactTopBar()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");
        body=catalog.bodyFont;title=catalog.titleFont;
        buttonSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"stone-button.png");
        Backup(HudPath);
        var root=PrefabUtility.LoadPrefabContents(HudPath);
        try{
            CompactTopBar(root.GetComponent<ReforgeExplorationHUD>());
            if(PrefabUtility.SaveAsPrefabAsset(root,HudPath)==null)throw new InvalidOperationException("探索界面预制体保存失败");
        }finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output+"/CompactTopBar-APPLIED.txt",DateTime.UtcNow.ToString("o"));
    }
    private static void CompactTopBar(ReforgeExplorationHUD hud)
    {
        hud.hints.transform.SetParent(hud.transform,false);
        hud.restoration.transform.SetParent(hud.transform,false);
        if(hud.journal!=null)UnityEngine.Object.DestroyImmediate(hud.journal.gameObject);
        if(hud.tools!=null)UnityEngine.Object.DestroyImmediate(hud.tools.gameObject);
        if(hud.drawer!=null)UnityEngine.Object.DestroyImmediate(hud.drawer.gameObject);
        hud.journal=null;hud.tools=null;hud.drawer=null;hud.drawerClose=null;hud.collection=null;hud.evidenceMap=null;
        var stone=hud.GetComponent<ReforgeStoneHudView>();if(stone!=null)stone.inventoryMark=null;
        var oldMenu=hud.menu.transform.Find("手绘图标_菜单");if(oldMenu!=null)UnityEngine.Object.DestroyImmediate(oldMenu.gameObject);
        hud.menu.gameObject.name="设置入口";
        IconButton(hud.map,"地图","地图",1426,24);
        IconButton(hud.hints,"提示","提示",1538,24);
        IconButton(hud.restoration,"拼图修复","拼图",1650,24);
        IconButton(hud.menu,"设置","设置",1762,24);
        foreach(var button in new[]{hud.map,hud.hints,hud.restoration,hud.menu}){
            Pin((RectTransform)button.transform,1,1);
            button.gameObject.SetActive(true);
        }
        hud.compactTopBar=true;
    }
    [MenuItem("尘封砖语/第一关/升级石砖探索主界面（不打包）")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出运行模式。");
        Directory.CreateDirectory(Output);Import("stone-title",new Vector4(68,50,68,50));Import("stone-button",new Vector4(60,60,60,60));Import("stone-panel",new Vector4(65,65,65,65));Import("stone-status",new Vector4(48,36,48,36));
        buttonSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"stone-button.png");titleSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"stone-title.png");panelSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"stone-panel.png");statusSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"stone-status.png");
        var catalog=AssetDatabase.LoadAssetAtPath<ReforgeArtCatalog>("Assets/Project/Resources/Reforge/Catalog.asset");body=catalog.bodyFont;title=catalog.titleFont;
        Backup(HudPath);var root=PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var hud=root.GetComponent<ReforgeExplorationHUD>();var stone=Ensure<ReforgeStoneHudView>(root);stone.hud=hud;
            var titlePanel=Panel(root.transform,"石砖题签",titleSprite,24,22,402,112);titlePanel.transform.SetAsFirstSibling();stone.titleFrame=titlePanel.gameObject;
            Label(titlePanel.transform,"章节小签","尘封砖语   /   第一砖",27,13,300,25,17,false,Red);
            hud.location.transform.SetParent(titlePanel.transform,false);Place(hud.location.rectTransform,27,43,348,46);hud.location.font=title;hud.location.fontSize=29;hud.location.color=Ink;hud.location.text="被打乱的春耕图";hud.location.raycastTarget=false;
            var phase=Panel(root.transform,"田间进度石签",statusSprite,32,142,385,52);stone.phaseFrame=phase.gameObject;stone.phaseText=Label(phase.transform,"当前探索阶段","循水复耕 · 察看水轮与田渠",20,6,345,38,19);
            CompactTopBar(hud);
            var note=Panel(root.transform,"田间消息石签",statusSprite,510,932,900,100);note.transform.SetAsLastSibling();stone.noticeVisibility=Ensure<CanvasGroup>(note.gameObject);stone.noticeVisibility.alpha=0;stone.noticeVisibility.blocksRaycasts=false;
            Label(note.transform,"消息朱印","记",22,30,46,38,26,true,Red,TextAnchor.MiddleCenter);stone.noticeText=Label(note.transform,"消息正文","",82,16,790,70,22);
            var help=Panel(root.transform,"键盘操作石签",statusSprite,30,988,354,52);stone.keyboardHint=help.gameObject;Label(help.transform,"键盘操作说明","WASD 移动    E 调查    Esc 返回",20,9,320,32,17);
            IconButton(hud.interact,"调查","调查",1570,944,132,102);hud.observe.gameObject.SetActive(false);
            var pad=Rect(root.transform,"触屏方向石砖",28,847,280,184);stone.touchPad=pad.gameObject;stone.touchDirections=new ReforgeHold[4];
            Vector2[] dpos={new Vector2(0,96),new Vector2(96,96),new Vector2(96,0),new Vector2(192,96)};Vector2[] directions={Vector2.left,Vector2.down,Vector2.up,Vector2.right};
            for(int i=0;i<4;i++){
                var key=Panel(pad,"触屏方向_"+i,buttonSprite,dpos[i].x,dpos[i].y,88,88,true);var b=Ensure<Button>(key.gameObject);b.targetGraphic=key;Colors(b);
                var hold=Ensure<ReforgeHold>(key.gameObject);hold.direction=directions[i];stone.touchDirections[i]=hold;
                var icon=Rect(key.transform,"方向墨迹",12,12,64,64);
                if(i==0){Stroke(icon,"箭杆",3.5f,48,32,17,32,29,19);Stroke(icon,"箭翼",3.5f,17,32,29,45);}
                if(i==1){Stroke(icon,"箭杆",3.5f,32,16,32,48,19,35);Stroke(icon,"箭翼",3.5f,32,48,45,35);}
                if(i==2){Stroke(icon,"箭杆",3.5f,32,48,32,16,19,29);Stroke(icon,"箭翼",3.5f,32,16,45,29);}
                if(i==3){Stroke(icon,"箭杆",3.5f,16,32,48,32,35,19);Stroke(icon,"箭翼",3.5f,48,32,35,45);}
            }
            pad.gameObject.SetActive(false);
            Pin((RectTransform)hud.interact.transform,1,0);Pin(note.rectTransform,.5f,0);Pin(help.rectTransform,0,0);Pin(pad,0,0);
            PrefabUtility.SaveAsPrefabAsset(root,HudPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        Backup(Level);var level=PrefabUtility.LoadPrefabContents(Level);
        try
        {
            var game=level.GetComponent<ReforgeGame>();var hud=level.GetComponentInChildren<ReforgeExplorationHUD>(true);var stone=hud.GetComponent<ReforgeStoneHudView>();var design=level.GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");
            stone.sourceNotice=design.Find("即时反馈").GetComponent<Text>();PrefabUtility.RecordPrefabInstancePropertyModifications(stone);
            string[] spots={"FarmWater","FarmLatch","FarmCows","FarmFarmer","FarmTree","FarmPlough"};
            foreach(var b in game.navigation.GetComponentsInChildren<Button>(true).Where(b=>spots.Contains(b.name)||b.name=="牛栏门开关"))
            {
                Surface(b.GetComponent<Image>(),statusSprite,true);Colors(b);var text=b.GetComponentInChildren<Text>(true);text.fontSize=22;text.color=Ink;
                foreach(var line in b.GetComponentsInChildren<ReforgeInkPath>(true)){line.color=Color.clear;line.SetVerticesDirty();PrefabUtility.RecordPrefabInstancePropertyModifications(line);}
                PrefabUtility.RecordPrefabInstancePropertyModifications(b.GetComponent<Image>());PrefabUtility.RecordPrefabInstancePropertyModifications(b);PrefabUtility.RecordPrefabInstancePropertyModifications(text);
            }
            PrefabUtility.SaveAsPrefabAsset(level,Level);
        }
        finally{PrefabUtility.UnloadPrefabContents(level);}
        AssetDatabase.SaveAssets();
    }
    public static void ApplyAndVerify(){Apply();ReforgeStoneHudVerification.Verify();}
}
