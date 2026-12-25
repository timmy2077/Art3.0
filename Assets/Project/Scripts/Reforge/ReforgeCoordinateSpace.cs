using UnityEngine;
namespace DustBricks.Reforge
{
    public sealed class ReforgeCoordinateSpace:MonoBehaviour
    {
        public Vector2 scale=Vector2.one;
        public Vector2 Map(Vector2 p)=>Vector2.Scale(p,scale);
    }
}
