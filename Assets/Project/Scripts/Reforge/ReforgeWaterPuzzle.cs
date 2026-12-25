using UnityEngine;
using UnityEngine.UI;
using U=DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private bool waterHelpOpen,waterHasTrial;
        private static readonly Color WaterStone=new Color(.89f,.77f,.57f);
        private static readonly Color WaterInk=new Color(.29f,.20f,.12f);
        private static readonly Color WaterBlue=new Color(.35f,.52f,.57f);
        private void WaterGridAction(string action,int value=0)
        {
            var flow=content.GetComponentInChildren<ReforgeWaterFlow>(true);if(flow!=null)flow.Clear();
            waterHasTrial=action=="water.test"||(action=="water.latch"&&waterHasTrial);
            var result=Act(action,value,null,false);waterTrialMessage=result.message;RenderOverlay();
            if(action=="water.test"){
                var report=ReforgeWaterNetwork.Evaluate(State);
                if(result.success){waterTrialMessage=report.wheel?"水轮转动，木梁已升起。点击水轮旁的「锁住卡扣」。":report.drain?"水已流向泄水沟，牛道退水。返回场景，拿饲料引牛。":report.mulberry?"桑树旧渠已通水，树后露出采桑图。返回场景调查树后。":result.message;RenderOverlay();}
                content.GetComponentInChildren<ReforgeWaterFlow>(true).Show(report,State);
            }
        }
        private void RenderWaterGrid()
        {
            ReforgeWaterNetwork.Ensure(State);
            var background=overlay.Find("全屏底图").GetComponent<Image>();
            if(U.Baking||!Application.isPlaying){background.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-surface");background.type=Image.Type.Simple;background.color=Color.white;}
            if(U.Baking||!Application.isPlaying){var close=overlay.Find("CloseOverlay").GetComponent<Image>();close.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-tile");close.type=Image.Type.Sliced;close.color=WaterStone;}
            U.Line(overlay,new Vector2(65,112),new Vector2(1850,112),new Color(.40f,.33f,.26f,.26f),2,"水渠页眉线");
            string goal=!State.done[0]?"接通水轮，让木梁升起":!State.done[1]?"木梁已升起，锁住水轮旁的卡扣":!State.done[2]?"改道至泄水沟，排干牛道":"牛道已退水，可以返回引牛";
            U.Text(overlay,"本次目标",goal,650,36,780,48,29,WaterInk,true);
            string status="水轮 · "+(State.done[0]?"已启动":"未启动")+"     卡扣 · "+(State.done[1]?"已锁住":"未锁")+"     牛道 · "+(State.done[2]?"已退水":"积水");
            U.Text(overlay,"机关现状",status,650,83,800,30,21,U.Muted);
            WaterButton(overlay,"WaterHelp","？",1470,25,70,65,()=>{waterHelpOpen=!waterHelpOpen;RenderOverlay();});

            // The board and animated water share the original graph coordinate space.
            var board=U.Rect(content,"水渠棋盘_整体缩放",245,45,1150,720);
            if(U.Baking||!Application.isPlaying)board.localScale=Vector3.one*1.13f;
            var backing=U.Panel(board,"残渠承托",145,45,715,575,new Color(.43f,.37f,.29f,.18f));
            if(U.Baking||!Application.isPlaying){backing.sprite=null;backing.color=new Color(.43f,.37f,.29f,.18f);}
            for(int tile=0;tile<ReforgeWaterNetwork.Count;tile++){
                int id=tile;Vector2 c=ReforgeWaterNetwork.Center(tile);bool anchored=ReforgeWaterNetwork.Fixed(tile);
                var button=U.Button(board,"WaterRotate"+tile,"",c.x-83,c.y-83,166,166,()=>WaterGridAction("water.rotate",id));
                if(U.Baking||!Application.isPlaying){button.image.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-tile");button.image.type=Image.Type.Simple;button.image.color=anchored?new Color(.91f,.89f,.85f):Color.white;}
                button.interactable=!anchored;var colors=button.colors;colors.disabledColor=Color.white;colors.highlightedColor=new Color(1,.98f,.91f);button.colors=colors;
                U.Text(button.transform,"渠片名称",ReforgeWaterNetwork.Name(tile),10,8,72,28,17,U.Muted);
                if(anchored){
                    U.Ring(button.transform,new Vector2(145,20),6,WaterInk,2);
                    U.Line(button.transform,new Vector2(141,16),new Vector2(149,24),WaterInk,2,"固定钉甲");
                    U.Line(button.transform,new Vector2(149,16),new Vector2(141,24),WaterInk,2,"固定钉乙");
                }
            }
            // Composite all banks first, then all walls, then all floors. A later
            // branch can no longer paint its wall across an existing open junction.
            var channelLayers=new Transform[3];
            for(int layer=0;layer<3;layer++)channelLayers[layer]=U.Rect(board,new[]{"渠岸_整层","渠壁_整层","渠底_整层"}[layer],0,0,1150,720);
            for(int tile=0;tile<ReforgeWaterNetwork.Count;tile++){
                for(int path=0;path<3;path++)WaterCurvedPath(channelLayers,"圆弧渠槽_"+tile+"_"+path,ReforgeWaterGeometry.TilePath(State,tile,path));
            }
            WaterChannel(channelLayers,"入口旧渠",new Vector2(40,530),ReforgeWaterNetwork.Center(8)+Vector2.left*83);
            WaterChannel(channelLayers,"断口旧渠",new Vector2(90,335),ReforgeWaterNetwork.Center(4)+Vector2.left*83);
            WaterChannel(channelLayers,"桑树旧渠",ReforgeWaterNetwork.Center(0)+Vector2.down*83,new Vector2(240,-5));
            WaterChannel(channelLayers,"废池旧渠",ReforgeWaterNetwork.Center(3)+Vector2.down*83,new Vector2(765,-5));
            WaterChannel(channelLayers,"水轮旧渠",ReforgeWaterNetwork.Center(7)+Vector2.right*83,new Vector2(995,335));
            WaterChannel(channelLayers,"泄水旧渠",ReforgeWaterNetwork.Center(11)+Vector2.right*83,new Vector2(995,530));
            WaterChannel(channelLayers,"牛道旧渠",ReforgeWaterNetwork.Center(10)+Vector2.up*83,new Vector2(590,680));
            var flowRoot=U.Rect(board,"分支试水动画",0,0,1150,720);var flow=U.Component<ReforgeWaterFlow>(flowRoot.gameObject);
            if(U.Baking||!Application.isPlaying){
                flow.channels=new ReforgeInkPath[40];
                for(int i=0;i<40;i++){var r=U.Rect(flowRoot,"水迹_"+i,0,0,1150,720);U.Component<CanvasRenderer>(r.gameObject);var ink=U.Component<ReforgeInkPath>(r.gameObject);ink.width=21;ink.smoothEdges=true;ink.squareCaps=true;ink.brushAmount=.16f;ink.paintTexture=Resources.Load<Texture2D>("Reforge/Art/water-channel-pigment");ink.raycastTarget=false;flow.channels[i]=ink;}
            }
            WaterOutletArt(board);
            for(int gate=0;gate<2;gate++){
                int id=gate;bool open=State.values[ReforgeWaterNetwork.GateStart+gate]==1;
                float x=ReforgeWaterNetwork.Center(5+gate).x,y=432.5f;
                var button=U.Button(board,"WaterGate"+gate,"",x-38,y-26,76,52,()=>WaterGridAction("water.gate",id));
                button.image.sprite=null;button.image.color=new Color(1,1,1,0);button.transition=Selectable.Transition.None;
                foreach(var path in button.GetComponentsInChildren<ReforgeInkPath>())path.gameObject.SetActive(false);
                foreach(var text in button.GetComponentsInChildren<Text>())text.gameObject.SetActive(false);
                U.Line(button.transform,new Vector2(9,10),new Vector2(9,42),WaterInk,5,"左闸柱");
                U.Line(button.transform,new Vector2(67,10),new Vector2(67,42),WaterInk,5,"右闸柱");
                U.Line(button.transform,new Vector2(9,26),new Vector2(67,26),U.Rust,9,"闸板");
                button.transform.Find("闸板").gameObject.SetActive(!open);
                U.Text(board,"闸口标记"+gate,(gate==0?"西闸":"东闸")+" · "+(open?"开":"关"),x+42,y-13,105,30,18,open?WaterInk:U.Rust);
            }
            bool canLatch=State.done[0]&&!State.done[1];
            var latch=WaterButton(board,"WaterLock",State.done[1]?"卡扣 · 已锁住":"锁住卡扣",915,395,220,51,()=>WaterGridAction("water.latch"),canLatch,23);
            latch.interactable=canLatch;
            WaterButton(content,"InspectAside","对照残画",30,850,245,64,()=>Observe(0),false,26);
            WaterButton(content,"WaterTest","试水",1430,850,330,64,()=>WaterGridAction("water.test"),true,30);
            U.Text(content,"试验结果",waterTrialMessage,325,847,1090,80,24,WaterInk);
            if(waterHasTrial)flow.Show(ReforgeWaterNetwork.Evaluate(State),State,true);
            RenderWaterHelp();
        }
        private static void WaterChannel(Transform[] layers,string name,Vector2 a,Vector2 b,bool visible=true)
        {
            Color[] colors={new Color(.86f,.73f,.51f),new Color(.43f,.30f,.17f),new Color(.67f,.53f,.35f)};
            float[] widths={40,34,28};
            for(int i=0;i<3;i++){
                U.Line(layers[i],a,b,colors[i],widths[i],name);
                var line=layers[i].Find(name).GetComponent<ReforgeInkPath>();line.smoothEdges=true;line.brushAmount=.28f;
                if(U.Baking||!Application.isPlaying)line.paintTexture=Resources.Load<Texture2D>("Reforge/Art/water-channel-pigment");
                line.SetVerticesDirty();line.gameObject.SetActive(visible);
            }
        }
        private static void WaterCurvedPath(Transform[] layers,string name,Vector2[] points)
        {
            Color[] colors={new Color(.86f,.73f,.51f),new Color(.43f,.30f,.17f),new Color(.67f,.53f,.35f)};
            float[] widths={40,34,28};
            for(int i=0;i<3;i++){
                var rect=U.Rect(layers[i],name,0,0,1150,720);U.Component<CanvasRenderer>(rect.gameObject);
                var channel=U.Component<ReforgeInkPath>(rect.gameObject);
                if(U.Baking||!Application.isPlaying){channel.width=widths[i];channel.color=colors[i];channel.paintTexture=Resources.Load<Texture2D>("Reforge/Art/water-channel-pigment");}
                channel.smoothEdges=true;channel.brushAmount=.28f;channel.raycastTarget=false;channel.points=points;channel.SetVerticesDirty();channel.SetMaterialDirty();rect.gameObject.SetActive(points.Length>1);
            }
        }
        private static Button WaterButton(Transform parent,string name,string text,float x,float y,float w,float h,System.Action action,bool primary=false,int size=27)
        {
            var button=U.Button(parent,name,text,x,y,w,h,action,primary,size);
            if(U.Baking||!Application.isPlaying){button.image.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-tile");button.image.type=Image.Type.Sliced;button.image.color=primary?new Color(.66f,.35f,.23f):WaterStone;}
            return button;
        }
        private void WaterOutletArt(Transform board)
        {
            var tree=U.Rect(board,"桑树_出口图",197,-51,100,66);
            U.Line(tree,new Vector2(43,46),new Vector2(43,16),WaterInk,4,"树干");
            U.Line(tree,new Vector2(43,24),new Vector2(20,7),WaterInk,3,"左枝");U.Line(tree,new Vector2(43,29),new Vector2(67,8),WaterInk,3,"右枝");
            for(int i=0;i<7;i++){float x=12+i*10,y=9+Mathf.Abs(3-i)*3;U.Line(tree,new Vector2(x,y),new Vector2(x+13,y-6),new Color(.38f,.40f,.28f),7,"桑叶"+i);}
            U.Text(board,"出口_桑树旧渠","桑树旧渠",290,-36,190,40,23,WaterInk);
            var waste=U.Rect(board,"废池_出口图",727,-45,76,40);
            U.Line(waste,new Vector2(0,3),new Vector2(8,37),WaterInk,3,"池左");U.Line(waste,new Vector2(8,37),new Vector2(65,37),WaterInk,3,"池底");U.Line(waste,new Vector2(65,37),new Vector2(76,3),WaterInk,3,"池右");
            U.Text(board,"出口_废池","废池",816,-35,120,40,23,U.Muted);
            U.Text(board,"出口_泉水入口","泉水入口",-8,470,150,38,23,WaterInk);
            for(int i=0;i<3;i++)U.Line(board,new Vector2(14,509+i*11),new Vector2(70,506+i*11),WaterBlue,3,"泉水纹"+i);
            U.Text(board,"出口_断渠","断渠",15,278,120,38,22,U.Muted);
            U.Line(board,new Vector2(89,316),new Vector2(80,330),U.Rust,3,"断口甲");U.Line(board,new Vector2(80,330),new Vector2(92,343),U.Rust,3,"断口乙");
            U.Ring(board,new Vector2(995,335),38,WaterInk,4);U.Ring(board,new Vector2(995,335),6,WaterInk,3);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Vector2 d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));U.Line(board,new Vector2(995,335)+d*9,new Vector2(995,335)+d*37,WaterInk,3,"水轮辐条"+i);}
            U.Line(board,new Vector2(990,338),new Vector2(968,385),WaterInk,4,"水轮左架");U.Line(board,new Vector2(1000,338),new Vector2(1022,385),WaterInk,4,"水轮右架");
            U.Text(board,"出口_田地水轮","水轮",1043,316,120,40,25,WaterInk,true);
            for(int i=0;i<3;i++)U.Line(board,new Vector2(973,518+i*13),new Vector2(1021,530+i*13),WaterBlue,4,"泄水沟纹"+i);
            U.Line(board,new Vector2(965,502),new Vector2(965,558),WaterInk,3,"沟岸左");U.Line(board,new Vector2(1030,514),new Vector2(1030,570),WaterInk,3,"沟岸右");
            U.Text(board,"出口_泄水沟","泄水沟",1045,520,150,40,24,WaterInk,true);
            for(int i=0;i<3;i++)U.Line(board,new Vector2(559,667+i*11),new Vector2(617,663+i*11),WaterBlue,3,"牛道水纹"+i);
            U.Text(board,"出口_牛道积水","牛道积水",637,665,195,38,22,U.Muted);
        }
        private void RenderWaterHelp()
        {
            // Hidden help is also baked; showing it never creates runtime UI.
            var help=U.Rect(content,"水渠帮助",-60,-135,1920,1080);
            var dismiss=U.Button(help,"WaterHelpDismiss","",0,0,1920,1080,()=>{waterHelpOpen=false;RenderOverlay();});
            dismiss.image.sprite=null;dismiss.image.color=new Color(.16f,.13f,.10f,.65f);dismiss.transition=Selectable.Transition.None;
            foreach(var path in dismiss.GetComponentsInChildren<ReforgeInkPath>())path.gameObject.SetActive(false);
            var card=U.Panel(help,"帮助砖板",420,225,1080,635,WaterStone);card.raycastTarget=true;
            if(U.Baking||!Application.isPlaying){card.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-surface");card.type=Image.Type.Simple;card.color=Color.white;}
            U.Text(help,"帮助标题","接续水渠",475,265,850,55,37,WaterInk,true);
            U.Text(help,"帮助内容","点渠片旋转，带钉的四块古渠不能转动。\n\n点西闸、东闸切换开关：红色闸板横挡表示关闸，开闸时闸板收起。\n\n接好后点「试水」。灰蓝色是水流，赤色标出断口或错误出口。\n\n先接通水轮，再锁住卡扣，最后改道到泄水沟。\n三岔口会同时分流；留意废池、牛道和下方旧渠的回流。",475,345,950,365,26,WaterInk);
            WaterButton(help,"WaterHelpClose","明白了",1100,755,330,62,()=>{waterHelpOpen=false;RenderOverlay();},true,27);
            help.gameObject.SetActive(waterHelpOpen);
        }
    }
}
