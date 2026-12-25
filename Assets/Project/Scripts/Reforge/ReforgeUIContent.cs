using System;
using UnityEngine;
namespace DustBricks.Reforge
{
    [CreateAssetMenu(menuName="尘封砖语/界面内容数据")]
    public sealed class ReforgeUIContent : ScriptableObject
    {
        [Serializable] public sealed class Artwork
        {
            public string title;
            [TextArea(3,10)] public string description;
            public Sprite picture;
        }
        [Serializable] public sealed class Evidence
        {
            public string title;
            [TextArea(3,12)] public string body;
            public Sprite picture;
        }
        [Serializable] public sealed class Chapter
        {
            public string speaker;
            public Sprite portrait;
            [TextArea(3,12)] public string dialogue;
            public Evidence[] evidence;
        }
        public Artwork[] artworks;
        public Chapter[] chapters;
    }
}
