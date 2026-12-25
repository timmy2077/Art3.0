using UnityEngine;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private ReforgeKitchenScene kitchenScene;
        private void BuildKitchenChapter()
        {
            kitchenScene=GetComponent<ReforgeKitchenScene>();
            if(kitchenScene==null)kitchenScene=gameObject.AddComponent<ReforgeKitchenScene>();
            var oldViewport=DesignRoot.Find("全屏世界视口");
            if(oldViewport!=null)oldViewport.gameObject.SetActive(false);
            var paper=DesignRoot.parent.parent.Find("全屏纸底");
            if(paper!=null)paper.gameObject.SetActive(false);
            kitchenScene.Bind(this);Walker=kitchenScene.walker;
            worldDetails=null;hotspots.Clear();
            BuildExplorationRail();BuildTouchControls();RefreshRail();Toast(Opening());
        }
    }
}
