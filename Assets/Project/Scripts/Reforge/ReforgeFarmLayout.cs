using UnityEngine;

namespace DustBricks.Reforge
{
    // 2700 * 1536 = 2 * 1920 * 1080. These are map extents, never object scales.
    public static class ReforgeFarmLayout
    {
        public static readonly Vector2 Size = new Vector2(2700, 1536);
        public static readonly Vector2 Start = new Vector2(1180, -1280);
        public static readonly Vector2 WhiteSpawn = new Vector2(360, -950);
        public static readonly Vector2 BlackSpawn = new Vector2(440, -1280);
        public static readonly Vector2 WhiteTarget = new Vector2(2420, -1050);
        public static readonly Vector2 BlackTarget = new Vector2(2060, -1050);
        public static readonly Rect Pasture = new Rect(140, 700, 2460, 740);
        public static readonly Rect CowMeadow = new Rect(140, 740, 540, 680);
        public static readonly Rect FloodChannel = new Rect(700, 570, 440, 966);
        public static readonly Rect Pen = new Rect(1800, 800, 780, 420);
    }
}
