using UnityEngine;

namespace DustBricks.Reforge
{
    [CreateAssetMenu(menuName = "尘封砖语/重制美术目录")]
    public sealed class ReforgeArtCatalog : ScriptableObject
    {
        public Font bodyFont;
        public Font titleFont;
        public Sprite[] backgrounds = new Sprite[5];
        public Sprite[] mainBricks = new Sprite[5];
        public Sprite[] secretBricks = new Sprite[5];
        public Sprite[] actors = new Sprite[5];
        public Sprite courierIdle, courierTravel;
        public Sprite[] memoryPeople = new Sprite[4];
        public Sprite[] idle = new Sprite[8];
        public Sprite[] run = new Sprite[8];
        public Sprite[] cows = new Sprite[2];
        public Sprite[] whiteCowFrames=new Sprite[0],blackCowFrames=new Sprite[0];
        public Sprite[] chefParts=new Sprite[3];
        public Sprite[] gods = new Sprite[4];
        public Sprite parchment;
        public Sprite farmFence, farmFencePost, farmFenceRail;
    }
}
