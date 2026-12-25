using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    /// <summary>The flooded cattle crossing uses the same state for its water, collider and feed permission.</summary>
    public sealed class ReforgeFarmFlood:MonoBehaviour
    {
        public ReforgeGame game;
        public Image floodWater;
        public CanvasGroup waterVisibility;
        public ReforgeWalkRegion waterBlocker;
        public Rect crossing=ReforgeFarmLayout.FloodChannel;
        public float drainSeconds=2.4f;
        public bool IsPassable { get; private set; }
        private bool initialized, wasDry;
        private float amount=1;
        public float WaterAmount=>amount;
        public void Bind(ReforgeGame owner)
        {
            game=owner;initialized=true;wasDry=game.State.done[2];amount=wasDry?0:1;Apply();
        }
        private void Start(){if(!initialized){var owner=GetComponentInParent<ReforgeGame>();if(owner!=null&&owner.State!=null)Bind(owner);}}
        private void Update()
        {
            if(game==null||game.State==null)return;
            bool dry=game.State.done[2];
            if(dry!=wasDry)
            {
                wasDry=dry;
                if(!dry){amount=1;Apply();MoveBodiesOffFlood();}
            }
            amount=Mathf.MoveTowards(amount,dry?0:1,Time.unscaledDeltaTime/Mathf.Max(.1f,drainSeconds));Apply();
        }
        private void Apply()
        {
            bool passable=game!=null&&game.State!=null&&game.State.done[2]&&amount<=.001f;
            IsPassable=passable;
            if(waterVisibility!=null)waterVisibility.alpha=amount;
            if(waterBlocker!=null&&waterBlocker.gameObject.activeSelf==passable){waterBlocker.gameObject.SetActive(!passable);if(game!=null&&game.navigation!=null)game.navigation.RefreshRegions();}
        }
        private void MoveBodiesOffFlood()
        {
            if(game.Walker!=null&&!game.navigation.CanStand(game.Walker.Position))game.Walker.Teleport(game.navigation.Closest(game.Walker.Position));
            if(game.farmYard!=null)game.farmYard.ClearFloodedPositions();
        }
        public bool Contains(Vector2 feet)=>crossing.Contains(new Vector2(feet.x,-feet.y));
    }
}
