using System;
using UnityEngine;
namespace DustBricks.Reforge
{
    /// <summary>Instant repulsion that traces the whole jump through the existing walkable map.</summary>
    public static class ReforgeCowRepulsion
    {
        private static readonly float[] Angles={0,25,-25,50,-50,75,-75,90,-90};
        public static Vector2 Repel(Vector2 cow,Vector2 player,float radius,float jump,Func<Vector2,Vector2> clamp,Func<Vector2,Vector2,Vector2> trace)
        {
            Vector2 delta=cow-player;float distance=delta.magnitude;if(radius<=0||jump<=0||distance>=radius)return cow;
            Vector2 direction=distance>.001f?delta/distance:Vector2.right;
            float step=Mathf.Max(jump,radius+40-distance);Vector2 best=cow;float bestDistance=distance;
            foreach(float angle in Angles){float a=angle*Mathf.Deg2Rad;Vector2 away=new Vector2(direction.x*Mathf.Cos(a)-direction.y*Mathf.Sin(a),direction.x*Mathf.Sin(a)+direction.y*Mathf.Cos(a));Vector2 next=trace(cow,clamp(cow+away*step));float separation=Vector2.Distance(next,player);if(separation>bestDistance+.5f){best=next;bestDistance=separation;if(angle==0&&Vector2.Distance(next,cow)>step*.9f)break;}}
            return best;
        }
    }
}
