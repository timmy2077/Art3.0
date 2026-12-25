using UnityEngine;
namespace DustBricks.Reforge
{
    /// <summary>Stable binding ID; the visible object and its authored layout live in the prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class ReforgeViewNode : MonoBehaviour
    {
        [HideInInspector] public string binding;
        [HideInInspector] public string sourceText;
        [HideInInspector] public Sprite sourceSprite;
        [HideInInspector] public Vector2 sourcePosition,sourceSize;
        [System.NonSerialized] public string authoredText;
        [System.NonSerialized] public Sprite authoredSprite;
        [System.NonSerialized] public bool bound;
        [System.NonSerialized] public Vector2 authoredPosition,authoredSize;
        [System.NonSerialized] public bool layoutBound;
        [HideInInspector] public float sourceAngle;
        [HideInInspector] public bool angleAuthored;
        [System.NonSerialized] public float authoredAngle;
        [System.NonSerialized] public bool angleBound;
    }
}
