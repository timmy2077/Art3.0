using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public static class ReforgeUI
    {
        public static readonly Color Ink = new Color(.20f, .13f, .08f);
        public static readonly Color Rust = new Color(.62f, .24f, .12f);
        public static readonly Color Paper = new Color(.96f, .88f, .71f);
        public static readonly Color Light = new Color(.99f, .95f, .85f);
        public static readonly Color Muted = new Color(.43f, .35f, .26f);
        public static readonly Color LineColor = new Color(.49f, .34f, .20f, .45f);
        public static Font Font;
        public static Font TitleFont;
        public static Sprite Surface;
        public static bool Baking;
        public static bool StrictValidation;
        public static bool CollectionPreviewLocked;
        private static readonly System.Collections.Generic.Dictionary<string,int> cursors=new System.Collections.Generic.Dictionary<string,int>();
        public static void Begin(){cursors.Clear();}
        public static T Component<T>(GameObject go) where T:Component
        {
            var component=go.GetComponent<T>();if(component!=null)return component;
            bool recoverCloseOutline=go.name=="墨线"&&go.transform.parent!=null&&go.transform.parent.name=="CloseOverlay";
            if((Application.isPlaying||StrictValidation)&&!Baking&&!recoverCloseOutline)throw new InvalidOperationException("预制体缺少组件："+go.name+" / "+typeof(T).Name);
            return go.AddComponent<T>();
        }
        private static bool Authoring => !StrictValidation&&(Baking||!Application.isPlaying);
        public static float PointerScale(Transform target)
        {
            var canvas=target.GetComponentInParent<Canvas>();var fit=target.GetComponentInParent<ReforgeDesignFit>();
            return (canvas!=null?canvas.scaleFactor:1)*(fit!=null?fit.transform.localScale.x:1);
        }
        public static Vector2 PointerDelta(Transform target,Vector2 delta)
        {var canvas=target.GetComponentInParent<Canvas>();var fit=target.GetComponentInParent<ReforgeDesignFit>();float c=canvas!=null?canvas.scaleFactor:1;Vector3 s=fit!=null?fit.transform.localScale:Vector3.one;return new Vector2(delta.x/(c*s.x),delta.y/(c*s.y));}

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var coordinates=parent.GetComponent<ReforgeCoordinateSpace>();if(coordinates!=null){x*=coordinates.scale.x;y*=coordinates.scale.y;}
            string cursor=parent.GetInstanceID()+"/"+name;int index;cursors.TryGetValue(cursor,out index);cursors[cursor]=index+1;string binding=name+"#"+index;
            foreach(Transform child in parent){var node=child.GetComponent<ReforgeViewNode>();if(node!=null&&node.binding==binding){child.gameObject.SetActive(true);var rect=(RectTransform)child;if(!Authoring){if(!node.layoutBound){node.authoredPosition=rect.anchoredPosition;node.authoredSize=rect.sizeDelta;node.layoutBound=true;}rect.anchoredPosition=node.authoredPosition+new Vector2(x,-y)-node.sourcePosition;rect.sizeDelta=node.authoredSize+new Vector2(w,h)-node.sourceSize;}return rect;}}
            bool recoverCloseOutline=parent.name=="CloseOverlay"&&name=="墨线";
            if(!Authoring&&!recoverCloseOutline)throw new InvalidOperationException("预制体缺少界面节点："+parent.name+"/"+binding+"。请安装可编辑版本。");
            var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent, false); t.anchorMin = t.anchorMax = new Vector2(0, 1); t.pivot = new Vector2(0, 1);
            t.anchoredPosition = new Vector2(x, -y); t.sizeDelta = new Vector2(w, h);
            var marker=t.gameObject.AddComponent<ReforgeViewNode>();marker.binding=binding;marker.sourcePosition=t.anchoredPosition;marker.sourceSize=t.sizeDelta;return t;
        }
        public static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var r = Rect(parent, name, x, y, w, h);bool fresh=r.GetComponent<Image>()==null;var im = Component<Image>(r.gameObject);if(!fresh)return im;im.color = color; im.raycastTarget = false;
            if(Surface!=null&&color.r>.55f&&color.g>.55f&&w>60&&h>38){im.sprite=Surface;im.type=Image.Type.Tiled;im.color=Color.Lerp(Color.white,color,.12f);im.color=new Color(im.color.r,im.color.g,im.color.b,color.a);}
            return im;
        }
        public static Image Art(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, bool contain = true)
        {
            Image im = Panel(parent, name, x, y, w, h, Color.white);var node=im.GetComponent<ReforgeViewNode>();
            if(Authoring){if(node.sourceSprite==null){node.sourceSprite=sprite;im.sprite=sprite;}im.type=Image.Type.Simple;im.preserveAspect=contain;}
            else{if(!node.bound){node.authoredSprite=im.sprite;node.bound=true;}im.sprite=im.GetComponentInParent<ReforgeSharedView>()!=null?sprite:sprite==node.sourceSprite?node.authoredSprite:sprite;}return im;
        }
        public static Text Text(Transform parent, string name, string content, float x, float y, float w, float h, int size = 28, Color? color = null, bool title = false, TextAnchor align = TextAnchor.UpperLeft)
        {
            var r = Rect(parent, name, x, y, w, h);var existing=r.GetComponent<Text>();var node=r.GetComponent<ReforgeViewNode>();
            if(existing!=null){if(!Authoring){if(!node.bound){node.authoredText=existing.text;node.bound=true;}existing.text=existing.GetComponentInParent<ReforgeSharedView>()!=null?content:content==node.sourceText?node.authoredText:content;}return existing;}
            var t = Component<Text>(r.gameObject);node.sourceText=content;
            t.font = title && TitleFont != null ? TitleFont : Font; t.fontSize = size; t.color = color ?? Ink; t.text = content;
            t.alignment = align; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = 1.15f; t.raycastTarget = false; t.supportRichText = true; return t;
        }
        public static Button Button(Transform parent, string name, string caption, float x, float y, float w, float h, Action click, bool primary = false, int size = 27, bool outline = true)
        {
            Image im = Panel(parent, name, x, y, w, h, primary ? Rust : new Color(.93f, .84f, .66f)); im.raycastTarget = true;
            var b = Component<Button>(im.gameObject); b.targetGraphic = im;b.onClick.RemoveAllListeners();
            var colors = b.colors; colors.highlightedColor = new Color(1, .95f, .82f); colors.pressedColor = new Color(.78f, .66f, .47f); colors.disabledColor = new Color(.6f, .56f, .48f, .5f); b.colors = colors;
            if (click != null) b.onClick.AddListener(() => click());
            Text(im.transform, "Label", caption, 10, 0, w - 20, h, size, primary ? Light : Ink, false, TextAnchor.MiddleCenter);
            if(outline)Outline(im.transform,2,2,w-4,h-4,new Color(.28f,.17f,.08f,.35f),1.5f);
            return b;
        }
        public static void Line(Transform parent, Vector2 a, Vector2 b, Color? color = null, float thickness = 4, string name = "墨线")
        {
            Vector2 d = b - a; var r = Rect(parent, name, a.x, a.y, d.magnitude, thickness);
            r.pivot = new Vector2(0, .5f);float angle=-Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;var node=r.GetComponent<ReforgeViewNode>();
            Component<CanvasRenderer>(r.gameObject);var ink=Component<ReforgeInkPath>(r.gameObject);if(ink.points==null||ink.points.Length==0){ink.color=color??Ink;ink.width=thickness;ink.points=new[]{Vector2.zero,new Vector2(d.magnitude,0)};node.sourceAngle=angle;node.angleAuthored=true;r.localEulerAngles=new Vector3(0,0,angle);}
            else if(!Authoring){if(!node.angleBound){node.authoredAngle=r.localEulerAngles.z;if(!node.angleAuthored)node.sourceAngle=node.authoredAngle;node.angleBound=true;}r.localEulerAngles=new Vector3(0,0,node.authoredAngle+Mathf.DeltaAngle(node.sourceAngle,angle));if(Mathf.Abs(d.magnitude-node.sourceSize.x)>.01f&&ink.points.Length==2){ink.points[1]=new Vector2(d.magnitude,0);ink.SetVerticesDirty();}}
            ink.raycastTarget=false;
        }
        public static void Outline(Transform p, float x, float y, float w, float h, Color? color = null, float t = 3)
        { Line(p, new Vector2(x,y),new Vector2(x+w,y),color,t); Line(p,new Vector2(x+w,y),new Vector2(x+w,y+h),color,t); Line(p,new Vector2(x+w,y+h),new Vector2(x,y+h),color,t); Line(p,new Vector2(x,y+h),new Vector2(x,y),color,t); }
        public static void Ring(Transform p, Vector2 center, float radius, Color? color = null, float width = 3)
        {
            var r=Rect(p,"手绘圆纹",center.x-radius,center.y-radius,radius*2,radius*2);Component<CanvasRenderer>(r.gameObject);var ink=Component<ReforgeInkPath>(r.gameObject);ink.raycastTarget=false;ink.fitCircleToRect=true;ink.SetVerticesDirty();if(ink.points!=null&&ink.points.Length>0)return;ink.width=width;ink.color=color??Ink;
            ink.points=new Vector2[49];for(int i=0;i<=48;i++){float a=i*Mathf.PI*2/48;float rr=radius+Mathf.Sin(i*1.7f)*Mathf.Min(1.2f,width*.2f);ink.points[i]=new Vector2(radius+Mathf.Cos(a)*rr,-radius-Mathf.Sin(a)*rr);}
        }
        public static void Arrow(Transform p, Vector2 from, Vector2 to, Color? color = null, float width = 4)
        {
            Line(p, from, to, color, width); Vector2 back = (from - to).normalized * 15;
            Line(p, to, to + new Vector2(back.x - back.y * .6f, back.y + back.x * .6f), color, width);
            Line(p, to, to + new Vector2(back.x + back.y * .6f, back.y - back.x * .6f), color, width);
        }
        public static void Clear(Transform t)
        { Begin();foreach(var node in t.GetComponentsInChildren<ReforgeViewNode>(true))if(node.transform!=t)node.gameObject.SetActive(false); }
        public static ScrollRect Scroll(Transform parent, string name, float x, float y, float w, float h, out RectTransform content)
        {
            RectTransform r = Rect(parent, name, x,y,w,h);Image bg=Component<Image>(r.gameObject);bg.color=new Color(1,1,1,.01f);
            var sr=Component<ScrollRect>(r.gameObject);RectTransform viewport=Rect(r,"Viewport",0,0,w,h);
            Component<RectMask2D>(viewport.gameObject); content=Rect(viewport,"Content",0,0,w,h);sr.viewport=viewport;sr.content=content;sr.horizontal=false;sr.scrollSensitivity=35;sr.movementType=ScrollRect.MovementType.Clamped;return sr;
        }
    }

}
