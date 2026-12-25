using System.Collections.Generic;
using UnityEngine;

namespace DustBricks.Reforge
{
    public sealed class ReforgeWaterFlow:MonoBehaviour
    {
        [Tooltip("每条水迹都是可编辑子物体，不在运行时创建界面。")]
        public ReforgeInkPath[] channels;
        [Min(.2f)] public float duration=1.8f;
        private List<ReforgeWaterStroke> strokes;
        private readonly List<Vector2[]> paths=new List<Vector2[]>();
        private sealed class WetJunction{public Vector2[] points;public int depth;public bool bad;}
        private readonly List<WetJunction> junctions=new List<WetJunction>();
        private float elapsed;
        private int layers;
        public bool IsAnimating { get; private set; }
        public void Show(ReforgeWaterReport report,ReforgeState state,bool complete=false)
        {
            Clear();foreach(var channel in channels)channel.gameObject.SetActive(true);strokes=report.strokes;layers=1;foreach(var stroke in strokes){layers=Mathf.Max(layers,stroke.depth+1);paths.Add(ReforgeWaterGeometry.StrokePath(state,report,stroke));}elapsed=complete?duration:0;IsAnimating=!complete;Draw(complete?1:0);
            if(state!=null)for(int tile=0;tile<12;tile++){
                int ports=ReforgeWaterNetwork.Ports(state,tile),count=0;for(int d=0;d<4;d++)count+=(ports>>d)&1;if(count!=3)continue;
                int wet=0,depth=0;bool bad=false;
                foreach(var stroke in strokes){
                    bool from=ReforgeWaterGeometry.TileAt(stroke.from)==tile,to=ReforgeWaterGeometry.TileAt(stroke.to)==tile;if(!from&&!to)continue;
                    Vector2 direction=from?stroke.to-stroke.from:stroke.from-stroke.to;
                    int port=Mathf.Abs(direction.x)>Mathf.Abs(direction.y)?(direction.x>0?1:3):(direction.y>0?0:2);
                    wet|=1<<port;depth=Mathf.Max(depth,stroke.depth);bad|=stroke.bad;
                }
                if((wet&ports)!=ports)continue;
                for(int path=0;path<3;path++)junctions.Add(new WetJunction{points=ReforgeWaterGeometry.JunctionPath(state,tile,path),depth=depth,bad=bad});
            }
            Draw(complete?1:0);
        }
        public void Clear()
        {
            IsAnimating=false;strokes=null;paths.Clear();junctions.Clear();if(channels==null)return;
            foreach(var channel in channels){if(channel==null)continue;channel.points=new Vector2[0];channel.SetVerticesDirty();}
        }
        private void Update(){if(!IsAnimating)return;elapsed+=Time.unscaledDeltaTime;float progress=Mathf.Clamp01(elapsed/duration);Draw(progress);if(progress>=1)IsAnimating=false;}
        private void OnDisable(){IsAnimating=false;}
        private void Draw(float progress)
        {
            for(int i=0;i<strokes.Count&&i<channels.Length;i++){
                var stroke=strokes[i];var channel=channels[i];float t=Mathf.Clamp01(progress*layers-stroke.depth);channel.color=stroke.bad?ReforgeUI.Rust:new Color(.35f,.52f,.57f);
                channel.squareCaps=true;channel.points=ReforgeWaterGeometry.Reveal(paths[i],t);channel.SetVerticesDirty();
            }
            for(int i=0;i<junctions.Count&&strokes.Count+i<channels.Length;i++){
                var junction=junctions[i];var channel=channels[strokes.Count+i];
                channel.color=junction.bad?ReforgeUI.Rust:new Color(.35f,.52f,.57f);
                channel.squareCaps=false;channel.points=progress*layers-junction.depth>=1?junction.points:new Vector2[0];channel.SetVerticesDirty();
            }
        }
    }
}
