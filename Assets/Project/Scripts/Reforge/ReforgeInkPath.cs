using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ReforgeInkPath : MaskableGraphic
    {
        public Vector2[] points;
        public float width=4;
        public bool fitCircleToRect;
        [Tooltip("水渠等几何图形使用平直边缘；其他笔触保留原有手绘变化。")]
        public bool smoothEdges;
        public bool squareCaps;
        public Texture2D paintTexture;
        [Range(0,1)] public float brushAmount;
        public override Texture mainTexture=>paintTexture!=null?paintTexture:base.mainTexture;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if(fitCircleToRect){Vector2 size=rectTransform.rect.size;points=new Vector2[49];for(int i=0;i<=48;i++){float a=i*Mathf.PI*2/48;points[i]=new Vector2(size.x*.5f+Mathf.Cos(a)*size.x*.5f,-size.y*.5f-Mathf.Sin(a)*size.y*.5f);}}
            mesh.Clear();if(points==null||points.Length<2)return;
            if(smoothEdges){PopulateSmooth(mesh);return;}
            for(int segment=0;segment<points.Length-1;segment++){
                Vector2 start=points[segment],end=points[segment+1],direction=end-start;if(direction.sqrMagnitude<.01f)continue;
                if(squareCaps){Vector2 cap=direction.normalized*width*.5f;start-=cap;end+=cap;direction=end-start;}
                Vector2 normal=new Vector2(-direction.y,direction.x).normalized;int pieces=smoothEdges?1:Mathf.Max(1,Mathf.CeilToInt(direction.magnitude/18));
                for(int i=0;i<pieces;i++){
                    float t0=i/(float)pieces,t1=(i+1)/(float)pieces;
                    float wobble=smoothEdges?0:Mathf.Min(width*.13f,1.1f);
                    Vector2 a=Vector2.Lerp(start,end,t0)+normal*Mathf.Sin(t0*Mathf.PI)*Mathf.Sin(i*1.9f+segment)*wobble;
                    Vector2 b=Vector2.Lerp(start,end,t1)+normal*Mathf.Sin(t1*Mathf.PI)*Mathf.Sin((i+1)*1.9f+segment)*wobble;
                    float variation=smoothEdges?0:Mathf.Min(.8f,width*.07f);float wa=width*.5f+variation*Mathf.Sin(i*2.1f+segment),wb=width*.5f+variation*Mathf.Sin((i+1)*2.1f+segment);
                    int index=mesh.currentVertCount;Color32 paint=color;
                    mesh.AddVert(a+normal*wa,paint,Vector2.zero);mesh.AddVert(a-normal*wa,paint,Vector2.zero);mesh.AddVert(b-normal*wb,paint,Vector2.zero);mesh.AddVert(b+normal*wb,paint,Vector2.zero);
                    mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
                }
            }
        }
        private Vector2 PaintUV(Vector2 point)=>paintTexture!=null?new Vector2(point.x/240f,-point.y/240f):Vector2.zero;
        private void PopulateSmooth(VertexHelper mesh)
        {
            var path=new System.Collections.Generic.List<Vector2>{points[0]};
            for(int i=1;i<points.Length;i++){
                Vector2 a=points[i-1],b=points[i];float length=Vector2.Distance(a,b);if(length<.001f)continue;
                int steps=Mathf.Max(1,Mathf.CeilToInt(length/8));for(int j=1;j<=steps;j++)path.Add(Vector2.Lerp(a,b,j/(float)steps));
            }
            if(path.Count<2)return;
            for(int i=0;i<path.Count;i++){
                Vector2 before=(i==0?path[1]-path[0]:path[i]-path[i-1]).normalized;
                Vector2 after=(i==path.Count-1?path[i]-path[i-1]:path[i+1]-path[i]).normalized;
                Vector2 n0=new Vector2(-before.y,before.x),n1=new Vector2(-after.y,after.x);
                Vector2 miter=(n0+n1).normalized;if(miter.sqrMagnitude<.01f)miter=n1;
                float paint=brushAmount*(Mathf.Sin(path[i].x*.035f+path[i].y*.041f)+.35f*Mathf.Sin(path[i].x*.071f-path[i].y*.023f));
                Vector2 offset=miter*((width*.5f+paint)/Mathf.Max(.3f,Vector2.Dot(miter,n1)));
                Vector2 center=path[i];if(squareCaps&&i==0)center-=before*width*.5f;if(squareCaps&&i==path.Count-1)center+=after*width*.5f;
                mesh.AddVert(center+offset,color,PaintUV(center+offset));mesh.AddVert(center-offset,color,PaintUV(center-offset));
                if(i>0){int p=i*2;mesh.AddTriangle(p-2,p-1,p+1);mesh.AddTriangle(p-2,p+1,p);}
            }
        }
    }
}
