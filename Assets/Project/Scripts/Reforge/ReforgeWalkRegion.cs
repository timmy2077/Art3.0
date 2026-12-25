using UnityEngine;
namespace DustBricks.Reforge
{
    public sealed class ReforgeWalkRegion:MonoBehaviour
    {
        [Tooltip("此物体的局部坐标：右为正X，下为正Y。移动物体或父物体时，通行范围一起移动。")]
        public Vector2[] polygon;
        public bool blocked;
        private ReforgeNavigation owner;
        private Transform Map { get { if(owner==null)owner=GetComponentInParent<ReforgeNavigation>();return owner!=null?owner.transform:transform; } }
        private Matrix4x4 RegionToMap
        {
            get{
                // Stay in map space. World-space inversion is singular when an inactive UI canvas
                // has a zero scale, and would also make navigation depend on screen resolution.
                Matrix4x4 matrix=Matrix4x4.identity;Transform map=Map;
                for(Transform t=transform;t!=null&&t!=map;t=t.parent)matrix=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)*matrix;
                return matrix;
            }
        }
        public Matrix4x4 MapTransform=>RegionToMap;
        public Vector2 MapVertex(int index)
        {
            Vector2 p=polygon[index];Vector3 mapped=RegionToMap.MultiplyPoint3x4(new Vector3(p.x,-p.y,0));return new Vector2(mapped.x,mapped.y);
        }
        public bool Contains(Vector2 position)
        {
            if(polygon==null||polygon.Length<3)return false;Vector3 local=RegionToMap.inverse.MultiplyPoint3x4(position);Vector2 p=new Vector2(local.x,-local.y);bool inside=false;
            for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){Vector2 a=polygon[i],b=polygon[j];if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;
        }
        public bool IntersectsBody(Vector2 center,Vector2 half)
        {
            if(polygon==null||polygon.Length<3)return false;if(Contains(center))return true;
            var box=new Rect(center-half,half*2);
            for(int i=0;i<polygon.Length;i++){
                Vector2 a=MapVertex(i),b=MapVertex((i+1)%polygon.Length);if(box.Contains(a))return true;
                float low=0,high=1;Vector2 d=b-a;
                if(Clip(-d.x,a.x-box.xMin,ref low,ref high)&&Clip(d.x,box.xMax-a.x,ref low,ref high)&&Clip(-d.y,a.y-box.yMin,ref low,ref high)&&Clip(d.y,box.yMax-a.y,ref low,ref high))return true;
            }
            return false;
        }
        private static bool Clip(float p,float q,ref float low,ref float high)
        {if(Mathf.Abs(p)<.0001f)return q>=0;float t=q/p;if(p<0){if(t>high)return false;low=Mathf.Max(low,t);}else{if(t<low)return false;high=Mathf.Min(high,t);}return true;}
        private void OnDrawGizmosSelected(){if(polygon==null)return;Gizmos.color=blocked?Color.red:Color.green;for(int i=0;i<polygon.Length;i++){Vector2 a=polygon[i],b=polygon[(i+1)%polygon.Length];Gizmos.DrawLine(transform.TransformPoint(new Vector3(a.x,-a.y)),transform.TransformPoint(new Vector3(b.x,-b.y)));}}
    }
}
